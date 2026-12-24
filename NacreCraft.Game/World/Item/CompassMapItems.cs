using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Game.World.Level.LevelGen.Dimension;
using GameDimensionType = NacreCraft.Game.World.Level.LevelGen.Dimension.DimensionType;
using NacreCraft.Game.World.Maps;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using MapColor = NacreCraft.Registry.MapColor;
using HeightmapTypes = NacreCraft.Registry.Heightmap.Types;

namespace NacreCraft.Game.World.Items;

//CompassItem a compass, maps to vanilla net.minecraft.world.item.CompassItem
//Lodestone binding uses the lodestone_tracker component; the actual lodestone block is not ported
public sealed class CompassItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public bool IsFoil(ItemStack stack) => stack.Get<object>(DataComponents.LODESTONE_TRACKER) is not null;

    //InventoryTick refreshes the tracker, maps to vanilla inventoryTick
    public void InventoryTick(ItemStack stack, ServerLevel level, NacreCraft.Registry.Entity owner)
    {
        if (stack.Get<object>(DataComponents.LODESTONE_TRACKER) is not LodestoneTracker tracker) return;
        var updated = tracker.Tick(level);
        if (!ReferenceEquals(updated, tracker)) stack.Set(DataComponents.LODESTONE_TRACKER, updated);
    }

    //UseOn binds a compass to a lodestone block, maps to vanilla useOn
    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack)
    {
        if (level.GetBlockState(pos) is not { } state || state.Owner.Id.Path != "lodestone") return InteractionResult.Pass;
        stack.Set(DataComponents.LODESTONE_TRACKER,
            new LodestoneTracker(Optional<GlobalPos>.Of(GlobalPos.Of(level.Dimension, pos)), true));
        return InteractionResult.SuccessServer;
    }
}

//MapItem a filled map, maps to vanilla net.minecraft.world.item.MapItem
public sealed class MapItem(string name) : Item, IItemBehaviour
{
    public const int ImageWidth = 128;
    public const int ImageHeight = 128;

    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    //Create makes a filled map and its saved data at the given centre, maps to vanilla create
    public static ItemStack Create(ServerLevel level, int x, int z, byte scale, bool trackingPosition,
        bool unlimitedTracking)
    {
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("filled_map"));
        if (item is null) return ItemStack.Empty;
        var stack = new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
        var dimension = ResourceKey<NacreCraft.Registry.Level>.Create(Registries.DIMENSION, level.Dimension);
        var data = MapItemSavedData.CreateFresh(x, z, scale, trackingPosition, unlimitedTracking, dimension);
        var id = MapItemSavedData.GetFreeMapId(level);
        MapItemSavedData.SetSavedData(level, id, data);
        stack.Set<object>(DataComponents.MAP_ID, id);
        return stack;
    }

    //GetMapIdValue returns the typed map id component, null when absent
    public static MapId? GetMapIdValue(ItemStack stack)
        => stack.Get<object>(DataComponents.MAP_ID) as MapId;

    //GetMapId returns the numeric map id, -1 when absent
    public static int GetMapId(ItemStack stack) => GetMapIdValue(stack)?.Id ?? -1;

    public static MapItemSavedData? GetSavedData(MapId? id, ServerLevel level)
        => MapItemSavedData.GetSavedData(id, level);

    public static MapItemSavedData? GetSavedData(ItemStack stack, ServerLevel level)
        => GetSavedData(GetMapIdValue(stack), level);

    //InventoryTick keeps the map data updated for a player holding it, maps to vanilla inventoryTick
    public void InventoryTick(ItemStack stack, ServerLevel level, NacreCraft.Registry.Entity owner,
        bool heldInHand = true)
    {
        var data = GetSavedData(stack, level);
        if (data is null) return;
        if (owner is Player player) data.TickCarriedBy(player, stack, null);
        if (!data.Locked && heldInHand && owner is Player holder) Update(level, holder, data);
    }

    //OnCraftedPostProcess applies the transient lock/scale component and swaps the map id, maps to vanilla onCraftedPostProcess
    public void OnCraftedPostProcess(ItemStack stack, ServerLevel level)
    {
        if (stack.Get<object>(DataComponents.MAP_POST_PROCESSING) is not MapPostProcessing postProcessing) return;
        stack.Remove<object>(DataComponents.MAP_POST_PROCESSING);
        var original = GetSavedData(stack, level);
        if (original is null) return;
        var id = MapItemSavedData.GetFreeMapId(level);
        MapItemSavedData.SetSavedData(level, id,
            postProcessing == MapPostProcessing.Lock ? original.LockedCopy() : original.ScaledCopy());
        stack.Set<object>(DataComponents.MAP_ID, id);
    }

    //Update lowers the terrain around a player into the map colors, maps to vanilla update
    public static void Update(ServerLevel level, NacreCraft.Registry.Entity owner, MapItemSavedData data)
    {
        if (level.Dimension != data.Dimension.Identifier || owner is not Player player) return;
        var scale = 1 << data.Scale;
        var centerX = data.CenterX;
        var centerZ = data.CenterZ;
        var playerImgX = (Mth.Floor(player.Pos.X - centerX) / scale) + 64;
        var playerImgY = (Mth.Floor(player.Pos.Z - centerZ) / scale) + 64;
        var radius = 128 / scale;
        if (HasCeiling(level)) radius /= 2;
        var holdingPlayer = data.GetHoldingPlayer(player);
        holdingPlayer.Step++;
        var foundConsecutiveChanges = false;
        for (var imgX = (playerImgX - radius) + 1; imgX < playerImgX + radius; imgX++)
        {
            if ((imgX & 15) != (holdingPlayer.Step & 15) && !foundConsecutiveChanges) continue;
            foundConsecutiveChanges = false;
            var previousAverageAreaHeight = 0.0;
            for (var imgY = (playerImgY - radius) - 1; imgY < playerImgY + radius; imgY++)
            {
                if (imgX < 0 || imgY < -1 || imgX >= 128 || imgY >= 128) continue;
                var distanceSqr = ((imgX - playerImgX) * (imgX - playerImgX))
                                  + ((imgY - playerImgY) * (imgY - playerImgY));
                var ditherBlack = distanceSqr > (radius - 2) * (radius - 2);
                var minX = (((centerX / scale) + imgX) - 64) * scale;
                var minZ = (((centerZ / scale) + imgY) - 64) * scale;
                var colors = new Dictionary<MapColor, int>();
                var chunk = level.GetChunk(new ChunkPos(minX >> 4, minZ >> 4));
                if (chunk is null) continue;
                var waterDepth = 0;
                var averageAreaHeight = 0.0;
                if (HasCeiling(level))
                {
                    var ceilingNoise = minX + (minZ * 231871);
                    if (((((ceilingNoise * ceilingNoise) * 31287121) + (ceilingNoise * 11)) >> 20 & 1) == 0)
                        AddColor(colors, Blocks.DIRT.DefaultBlockState.Owner.MapColor, 10);
                    else
                        AddColor(colors, Blocks.STONE.DefaultBlockState.Owner.MapColor, 100);
                    averageAreaHeight = 100.0;
                }
                else
                {
                    for (var dx = 0; dx < scale; dx++)
                    for (var dz = 0; dz < scale; dz++)
                    {
                        var wx = minX + dx;
                        var wz = minZ + dz;
                        var height = level.GetHeight(HeightmapTypes.WorldSurface, wx, wz) + 1;
                        BlockState? state = null;
                        if (height > level.MinBuildHeight)
                        {
                            do
                            {
                                height--;
                                state = level.GetBlockState(new BlockPos(wx, height, wz));
                                if (state is not { } sampledState || sampledState.Owner.MapColor != MapColor.None) break;
                            } while (height > level.MinBuildHeight);
                            if (height > level.MinBuildHeight && state is { } fluidBlock && !fluidBlock.FluidState.IsEmpty)
                            {
                                var solidY = height - 1;
                                do
                                {
                                    var current = solidY;
                                    solidY--;
                                    var below = level.GetBlockState(new BlockPos(wx, current, wz));
                                    waterDepth++;
                                    if (solidY <= level.MinBuildHeight) break;
                                    if (below is not { } belowState || belowState.FluidState.IsEmpty) break;
                                } while (true);
                                state = GetCorrectStateForFluidBlock(level, fluidBlock, new BlockPos(wx, height, wz));
                            }
                        }
                        else
                        {
                            state = Blocks.BEDROCK.DefaultBlockState;
                        }
                        data.CheckBanners(level, wx, wz);
                        averageAreaHeight += (double)height / (scale * scale);
                        AddColor(colors, state?.Owner.MapColor ?? MapColor.None, 1);
                    }
                }
                var waterDepth2 = waterDepth / (scale * scale);
                var mostCommon = MapColor.None;
                var mostCount = -1;
                foreach (var (color, count) in colors)
                {
                    if (count > mostCount)
                    {
                        mostCount = count;
                        mostCommon = color;
                    }
                }
                MapColor.Brightness brightness;
                if (mostCommon == MapColor.Water)
                {
                    var diff = (waterDepth2 * 0.1) + (((imgX + imgY) & 1) * 0.2);
                    brightness = diff < 0.5 ? MapColor.Brightness.High
                        : diff > 0.9 ? MapColor.Brightness.Low : MapColor.Brightness.Normal;
                }
                else
                {
                    var diff = (((averageAreaHeight - previousAverageAreaHeight) * 4.0) / (scale + 4))
                               + (((((imgX + imgY) & 1) - 0.5) * 0.4));
                    brightness = diff > 0.6 ? MapColor.Brightness.High
                        : diff < -0.6 ? MapColor.Brightness.Low : MapColor.Brightness.Normal;
                }
                previousAverageAreaHeight = averageAreaHeight;
                if (imgY >= 0 && distanceSqr < radius * radius && (!ditherBlack || ((imgX + imgY) & 1) != 0))
                    foundConsecutiveChanges |= data.UpdateColor(imgX, imgY, mostCommon.GetPackedId(brightness));
            }
        }
    }

    private static void AddColor(Dictionary<MapColor, int> counts, MapColor color, int amount)
        => counts[color] = counts.GetValueOrDefault(color) + amount;

    private static BlockState GetCorrectStateForFluidBlock(ServerLevel level, BlockState state, BlockPos pos)
    {
        var fluidState = state.FluidState;
        if (!fluidState.IsEmpty
            && !(state.Owner is BlockBehaviour behaviour
                 && behaviour.IsFaceSturdy(level, pos, state, Direction.Up)))
            return fluidState.CreateLegacyBlock();
        return state;
    }

    private static bool HasCeiling(ServerLevel level)
    {
        var stem = WorldPresets.Get(level.Dimension);
        if (stem?.TypeId is { } typeId && BuiltInRegistries.DIMENSION_TYPE.GetValue(typeId) is GameDimensionType type)
            return type.HasCeiling;
        return level.Dimension.Path == "the_nether";
    }

    //RenderBiomePreviewMap draws the water outline preview onto a fresh exploration map, maps to vanilla renderBiomePreviewMap
    public static void RenderBiomePreviewMap(ServerLevel level, ItemStack mapItemStack)
    {
        var data = GetSavedData(mapItemStack, level);
        if (data is null || level.Dimension != data.Dimension.Identifier) return;
        var scale = 1 << data.Scale;
        var centerX = data.CenterX;
        var centerZ = data.CenterZ;
        var water = new bool[ImageWidth * ImageHeight];
        var unscaledStartX = (centerX / scale) - 64;
        var unscaledStartZ = (centerZ / scale) - 64;
        for (var row = 0; row < 128; row++)
        for (var column = 0; column < 128; column++)
        {
            var biome = level.GetBiome(new BlockPos((unscaledStartX + column) * scale, 0,
                (unscaledStartZ + row) * scale));
            water[(row * 128) + column] = biome?.Is(BiomeTags.WaterOnMapOutlines) == true;
        }
        bool IsWatery(int x, int z) => water[(z * 128) + x];
        for (var mx = 1; mx < 127; mx++)
        for (var mz = 1; mz < 127; mz++)
        {
            var waterCount = 0;
            for (var dx = -1; dx < 2; dx++)
            for (var dz = -1; dz < 2; dz++)
                if ((dx != 0 || dz != 0) && IsWatery(mx + dx, mz + dz)) waterCount++;
            var brightness = MapColor.Brightness.Lowest;
            var newColor = MapColor.None;
            if (IsWatery(mx, mz))
            {
                newColor = MapColor.ColorOrange;
                if (waterCount > 7 && mz % 2 == 0)
                {
                    switch (((mx + (int)(Math.Sin(mz) * 7.0)) / 8) % 5)
                    {
                        case 0:
                        case 4:
                            brightness = MapColor.Brightness.Low;
                            break;
                        case 1:
                        case 3:
                            brightness = MapColor.Brightness.Normal;
                            break;
                        case 2:
                            brightness = MapColor.Brightness.High;
                            break;
                    }
                }
                else if (waterCount > 7) newColor = MapColor.None;
                else if (waterCount > 5) brightness = MapColor.Brightness.Normal;
                else if (waterCount > 3 || waterCount > 1) brightness = MapColor.Brightness.Low;
            }
            else if (waterCount > 0)
            {
                newColor = MapColor.ColorBrown;
                brightness = waterCount > 3 ? MapColor.Brightness.Normal : MapColor.Brightness.Lowest;
            }
            if (newColor != MapColor.None) data.SetColor(mx, mz, newColor.GetPackedId(brightness));
        }
    }

    //UseOn toggles a banner marker when used on a banner block, maps to vanilla useOn
    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack)
    {
        var state = level.GetBlockState(pos);
        if (state is not { } bannerState || !bannerState.Is(BlockTags.Banners)) return InteractionResult.Pass;
        var data = GetSavedData(stack, level);
        if (data is null || !data.ToggleBanner(level, pos)) return InteractionResult.Fail;
        return InteractionResult.Success;
    }
}

//EmptyMapItem an empty map, maps to vanilla net.minecraft.world.item.EmptyMapItem
public sealed class EmptyMapItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
    {
        stack.Consume(1, player);
        if (player is ServerPlayer serverPlayer)
        {
            serverPlayer.AwardStat(Stats.Stats.ItemUsed.Get(this));
            level.PlaySound(NacreCraft.Registry.SoundEvents.UiCartographyTableTakeResult, SoundSource.Players,
                player.BlockPosition(), 1f, 1f);
        }
        var map = MapItem.Create(level, Mth.Floor(player.Pos.X), Mth.Floor(player.Pos.Z), 0, true, false);
        if (map.IsEmpty()) return InteractionResult.Pass;
        if (stack.IsEmpty()) return InteractionResult.Success.HeldItemTransformedTo(map);
        if (player is ServerPlayer sp)
        {
            if (!sp.Inventory.Add(map.Copy())) sp.Drop(map, false, false);
        }
        else if (!player.Inventory.Add(map.Copy()))
        {
            return InteractionResult.Success;
        }
        return InteractionResult.Success;
    }
}
