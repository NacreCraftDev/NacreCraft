using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Network.Chat;
using NacreCraft.Network.Chat.Contents;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;
using SignEntityModel = NacreCraft.Game.World.Level.Block.Entity.SignBlockEntity;
using SignTextModel = NacreCraft.Game.World.Level.Block.Entity.SignText;

namespace NacreCraft.Game.World.Level.Block;

//SignBlock abstract base of standing, wall, ceiling hanging and wall hanging signs, maps to vanilla net.minecraft.world.level.block.SignBlock
//Carries the shared block entity, waterlogging, item applicator, waxing, editing and click-command behavior
public class SignBlock : BaseEntityBlock, SimpleWaterloggedBlock
{
    //WaterloggedProperty whether the cell contains a water source, maps to vanilla BlockStateProperties.WATERLOGGED
    public static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;

    //Rotation16 the sixteen-way rotation property used by standing and ceiling signs, maps to vanilla BlockStateProperties.ROTATION_16
    public static readonly IntegerProperty Rotation16 = new("rotation", 0, 15);

    //SignShape default standing and ceiling sign outline, maps to vanilla SHAPE
    protected static readonly VoxelShape SignShape = RegBlock.Column(8.0, 0.0, 16.0);

    //Tags used to detect other hanging signs above or beside this one, maps to vanilla BlockTags.ALL_HANGING_SIGNS / WALL_HANGING_SIGNS
    public static readonly TagKey<RegBlock> AllHangingSignsTag = TagKey<RegBlock>.Create(Registries.BLOCK,
        Identifier.WithDefaultNamespace("all_hanging_signs"));
    public static readonly TagKey<RegBlock> WallHangingSignsTag = TagKey<RegBlock>.Create(Registries.BLOCK,
        Identifier.WithDefaultNamespace("wall_hanging_signs"));

    //Sound events used by the sign interaction paths; these live in vanilla SoundEvents but are not declared in NC yet
    public static readonly SoundEvent WaxedSignInteractFailSound =
        new(Identifier.WithDefaultNamespace("block.sign.waxed_interact_fail"));
    public static readonly SoundEvent WaxedHangingSignInteractFailSound =
        new(Identifier.WithDefaultNamespace("block.hanging_sign.waxed_interact_fail"));
    private static readonly SoundEvent DyeUseSound = new(Identifier.WithDefaultNamespace("item.dye.use"));
    private static readonly SoundEvent InkSacUseSound = new(Identifier.WithDefaultNamespace("item.ink_sac.use"));
    private static readonly SoundEvent GlowInkSacUseSound = new(Identifier.WithDefaultNamespace("item.glow_ink_sac.use"));

    private readonly WoodType _woodType;

    public SignBlock(string name) : this(name, WoodType.ForBlockName(name)) { }

    public SignBlock(string name, WoodType type) : base(name) => _woodType = type;

    //Type the wood type of this sign, maps to vanilla SignBlock.type
    public WoodType Type() => _woodType;

    //GetWoodType the wood type of a sign block, oak when the block is not a sign, maps to vanilla getWoodType
    public static WoodType GetWoodType(NacreCraft.Registry.Block block)
        => block is SignBlock sign ? sign.Type() : WoodType.OAK;

    //NewBlockEntity the sign text block entity, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new SignEntity(pos);

    //IsPossibleToRespawnInThis signs do not block respawning, maps to vanilla isPossibleToRespawnInThis
    public bool IsPossibleToRespawnInThis(BlockState state) => true;

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => SignShape;

    //UpdateShape reschedules the water tick while waterlogged, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.HasProperty(WaterloggedProperty) && state.GetValue(WaterloggedProperty))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetFluidState a waterlogged sign holds a water source, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state)
        => state.HasProperty(WaterloggedProperty) && state.GetValue(WaterloggedProperty)
            ? Fluids.Water.GetSourceState(false)
            : base.GetFluidState(state);

    //GetYRotationDegrees yaw used to determine which face a player is looking at, maps to vanilla getYRotationDegrees
    public virtual float GetYRotationDegrees(BlockState state) => 0.0f;

    //GetSignHitboxCenterPosition center used to decide front/back face, maps to vanilla getSignHitboxCenterPosition
    public virtual Vec3 GetSignHitboxCenterPosition(BlockState state) => new(0.5, 0.5, 0.5);

    //Rotate rotates the sign state for structure placement, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation) => state;

    //Mirror mirrors the sign state for structure placement, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror) => state;

    //UseOn bare-hand overload delegates to the main-hand interaction, matching the vanilla useWithoutItem fallback
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
        => UseOn(level, player, pos, state, face, InteractionHand.MainHand);

    //UseOn handles applicators, honeycomb waxing, waxed interaction failure, click commands and text editing, maps to vanilla useItemOn/useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face,
        InteractionHand hand)
    {
        if (level.GetBlockEntity<SignEntity>(pos) is not { } sign) return false;
        var stack = player.GetItemInHand(hand);
        if (ShouldTryToChainAnotherHangingSign(player, state, sign, stack, face)) return false;

        if (!stack.IsEmpty() && stack.GetItem() is SignApplicator applicator && MayBuild(player)
            && !sign.IsWaxed && !OtherPlayerIsEditingSign(player, sign))
        {
            var isFrontText = sign.IsFacingFrontText(player);
            if (applicator.CanApplyToSign(sign.GetText(isFrontText), stack, player)
                && applicator.TryApplyToSign(level, sign.TextEntity, isFrontText, stack, player))
            {
                //The applicator already mutated the wrapped text entity, refresh persistence/sync and run the shared post-apply flow
                sign.MarkUpdated();
                PlayApplicatorSound(level, pos, stack);
                sign.ExecuteClickCommandsIfPresent(level, player, pos, isFrontText);
                level.GameEvent(player, GameEvent.BlockChange, pos);
                return true;
            }
        }

        //NC's HoneycombItem is not a SignApplicator yet; handle waxing directly so signs can still be waxed with honeycomb
        if (!stack.IsEmpty() && stack.GetItem().Id.Path == "honeycomb" && MayBuild(player)
            && !sign.IsWaxed && !OtherPlayerIsEditingSign(player, sign))
        {
            if (!sign.SetWaxed(true)) return false;
            level.LevelEvent(LevelEvent.ParticlesAndSoundWaxOn, pos, 0);
            level.GameEvent(player, GameEvent.BlockChange, pos);
            if (player.GameType != NacreCraft.Game.World.Level.GameType.Creative) stack.Shrink(1);
            return true;
        }

        var facingFront = sign.IsFacingFrontText(player);
        var executedClickCommand = sign.ExecuteClickCommandsIfPresent(level, player, pos, facingFront);
        if (sign.IsWaxed)
        {
            level.PlaySound(sign.GetSignInteractionFailedSoundEvent(), SoundSource.Blocks, pos, 1.0f, 1.0f);
            return true;
        }
        if (executedClickCommand) return true;
        if (!OtherPlayerIsEditingSign(player, sign) && MayBuild(player)
            && HasEditableText(player, sign, facingFront))
        {
            OpenTextEdit(player, sign, facingFront);
            return true;
        }
        return false;
    }

    //ShouldTryToChainAnotherHangingSign lets hanging sign subclasses pass so HangingSignItem can place another sign against them
    protected virtual bool ShouldTryToChainAnotherHangingSign(ServerPlayer player, BlockState state, SignEntity sign,
        ItemStack stack, Direction face) => false;

    //OpenTextEdit sets the allowed editor and opens the client sign editor, maps to vanilla openTextEdit
    public void OpenTextEdit(ServerPlayer player, SignEntity sign, bool isFrontText)
    {
        sign.SetAllowedPlayerEditor(player.Uuid);
        player.Connection.Send(new ClientboundOpenSignEditorPacket(sign.Pos, isFrontText));
    }

    //OtherPlayerIsEditingSign whether another player currently owns the edit lock, maps to vanilla otherPlayerIsEditingSign
    protected static bool OtherPlayerIsEditingSign(ServerPlayer player, SignEntity sign)
        => sign.GetPlayerWhoMayEdit() is { } editor && editor != player.Uuid;

    //HasEditableText whether every line is empty or plain text, maps to vanilla hasEditableText
    protected static bool HasEditableText(ServerPlayer player, SignEntity sign, bool isFrontText)
        => sign.GetText(isFrontText).GetMessages(player.IsTextFilteringEnabled())
            .All(message => message.GetString().Length == 0 || message.Contents is PlainTextContents);

    //MayBuild adventure and spectator players cannot edit or wax signs, maps to vanilla player.mayBuild
    protected static bool MayBuild(ServerPlayer player) => !player.GameType.IsBlockPlacingRestricted;

    //PlayApplicatorSound plays the use sound the NC applicator item implementations do not play themselves
    private static void PlayApplicatorSound(ServerLevel level, BlockPos pos, ItemStack stack)
    {
        if (stack.IsEmpty() && stack.GetTypeHolder() is null) return;
        var item = stack.GetItem();
        var sound = item switch
        {
            DyeItem => DyeUseSound,
            GlowInkSacItem => GlowInkSacUseSound,
            InkSacItem => InkSacUseSound,
            _ => null,
        };
        if (sound is not null) level.PlaySound(sound, SoundSource.Blocks, pos, 1.0f, 1.0f);
    }

    //SignEntity sign block entity storing both text faces, wax state and edit lock, maps to vanilla SignBlockEntity
    public class SignEntity : BlockEntity
    {
        private readonly SignEntityModel _text;
        private bool _isWaxed;
        private Guid? _playerWhoMayEdit;

        public SignEntity(BlockPos pos) : this(SignEntityType.Instance, pos) { }

        protected SignEntity(BlockEntityType type, BlockPos pos) : base(type, pos)
            => _text = new SignEntityModel(pos);

        //TextEntity the wrapped text holder used by NC's SignApplicator items
        public SignEntityModel TextEntity => _text;

        public SignTextModel GetText(bool isFrontText) => _text.GetText(isFrontText);

        public bool SetText(SignTextModel text, bool isFrontText)
        {
            if (ReferenceEquals(_text.GetText(isFrontText), text)) return false;
            _text.SetText(text, isFrontText);
            MarkUpdated();
            return true;
        }

        public bool UpdateText(Func<SignTextModel, SignTextModel> updater, bool isFrontText)
        {
            var current = _text.GetText(isFrontText);
            var updated = updater(current);
            if (ReferenceEquals(current, updated)) return false;
            _text.SetText(updated, isFrontText);
            MarkUpdated();
            return true;
        }

        //IsFacingFrontText whether the player stands on the side carrying the front face, maps to vanilla isFacingFrontText
        public bool IsFacingFrontText(ServerPlayer player)
        {
            if (Level is not ServerLevel level) return true;
            if (level.GetBlockState(Pos) is not { } state || state.Owner is not SignBlock sign) return true;
            var offset = sign.GetSignHitboxCenterPosition(state);
            var xd = player.Pos.X - (Pos.X + offset.X);
            var zd = player.Pos.Z - (Pos.Z + offset.Z);
            var signYRot = sign.GetYRotationDegrees(state);
            var playerYRot = (float)(Mth.Atan2(zd, xd) * (180.0 / Math.PI)) - 90.0f;
            return Mth.DegreesDifferenceAbs(signYRot, playerYRot) <= 90.0f;
        }

        public virtual int GetTextLineHeight() => 10;

        public virtual int GetMaxTextLineWidth() => 90;

        //IsWaxed whether the sign text is locked from editing, maps to vanilla isWaxed
        public bool IsWaxed => _isWaxed;

        //SetWaxed updates the waxed flag and resyncs the block entity, maps to vanilla setWaxed
        public bool SetWaxed(bool isWaxed)
        {
            if (_isWaxed == isWaxed) return false;
            _isWaxed = isWaxed;
            MarkUpdated();
            return true;
        }

        //GetPlayerWhoMayEdit the player allowed to send an edit, maps to vanilla getPlayerWhoMayEdit
        public Guid? GetPlayerWhoMayEdit() => _playerWhoMayEdit;

        //SetAllowedPlayerEditor assigns or clears the edit lock, maps to vanilla setAllowedPlayerEditor
        public void SetAllowedPlayerEditor(Guid? playerUuid) => _playerWhoMayEdit = playerUuid;

        //CanExecuteClickCommands whether waxed text contains a run-command click event, maps to vanilla canExecuteClickCommands
        public bool CanExecuteClickCommands(bool isFrontText, ServerPlayer player)
            => _isWaxed && GetText(isFrontText).HasAnyClickCommands(player);

        //ExecuteClickCommandsIfPresent runs every run-command click event on one face, maps to vanilla executeClickCommandsIfPresent
        public bool ExecuteClickCommandsIfPresent(ServerLevel level, ServerPlayer player, BlockPos pos, bool isFrontText)
        {
            var executed = false;
            foreach (var message in GetText(isFrontText).GetMessages(player.IsTextFilteringEnabled()))
            {
                if (message.Style.ClickEvent is not ClickEvent.RunCommand command) continue;
                player.Server?.Commands.Execute(player, command.Command);
                executed = true;
            }
            return executed;
        }

        //GetSignInteractionFailedSoundEvent sound played when interacting with a waxed sign, maps to vanilla getSignInteractionFailedSoundEvent
        public virtual SoundEvent GetSignInteractionFailedSoundEvent() => SignBlock.WaxedSignInteractFailSound;

        //MarkUpdated persists and resyncs the block entity after text, wax or lock changes
        public void MarkUpdated() => Level?.BlockEntityChanged(Pos);

        //Tick drops the edit lock when the allowed editor is gone or too far away, maps to vanilla SignBlockEntity.tick
        public override void Tick()
        {
            if (_playerWhoMayEdit is not { } uuid || Level is not ServerLevel level) return;
            var player = level.GetEntity(uuid);
            if (player is null || player.Pos.DistanceToSqr(Vec3.AtCenterOf(Pos)) > 64.0)
                _playerWhoMayEdit = null;
        }

        public override void SaveAdditional(CompoundTag tag)
        {
            base.SaveAdditional(tag);
            var front = SignTextModel.DirectCodec.EncodeStart(NbtOps.Instance, _text.FrontText);
            if (front.Result().IsPresent) tag.Put("front_text", front.GetOrThrow());
            var back = SignTextModel.DirectCodec.EncodeStart(NbtOps.Instance, _text.BackText);
            if (back.Result().IsPresent) tag.Put("back_text", back.GetOrThrow());
            tag.PutBoolean("is_waxed", _isWaxed);
        }

        public override void LoadAdditional(CompoundTag tag)
        {
            base.LoadAdditional(tag);
            if (tag.GetCompound("front_text") is { } frontTag)
            {
                var parsed = SignTextModel.DirectCodec.Parse(NbtOps.Instance, frontTag).Result();
                if (parsed.IsPresent) _text.SetText(parsed.Get(), true);
            }
            if (tag.GetCompound("back_text") is { } backTag)
            {
                var parsed = SignTextModel.DirectCodec.Parse(NbtOps.Instance, backTag).Result();
                if (parsed.IsPresent) _text.SetText(parsed.Get(), false);
            }
            _isWaxed = tag.GetBooleanOr("is_waxed", false);
        }
    }

    //HangingSignEntity sign block entity variant with narrower text lines and its own interaction failure sound, maps to vanilla HangingSignBlockEntity
    public sealed class HangingSignEntity : SignEntity
    {
        public HangingSignEntity(BlockPos pos) : base(HangingSignEntityType.Instance, pos) { }

        public override int GetTextLineHeight() => 9;

        public override int GetMaxTextLineWidth() => 60;

        public override SoundEvent GetSignInteractionFailedSoundEvent() => SignBlock.WaxedHangingSignInteractFailSound;
    }

    //SignEntityType block entity type for standing and wall signs, maps to vanilla BlockEntityTypes.SIGN
    public sealed class SignEntityType : BlockEntityType
    {
        public static readonly SignEntityType Instance = new();

        public override Identifier Id => Identifier.WithDefaultNamespace("sign");

        public override int RawId => 7;

        public override BlockEntity Create(BlockPos pos) => new SignEntity(pos);
    }

    //HangingSignEntityType block entity type for ceiling and wall hanging signs, maps to vanilla BlockEntityTypes.HANGING_SIGN
    public sealed class HangingSignEntityType : BlockEntityType
    {
        public static readonly HangingSignEntityType Instance = new();

        public override Identifier Id => Identifier.WithDefaultNamespace("hanging_sign");

        public override int RawId => 8;

        public override BlockEntity Create(BlockPos pos) => new HangingSignEntity(pos);
    }
}

//RotationSegment angle quantization helper for the sixteen sign/head rotations, maps to vanilla RotationSegment
public static class RotationSegment
{
    private static readonly SegmentedAnglePrecision SegmentedAngle16 = new(4);

    public static int GetMaxSegmentIndex() => SegmentedAngle16.Mask;

    public static int ConvertToSegment(Direction direction) => SegmentedAngle16.FromDirection(direction);

    public static int ConvertToSegment(float rotDegrees) => SegmentedAngle16.FromDegrees(rotDegrees);

    public static Optional<Direction> ConvertToDirection(int segment) => segment switch
    {
        0 => Optional<Direction>.Of(Direction.North),
        4 => Optional<Direction>.Of(Direction.East),
        8 => Optional<Direction>.Of(Direction.South),
        12 => Optional<Direction>.Of(Direction.West),
        _ => Optional<Direction>.Empty(),
    };

    public static float ConvertToDegrees(int segment) => SegmentedAngle16.ToDegrees(segment);
}

//WoodType wood tier metadata used by signs, maps to vanilla net.minecraft.world.level.block.state.properties.WoodType
//Only the name and sound presets are needed by the server-side sign behavior; the BlockSetType interaction hooks are not modeled here
public sealed class WoodType
{
    private static readonly Dictionary<string, WoodType> ByName = new(StringComparer.Ordinal);
    private static readonly List<WoodType> AllTypes = new();

    public static readonly WoodType OAK = Register(new WoodType("oak", SoundType.Wood, SoundType.HangingSign));
    public static readonly WoodType SPRUCE = Register(new WoodType("spruce", SoundType.Wood, SoundType.HangingSign));
    public static readonly WoodType BIRCH = Register(new WoodType("birch", SoundType.Wood, SoundType.HangingSign));
    public static readonly WoodType ACACIA = Register(new WoodType("acacia", SoundType.Wood, SoundType.HangingSign));
    public static readonly WoodType CHERRY = Register(new WoodType("cherry", SoundType.CherryWood, SoundType.CherryWoodHangingSign));
    public static readonly WoodType JUNGLE = Register(new WoodType("jungle", SoundType.Wood, SoundType.HangingSign));
    public static readonly WoodType DARK_OAK = Register(new WoodType("dark_oak", SoundType.Wood, SoundType.HangingSign));
    public static readonly WoodType PALE_OAK = Register(new WoodType("pale_oak", SoundType.Wood, SoundType.HangingSign));
    public static readonly WoodType CRIMSON = Register(new WoodType("crimson", SoundType.NetherWood, SoundType.NetherWoodHangingSign));
    public static readonly WoodType WARPED = Register(new WoodType("warped", SoundType.NetherWood, SoundType.NetherWoodHangingSign));
    public static readonly WoodType MANGROVE = Register(new WoodType("mangrove", SoundType.Wood, SoundType.HangingSign));
    public static readonly WoodType BAMBOO = Register(new WoodType("bamboo", SoundType.BambooWood, SoundType.BambooWoodHangingSign));

    public string Name { get; }
    public SoundType SoundType { get; }
    public SoundType HangingSignSoundType { get; }

    private WoodType(string name, SoundType soundType, SoundType hangingSignSoundType)
    {
        Name = name;
        SoundType = soundType;
        HangingSignSoundType = hangingSignSoundType;
    }

    private static WoodType Register(WoodType type)
    {
        ByName[type.Name] = type;
        AllTypes.Add(type);
        return type;
    }

    public static IReadOnlyList<WoodType> Values() => AllTypes;

    public static WoodType? ByNameOrNull(string name)
        => ByName.TryGetValue(name, out var type) ? type : null;

    //ForBlockName resolves the wood prefix of a sign registry path, oak when no known prefix matches
    public static WoodType ForBlockName(string blockName)
    {
        foreach (var type in AllTypes)
            if (blockName.StartsWith(type.Name + "_", StringComparison.Ordinal)) return type;
        return OAK;
    }
}

//BlockSupport shared support and placement helpers used by signs, skulls and banners
internal static class BlockSupport
{
    //IsSolid matches the vanilla legacySolid collision-shape test, maps to BlockStateBase.calculateSolid
    public static bool IsSolid(IBlockReader level, BlockPos pos, BlockState state)
    {
        if (state.Owner is not BlockBehaviour behaviour) return false;
        var getter = level as BlockGetter ?? EmptyBlockGetter.Instance;
        var shape = behaviour.GetCollisionShape(state, getter, pos, CollisionContext.Empty);
        if (shape.IsEmpty) return false;
        var bounds = shape.Bounds();
        var size = bounds.Size;
        return (size.X + size.Y + size.Z) / 3.0 >= 0.7291666666666666 || size.Y >= 1.0;
    }

    //IsFaceSturdy checks one face with the given support tier using the live level when it is a BlockGetter
    public static bool IsFaceSturdy(IBlockReader level, BlockPos pos, BlockState state, Direction direction, SupportType type)
        => state.Owner is BlockBehaviour behaviour
            && type.IsSupporting(state, level as BlockGetter ?? EmptyBlockGetter.Instance, pos, direction);

    //PlacementDirections approximates vanilla getNearestLookingDirections using the player's look direction
    //NC's placement hook receives a single nearest looking direction instead of the six-element ordered array
    public static IEnumerable<Direction> PlacementDirections(Direction horizontalFacing, Direction lookingDirection)
    {
        var primary = lookingDirection.IsHorizontal
            ? lookingDirection
            : (horizontalFacing.IsHorizontal ? horizontalFacing : Direction.North);
        yield return primary;
        yield return primary.ClockWise;
        yield return primary.CounterClockWise;
        yield return primary.Opposite;
    }
}
