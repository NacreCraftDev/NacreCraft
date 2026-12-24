using System.Runtime.CompilerServices;
using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Decoration;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Level.LevelGen.Dimension;
using NacreCraft.Network;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using ChatComponent = NacreCraft.Network.Chat.Component;

namespace NacreCraft.Game.World.Maps;

//MapItemSavedData persistent pixel colors, decorations and holders of a filled map
//Maps to vanilla net.minecraft.world.level.saveddata.maps.MapItemSavedData
public sealed class MapItemSavedData : SavedData
{
    public const int ImageWidth = 128;
    public const int ImageHeight = 128;
    public const int MaxScale = 4;
    public const int TrackedDecorationLimit = 256;

    private static readonly ConditionalWeakTable<ServerLevel, Dictionary<int, MapItemSavedData>> MemoryMaps = new();
    private static readonly ConditionalWeakTable<ServerLevel, StrongBox<int>> FallbackIds = new();

    private static readonly Codec<ResourceKey<NacreCraft.Registry.Level>> DimensionCodec =
        IdentifierCodec.Instance.ComapFlatMap(
            id => DataResult<ResourceKey<NacreCraft.Registry.Level>>.Success(ResourceKey<NacreCraft.Registry.Level>.Create(Registries.DIMENSION, id)),
            key => key.Identifier);

    //Codec persistent codec matching vanilla field names and value layout
    public static readonly Codec<MapItemSavedData> Codec = RecordCodecBuilder.Of10<MapItemSavedData,
        ResourceKey<NacreCraft.Registry.Level>, int, int, byte, byte[], bool, bool, bool, IReadOnlyList<MapBanner>, IReadOnlyList<MapFrame>>(
        DimensionCodec.FieldOf("dimension").ForGetter((MapItemSavedData value) => value.Dimension),
        Codecs.Int.FieldOf("xCenter").ForGetter((MapItemSavedData value) => value.CenterX),
        Codecs.Int.FieldOf("zCenter").ForGetter((MapItemSavedData value) => value.CenterZ),
        Codecs.Byte.OptionalFieldOf("scale", (byte)0).ForGetter((MapItemSavedData value) => value.Scale),
        new ByteArrayCodec().FieldOf("colors").ForGetter((MapItemSavedData value) => value.Colors),
        Codecs.Bool.OptionalFieldOf("trackingPosition", true).ForGetter((MapItemSavedData value) => value.TrackingPosition),
        Codecs.Bool.OptionalFieldOf("unlimitedTracking", false).ForGetter((MapItemSavedData value) => value.UnlimitedTracking),
        Codecs.Bool.OptionalFieldOf("locked", false).ForGetter((MapItemSavedData value) => value.Locked),
        MapBanner.Codec.ListOf().OptionalFieldOf("banners", Array.Empty<MapBanner>())
            .ForGetter((MapItemSavedData value) => value.GetBanners().ToList()),
        MapFrame.Codec.ListOf().OptionalFieldOf("frames", Array.Empty<MapFrame>())
            .ForGetter((MapItemSavedData value) => value._frameMarkers.Values.ToList()),
        (dimension, centerX, centerZ, scale, colors, trackingPosition, unlimitedTracking, locked, banners, frames)
            => new MapItemSavedData(dimension, centerX, centerZ, scale, colors, trackingPosition, unlimitedTracking,
                locked, banners, frames));

    public int CenterX { get; }
    public int CenterZ { get; }
    public ResourceKey<NacreCraft.Registry.Level> Dimension { get; }
    public byte Scale { get; }
    public byte[] Colors { get; set; }
    public bool TrackingPosition { get; }
    public bool UnlimitedTracking { get; }
    public bool Locked { get; }

    private readonly List<HoldingPlayer> _carriedBy = new();
    private readonly Dictionary<Player, HoldingPlayer> _carriedByPlayers = new();
    private readonly Dictionary<string, MapBanner> _bannerMarkers = new();
    private readonly Dictionary<string, MapDecoration> _decorations = new();
    private readonly Dictionary<string, MapFrame> _frameMarkers = new();
    private int _trackedDecorationCount;
    private string _saveId = "minecraft:maps/0";

    public override string Id => _saveId;

    private MapItemSavedData(int centerX, int centerZ, byte scale, bool trackingPosition,
        bool unlimitedTracking, bool locked, ResourceKey<NacreCraft.Registry.Level> dimension)
    {
        CenterX = centerX;
        CenterZ = centerZ;
        Scale = scale;
        Dimension = dimension;
        TrackingPosition = trackingPosition;
        UnlimitedTracking = unlimitedTracking;
        Locked = locked;
        Colors = new byte[ImageWidth * ImageHeight];
    }

    private MapItemSavedData(ResourceKey<NacreCraft.Registry.Level> dimension, int centerX, int centerZ, byte scale, byte[] colors,
        bool trackingPosition, bool unlimitedTracking, bool locked, IReadOnlyList<MapBanner> banners,
        IReadOnlyList<MapFrame> frames)
        : this(centerX, centerZ, (byte)Mth.Clamp(scale, 0, MaxScale), trackingPosition, unlimitedTracking, locked,
            dimension)
    {
        if (colors.Length == ImageWidth * ImageHeight) Colors = colors;
        foreach (var banner in banners)
        {
            _bannerMarkers[banner.GetId()] = banner;
            AddDecoration(banner.GetDecoration(), null, banner.GetId(), banner.Pos.X, banner.Pos.Z, 180.0,
                banner.Name.IsPresent ? banner.Name.Get() : null);
        }
        foreach (var frame in frames)
        {
            _frameMarkers[frame.GetId()] = frame;
            AddDecoration(MapDecorationTypes.FRAME, null, FrameKey(frame.EntityId), frame.Pos.X, frame.Pos.Z,
                frame.Rotation, null);
        }
    }

    public static MapItemSavedData CreateFresh(double originX, double originZ, byte scale, bool trackingPosition,
        bool unlimitedTracking, ResourceKey<NacreCraft.Registry.Level> dimension)
    {
        var size = ImageWidth * (1 << scale);
        var areaX = Mth.Floor((originX + 64.0) / size);
        var areaZ = Mth.Floor((originZ + 64.0) / size);
        var centerX = (areaX * size) + (size / 2) - 64;
        var centerZ = (areaZ * size) + (size / 2) - 64;
        return new MapItemSavedData(centerX, centerZ, scale, trackingPosition, unlimitedTracking, false, dimension);
    }

    public static MapItemSavedData CreateForClient(byte scale, bool locked, ResourceKey<NacreCraft.Registry.Level> dimension)
        => new(0, 0, scale, false, false, locked, dimension);

    //LockedCopy returns a locked copy with the same center, pixels and decorations, maps to vanilla locked()
    public MapItemSavedData LockedCopy()
    {
        var copy = new MapItemSavedData(CenterX, CenterZ, Scale, TrackingPosition, UnlimitedTracking, true, Dimension);
        foreach (var pair in _bannerMarkers) copy._bannerMarkers[pair.Key] = pair.Value;
        foreach (var pair in _decorations) copy._decorations[pair.Key] = pair.Value;
        copy._trackedDecorationCount = _trackedDecorationCount;
        Array.Copy(Colors, copy.Colors, Colors.Length);
        return copy;
    }

    //ScaledCopy returns a fresh map data at the next scale, maps to vanilla scaled()
    public MapItemSavedData ScaledCopy()
        => CreateFresh(CenterX, CenterZ, (byte)Mth.Clamp(Scale + 1, 0, MaxScale), TrackingPosition,
            UnlimitedTracking, Dimension);

    //Type the saved data type for one map id, maps to vanilla type(MapId)
    public static SavedDataType<MapItemSavedData> Type(MapId id) => new MapDataType(id);

    public static MapItemSavedData? GetSavedData(MapId? id, ServerLevel level)
    {
        if (id is null) return null;
        if (level.DataStorage is { } storage) return storage.GetOrLoad(Type(id));
        return MemoryMaps.TryGetValue(level, out var maps) && maps.TryGetValue(id.Id, out var data) ? data : null;
    }

    public static void SetSavedData(ServerLevel level, MapId id, MapItemSavedData data)
    {
        data._saveId = "minecraft:" + id.Key;
        data.SetDirty();
        if (level.DataStorage is { } storage) storage.Set(Type(id), data);
        else MemoryMaps.GetOrCreateValue(level)[id.Id] = data;
    }

    public static MapId GetFreeMapId(ServerLevel level)
    {
        if (level.DataStorage is { } storage)
            return storage.ComputeIfAbsent(MapIndex.Type).GetNextMapId();
        var counter = FallbackIds.GetOrCreateValue(level);
        var id = counter.Value;
        counter.Value = id + 1;
        return new MapId(id);
    }

    public override CompoundTag Save(CompoundTag tag)
    {
        var encoded = Codec.EncodeStart(NbtOps.Instance, this).GetOrThrow();
        if (encoded is CompoundTag compound)
            foreach (var (key, value) in compound) tag.Put(key, value);
        return tag;
    }

    private sealed class MapDataType(MapId mapId) : SavedDataType<MapItemSavedData>
    {
        public string Id => "minecraft:" + mapId.Key;

        public MapItemSavedData Create(CompoundTag tag, RegistryAccess registryAccess)
        {
            if (tag.Count == 0)
                return CreateFresh(0, 0, 0, false, false, ResourceKey<NacreCraft.Registry.Level>.Create(Registries.DIMENSION,
                    Identifier.WithDefaultNamespace("overworld")));
            var parsed = Codec.Parse(NbtOps.Instance, tag);
            if (!parsed.IsSuccess)
                throw new InvalidOperationException($"Failed to decode map data {mapId.Key}: {parsed.ErrorMessage}");
            var data = parsed.GetOrThrow();
            data._saveId = "minecraft:" + mapId.Key;
            return data;
        }
    }

    public bool IsTrackedCountOverLimit(int limit) => _trackedDecorationCount > limit;

    public bool IsExplorationMap()
    {
        foreach (var decoration in _decorations.Values)
            if (decoration.Type.Value.ExplorationMapElement) return true;
        return false;
    }

    public IEnumerable<MapDecoration> GetDecorations() => _decorations.Values;

    public IReadOnlyCollection<MapBanner> GetBanners() => _bannerMarkers.Values;

    public void AddClientSideDecorations(IReadOnlyList<MapDecoration> decorations)
    {
        _decorations.Clear();
        _trackedDecorationCount = 0;
        for (var i = 0; i < decorations.Count; i++)
        {
            var decoration = decorations[i];
            _decorations["icon-" + i] = decoration;
            if (decoration.Type.Value.TrackCount) _trackedDecorationCount++;
        }
    }

    public bool UpdateColor(int x, int y, byte newColor)
    {
        var oldColor = Colors[x + (y * ImageWidth)];
        if (oldColor == newColor) return false;
        SetColor(x, y, newColor);
        return true;
    }

    public void SetColor(int x, int y, byte newColor)
    {
        Colors[x + (y * ImageWidth)] = newColor;
        SetColorsDirty(x, y);
    }

    private void SetColorsDirty(int x, int y)
    {
        SetDirty();
        foreach (var holding in _carriedBy) holding.MarkColorsDirty(x, y);
    }

    private void SetDecorationsDirty()
    {
        foreach (var holding in _carriedBy) holding.MarkDecorationsDirty();
    }

    public HoldingPlayer GetHoldingPlayer(Player player)
    {
        if (_carriedByPlayers.TryGetValue(player, out var holding)) return holding;
        holding = new HoldingPlayer(this, player);
        _carriedByPlayers[player] = holding;
        _carriedBy.Add(holding);
        return holding;
    }

    public ClientboundMapItemDataPacket? GetUpdatePacket(MapId id, Player player)
        => _carriedByPlayers.TryGetValue(player, out var holding) ? holding.NextUpdatePacket(id) : null;

    public void TickCarriedBy(Player tickingPlayer, ItemStack itemStack, ItemFrame? placedInFrame)
    {
        if (!_carriedByPlayers.ContainsKey(tickingPlayer))
        {
            var created = new HoldingPlayer(this, tickingPlayer);
            _carriedByPlayers[tickingPlayer] = created;
            _carriedBy.Add(created);
        }

        bool MatchesMap(ItemStack stack)
        {
            if (ReferenceEquals(stack, itemStack)) return true;
            if (stack.IsEmpty() || itemStack.IsEmpty()) return false;
            return ReferenceEquals(stack.GetItem(), itemStack.GetItem())
                   && Equals(MapItem.GetMapIdValue(stack), MapItem.GetMapIdValue(itemStack));
        }

        var tickingName = tickingPlayer.GetDisplayName();
        if (!HasMapInInventory(tickingPlayer, MatchesMap)) RemoveDecoration(tickingName);

        for (var i = 0; i < _carriedBy.Count; i++)
        {
            var otherHolding = _carriedBy[i];
            var otherPlayer = otherHolding.Player;
            var otherName = otherPlayer.GetDisplayName();
            if (otherPlayer.IsRemoved || (placedInFrame == null && !HasMapInInventory(otherPlayer, MatchesMap)))
            {
                _carriedByPlayers.Remove(otherPlayer);
                _carriedBy.RemoveAt(i);
                i--;
                RemoveDecoration(otherName);
            }
            else if (placedInFrame == null && otherPlayer.Level is ServerLevel otherLevel
                     && otherLevel.Dimension == Dimension.Identifier && TrackingPosition)
            {
                AddDecoration(MapDecorationTypes.PLAYER, otherLevel, otherName, otherPlayer.Pos.X,
                    otherPlayer.Pos.Z, otherPlayer.YRot, null);
            }
            if (!ReferenceEquals(otherPlayer, tickingPlayer) && HasMapInvisibilityItemEquipped(otherPlayer))
                RemoveDecoration(otherName);
        }

        if (placedInFrame is not null && TrackingPosition)
        {
            var pos = placedInFrame.BlockPosition();
            var frameId = MapFrame.FrameId(pos);
            if (_frameMarkers.TryGetValue(frameId, out var existingFrame)
                && placedInFrame.EntityId != existingFrame.EntityId
                && _frameMarkers.ContainsKey(existingFrame.GetId()))
                RemoveDecoration(FrameKey(existingFrame.EntityId));
            var rotation = placedInFrame.Direction.Get2DDataValue * 90;
            var frame = new MapFrame(pos, rotation, placedInFrame.EntityId);
            AddDecoration(MapDecorationTypes.FRAME, tickingPlayer.Level as ServerLevel, FrameKey(placedInFrame.EntityId),
                pos.X, pos.Z, rotation, null);
            _frameMarkers.TryGetValue(frame.GetId(), out var oldFrame);
            _frameMarkers[frame.GetId()] = frame;
            if (!frame.Equals(oldFrame)) SetDirty();
        }

        var staticDecorations = itemStack.Get<object>(DataComponents.MAP_DECORATIONS) as MapDecorations
                                ?? MapDecorations.Empty;
        foreach (var (id, entry) in staticDecorations.Decorations)
        {
            if (_decorations.ContainsKey(id)) continue;
            AddDecoration(entry.Type, tickingPlayer.Level as ServerLevel, id, entry.X, entry.Z, entry.Rotation, null);
        }
    }

    private static bool HasMapInInventory(Player player, Func<ItemStack, bool> matcher)
    {
        if (player is ServerPlayer serverPlayer)
        {
            for (var i = 0; i < PlayerInventory.TotalSize; i++)
                if (matcher(serverPlayer.Inventory.GetItem(i))) return true;
        }
        for (var i = 0; i < NacreCraft.Game.World.Entity.Inventory.InventorySize; i++)
            if (matcher(player.Inventory.GetItem(i))) return true;
        return false;
    }

    private static bool HasMapInvisibilityItemEquipped(Player player)
    {
        foreach (var slot in Enum.GetValues<EquipmentSlot>())
        {
            if (slot is EquipmentSlot.MAINHAND or EquipmentSlot.OFFHAND) continue;
            if (player.GetItemBySlot(slot).Is(ItemTags.MapInvisibilityEquipment)) return true;
        }
        return false;
    }

    public static void AddTargetDecoration(ItemStack itemStack, BlockPos position, string key,
        Holder<NacreCraft.Registry.MapDecorationType> decorationType)
    {
        var newDecoration = new MapDecorations.Decoration(decorationType, position.X, position.Z, 180f);
        var current = itemStack.Get<object>(DataComponents.MAP_DECORATIONS) as MapDecorations ?? MapDecorations.Empty;
        itemStack.Set<object>(DataComponents.MAP_DECORATIONS, current.With(key, newDecoration));
        if (decorationType.Value.HasMapColor)
            itemStack.Set<object>(DataComponents.MAP_COLOR, new MapItemColor(decorationType.Value.MapColor));
    }

    private void RemoveDecoration(string key)
    {
        if (!_decorations.Remove(key, out var decoration)) return;
        if (decoration.Type.Value.TrackCount) _trackedDecorationCount--;
        SetDecorationsDirty();
    }

    private void AddDecoration(Holder<NacreCraft.Registry.MapDecorationType> type, ServerLevel? level, string key,
        double xPos, double zPos, double yRot, ChatComponent? name)
    {
        var scaling = 1 << Scale;
        var xDelta = (float)(xPos - CenterX) / scaling;
        var zDelta = (float)(zPos - CenterZ) / scaling;
        var location = CalculateDecorationLocationAndType(type, level, yRot, xDelta, zDelta);
        if (location is null)
        {
            RemoveDecoration(key);
            return;
        }
        var loc = location.Value;
        var newDecoration = new MapDecoration(loc.Type, loc.X, loc.Y, loc.Rot,
            name is not null ? Optional<ChatComponent>.Of(name) : Optional<ChatComponent>.Empty(), false);
        _decorations.TryGetValue(key, out var previous);
        _decorations[key] = newDecoration;
        if (!newDecoration.Equals(previous))
        {
            if (previous is not null && previous.Type.Value.TrackCount) _trackedDecorationCount--;
            if (loc.Type.Value.TrackCount) _trackedDecorationCount++;
            SetDecorationsDirty();
        }
    }

    private MapDecorationLocation? CalculateDecorationLocationAndType(
        Holder<NacreCraft.Registry.MapDecorationType> type, ServerLevel? level, double yRot, float xDelta, float zDelta)
    {
        var clampedX = ClampMapCoordinate(xDelta);
        var clampedY = ClampMapCoordinate(zDelta);
        if (ReferenceEquals(type.Value, MapDecorationTypes.PLAYER.Value))
        {
            var playerType = PlayerDecorationTypeAndRotation(type, level, yRot, xDelta, zDelta);
            if (playerType is null) return null;
            return new MapDecorationLocation(playerType.Value.Type, clampedX, clampedY, playerType.Value.Rotation);
        }
        if (IsInsideMap(xDelta, zDelta) || UnlimitedTracking)
            return new MapDecorationLocation(type, clampedX, clampedY, CalculateRotation(level, yRot));
        return null;
    }

    private (Holder<NacreCraft.Registry.MapDecorationType> Type, sbyte Rotation)?
        PlayerDecorationTypeAndRotation(Holder<NacreCraft.Registry.MapDecorationType> type, ServerLevel? level,
            double yRot, float xDelta, float zDelta)
    {
        if (IsInsideMap(xDelta, zDelta)) return (type, CalculateRotation(level, yRot));
        var outside = DecorationTypeForPlayerOutsideMap(xDelta, zDelta);
        return outside is null ? null : (outside, 0);
    }

    private sbyte CalculateRotation(ServerLevel? level, double yRot)
    {
        if (Dimension == LevelKeys.NETHER && level is not null)
        {
            var s = (int)(level.GameTime / 10);
            return (sbyte)(((((s * s) * 34187121) + (s * 121)) >> 15) & 15);
        }
        var adjusted = yRot < 0.0 ? yRot - 8.0 : yRot + 8.0;
        return (sbyte)(adjusted * 16.0 / 360.0);
    }

    private static bool IsInsideMap(float xd, float yd)
        => xd >= -63.0f && yd >= -63.0f && xd <= 63.0f && yd <= 63.0f;

    private Holder<NacreCraft.Registry.MapDecorationType>? DecorationTypeForPlayerOutsideMap(float xDelta, float zDelta)
    {
        var withinLimits = Math.Abs(xDelta) < 320.0f && Math.Abs(zDelta) < 320.0f;
        if (withinLimits) return MapDecorationTypes.PLAYER_OFF_MAP;
        return UnlimitedTracking ? MapDecorationTypes.PLAYER_OFF_LIMITS : null;
    }

    private static sbyte ClampMapCoordinate(float deltaFromCenter)
    {
        if (deltaFromCenter <= -63.0f) return -128;
        if (deltaFromCenter >= 63.0f) return 127;
        return (sbyte)((deltaFromCenter * 2.0f) + 0.5);
    }

    public bool ToggleBanner(ServerLevel level, BlockPos pos)
    {
        var xPos = pos.X + 0.5;
        var zPos = pos.Z + 0.5;
        var scale = 1 << Scale;
        var xd = (xPos - CenterX) / scale;
        var zd = (zPos - CenterZ) / scale;
        if (xd < -63.0 || zd < -63.0 || xd > 63.0 || zd > 63.0) return false;
        var banner = MapBanner.FromWorld(level, pos);
        if (banner is null) return false;
        if (_bannerMarkers.Remove(banner.GetId(), out _))
        {
            RemoveDecoration(banner.GetId());
            SetDirty();
            return true;
        }
        if (!IsTrackedCountOverLimit(TrackedDecorationLimit))
        {
            _bannerMarkers[banner.GetId()] = banner;
            AddDecoration(banner.GetDecoration(), level, banner.GetId(), xPos, zPos, 180.0,
                banner.Name.IsPresent ? banner.Name.Get() : null);
            SetDirty();
            return true;
        }
        return false;
    }

    public void CheckBanners(ServerLevel level, int x, int z)
    {
        foreach (var expected in _bannerMarkers.Values.ToList())
        {
            if (expected.Pos.X != x || expected.Pos.Z != z) continue;
            var current = MapBanner.FromWorld(level, expected.Pos);
            if (expected.Equals(current)) continue;
            _bannerMarkers.Remove(expected.GetId());
            RemoveDecoration(expected.GetId());
            SetDirty();
        }
    }

    public void RemovedFromFrame(BlockPos pos, int entityId)
    {
        RemoveDecoration(FrameKey(entityId));
        _frameMarkers.Remove(MapFrame.FrameId(pos));
        SetDirty();
    }

    private static string FrameKey(int entityId) => "frame-" + entityId;

    private readonly record struct MapDecorationLocation(
        Holder<NacreCraft.Registry.MapDecorationType> Type, sbyte X, sbyte Y, sbyte Rot);

    //MapPatch rectangular color patch exchanged over the network, maps to vanilla MapItemSavedData.MapPatch
    public sealed class MapPatch
    {
        public MapPatch(int startX, int startY, int width, int height, byte[] mapColors)
        {
            StartX = startX;
            StartY = startY;
            Width = width;
            Height = height;
            MapColors = mapColors;
        }

        public int StartX { get; }
        public int StartY { get; }
        public int Width { get; }
        public int Height { get; }
        public byte[] MapColors { get; }

        public static void Write(FriendlyByteBuf output, MapPatch? patch)
        {
            if (patch is null)
            {
                output.WriteByte(0);
                return;
            }
            output.WriteByte((byte)patch.Width);
            output.WriteByte((byte)patch.Height);
            output.WriteByte((byte)patch.StartX);
            output.WriteByte((byte)patch.StartY);
            output.WriteByteArray(patch.MapColors);
        }

        public static MapPatch? Read(FriendlyByteBuf input)
        {
            var width = input.ReadByte() & 0xFF;
            if (width <= 0) return null;
            var height = input.ReadByte() & 0xFF;
            var startX = input.ReadByte();
            var startY = input.ReadByte();
            return new MapPatch(startX, startY, width, height, input.ReadByteArray());
        }

        public void ApplyToMap(MapItemSavedData map)
        {
            for (var x = 0; x < Width; x++)
            for (var y = 0; y < Height; y++)
                map.SetColor(StartX + x, StartY + y, MapColors[x + (y * Width)]);
        }
    }

    //HoldingPlayer per-player dirty tracking and update packet generation, maps to vanilla HoldingPlayer
    public sealed class HoldingPlayer
    {
        private readonly MapItemSavedData _owner;
        private bool _dirtyData = true;
        private int _minDirtyX;
        private int _minDirtyY;
        private int _maxDirtyX = 127;
        private int _maxDirtyY = 127;
        private bool _dirtyDecorations = true;
        private int _tick;

        public HoldingPlayer(MapItemSavedData owner, Player player)
        {
            _owner = owner;
            Player = player;
        }

        public Player Player { get; }

        public int Step { get; set; }

        public void MarkColorsDirty(int x, int y)
        {
            if (_dirtyData)
            {
                _minDirtyX = Math.Min(_minDirtyX, x);
                _minDirtyY = Math.Min(_minDirtyY, y);
                _maxDirtyX = Math.Max(_maxDirtyX, x);
                _maxDirtyY = Math.Max(_maxDirtyY, y);
                return;
            }
            _dirtyData = true;
            _minDirtyX = x;
            _minDirtyY = y;
            _maxDirtyX = x;
            _maxDirtyY = y;
        }

        public void MarkDecorationsDirty() => _dirtyDecorations = true;

        public ClientboundMapItemDataPacket? NextUpdatePacket(MapId id)
        {
            MapPatch? patch = null;
            if (_dirtyData)
            {
                _dirtyData = false;
                patch = CreatePatch();
            }
            List<MapDecoration>? decorations = null;
            if (_dirtyDecorations && (_tick++ % 5 == 0))
            {
                _dirtyDecorations = false;
                decorations = _owner._decorations.Values.ToList();
            }
            if (patch is null && decorations is null) return null;
            List<MapDecorationData>? decorationData = decorations?.Select(d =>
            {
                var typeId = BuiltInRegistries.MAP_DECORATION_TYPE.GetId(d.Type.Value);
                return new MapDecorationData(typeId, (byte)d.X, (byte)d.Y, (byte)d.Rot,
                    d.Name.IsPresent ? d.Name.Get() : null);
            }).ToList();
            MapPatchData? patchData = patch is null
                ? null
                : new MapPatchData((byte)patch.StartX, (byte)patch.StartY, (byte)patch.Width,
                    (byte)patch.Height, patch.MapColors);
            return new ClientboundMapItemDataPacket(id, _owner.Scale, _owner.Locked, decorationData!, patchData!);
        }

        private MapPatch CreatePatch()
        {
            var startX = _minDirtyX;
            var startY = _minDirtyY;
            var width = (_maxDirtyX + 1) - _minDirtyX;
            var height = (_maxDirtyY + 1) - _minDirtyY;
            var patch = new byte[width * height];
            for (var x = 0; x < width; x++)
            for (var y = 0; y < height; y++)
                patch[x + (y * width)] = _owner.Colors[startX + x + ((startY + y) * ImageWidth)];
            return new MapPatch(startX, startY, width, height, patch);
        }
    }
}

//ByteArrayCodec encodes a byte array through the byte list ops and reads byte lists/byte array tags back
internal sealed class ByteArrayCodec : ScalarCodec<byte[]>
{
    public override DataResult<byte[]> Parse<U>(DynamicOps<U> ops, U input)
    {
        var stream = ops.GetStream(input);
        if (!stream.Result().IsPresent)
            return DataResult<byte[]>.Error(() => "byte array must be a list of bytes");
        var bytes = new List<byte>();
        foreach (var element in stream.GetOrThrow())
        {
            var parsed = Codecs.Byte.Parse(ops, element);
            if (!parsed.Result().IsPresent)
                return DataResult<byte[]>.Error(() => "byte array element is not a number");
            bytes.Add(parsed.GetOrThrow());
        }
        return DataResult<byte[]>.Success(bytes.ToArray());
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, byte[] value)
        => DataResult<U>.Success(ops.CreateByteList(value));
}
