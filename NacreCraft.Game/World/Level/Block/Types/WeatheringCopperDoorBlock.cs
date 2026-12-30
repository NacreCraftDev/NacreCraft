using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.Enums;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using DoorHingeSide = NacreCraft.Registry.Enums.DoorHingeSide;
using DoubleBlockHalf = NacreCraft.Registry.Enums.DoubleBlockHalf;
using RegBlock = NacreCraft.Registry.Block;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;
using WeatherState = NacreCraft.Game.World.Level.Block.WeatheringCopperCollection.WeatherState;

namespace NacreCraft.Game.World.Level.Block;

//WeatheringCopperDoorBlock copper door that oxidizes over time, maps to vanilla net.minecraft.world.level.block.WeatheringCopperDoorBlock
//The vanilla DoorBlock base is local to Blocks.cs and sealed, so the two-cell door placement, hinge selection, redstone,
//water-free opening and support rules are implemented here directly alongside the age-driven random tick weathering
public class WeatheringCopperDoorBlock : BlockBehaviour, WeatheringCopper
{
    //CODEC block definition codec, maps to vanilla WeatheringCopperDoorBlock.CODEC
    //Fields follow vanilla order: block_set_type, weathering_state then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of3<WeatheringCopperDoorBlock, string, WeatherState, BlockPropertiesUnit>(
            BlockCodecs.BlockSetTypeCodec.FieldOf("block_set_type")
                .ForGetter<WeatheringCopperDoorBlock, string>(block => block.GetBlockSetType()),
            BlockCodecs.WeatherStateCodec.FieldOf("weathering_state")
                .ForGetter<WeatheringCopperDoorBlock, WeatherState>(block => block.GetAge()),
            BlockCodecs.PropertiesField<WeatheringCopperDoorBlock>(),
            (blockSetType, weatherState, _) =>
                new WeatheringCopperDoorBlock(CanonicalName(blockSetType, weatherState), blockSetType, weatherState)));

    public static readonly EnumProperty<NacreCraft.Registry.Enums.Direction> FacingProperty =
        BlockStateProperties.HorizontalFacing;
    public static readonly EnumProperty<DoubleBlockHalf> HalfProperty = BlockStateProperties.DoubleBlockHalfProperty;
    public static readonly EnumProperty<DoorHingeSide> HingeProperty = BlockStateProperties.DoorHinge;
    public static readonly BooleanProperty OpenProperty = BlockStateProperties.Open;
    public static readonly BooleanProperty PoweredProperty = BlockStateProperties.Powered;

    //DoorShapes door panel shapes, sixteen by sixteen by three, maps to vanilla SHAPES
    private static readonly Dictionary<Direction, VoxelShape> DoorShapes =
        Shapes.RotateHorizontal(NacreCraft.Registry.Block.BoxZ(16.0, 13.0, 16.0));

    private static readonly Vec3 CenterOfBlock = new(0.5, 0.5, 0.5);

    private readonly string _name;
    private readonly string _blockSetType;
    private readonly WeatherState _weatherState;

    public WeatheringCopperDoorBlock(string name) : this(name, WeatheringCopper.StateFromName(name)) { }

    public WeatheringCopperDoorBlock(string name, WeatherState weatherState)
        : this(name, BlockSetTypeFromName(name), weatherState) { }

    public WeatheringCopperDoorBlock(string name, string blockSetType, WeatherState weatherState)
    {
        _name = name;
        _blockSetType = blockSetType;
        _weatherState = weatherState;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //GetBlockSetType the block set type deciding door sounds and opening behavior, maps to vanilla DoorBlock.type
    public string GetBlockSetType() => _blockSetType;

    //Copper doors open by hand, have hardness 3 and no tool requirement, maps to vanilla BlockSetType.COPPER registration
    public bool CanOpenByHand => true;
    public override float DestroySpeed => 3.0f;

    //Properties states follow facing|half|hinge|open|powered in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
        ["half"] = HalfProperty,
        ["hinge"] = HingeProperty,
        ["open"] = OpenProperty,
        ["powered"] = PoweredProperty,
    };

    //Default state faces north, is the lower left closed half and unpowered, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(FacingProperty, NacreCraft.Registry.Enums.Direction.north)
            .SetValue(HalfProperty, DoubleBlockHalf.lower)
            .SetValue(HingeProperty, DoorHingeSide.left)
            .SetValue(OpenProperty, false)
            .SetValue(PoweredProperty, false);

    //GetShape closed hugs the facing side, open rotates to the left or right of the facing per the hinge, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
    {
        var facing = state.GetValue(FacingProperty).ToPrimitive();
        var doorDirection = state.GetValue(OpenProperty)
            ? state.GetValue(HingeProperty) == DoorHingeSide.right ? facing.CounterClockWise : facing.ClockWise
            : facing;
        return DoorShapes[doorDirection];
    }

    //GetStateForPlacement returns only the lower half, it fits only when the cell above can be replaced, the hinge side comes from both sides and the click position
    //A signal beside or above places it already open and powered, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection, Vec3 hitLocal)
    {
        var above = level.GetBlockState(pos.Offset(Direction.Up));
        if (above is not { Owner: BlockBehaviour aboveBlock } || !aboveBlock.CanBeReplaced) return null;
        var powered = level.HasNeighborSignal(pos) || level.HasNeighborSignal(pos.Offset(Direction.Up));
        return DefaultBlockState
            .SetValue(FacingProperty, horizontalFacing.ToState())
            .SetValue(HingeProperty, GetHinge(level, pos, horizontalFacing, hitLocal))
            .SetValue(PoweredProperty, powered)
            .SetValue(OpenProperty, powered)
            .SetValue(HalfProperty, DoubleBlockHalf.lower);
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetStateForPlacement(level, pos, face, horizontalFacing, lookingDirection, CenterOfBlock);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetStateForPlacement(level, pos, face, horizontalFacing, horizontalFacing, CenterOfBlock);

    //SetPlacedBy places the upper half right after the lower one, maps to vanilla setPlacedBy
    public override void SetPlacedBy(ServerLevel level, BlockPos pos, BlockState state, ServerPlayer player)
        => level.SetBlock(pos.Offset(Direction.Up),
            state.SetValue(HalfProperty, DoubleBlockHalf.upper),
            BlockUpdateFlags.Neighbours | BlockUpdateFlags.Clients);

    //UpdateShape the vertical neighbor changing re-aligns with the other half and a lone half disappears, maps to vanilla updateShape
    //Returning the neighbor's door state with our half copied keeps oxidation transitions of one half in sync with the other
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        var half = state.GetValue(HalfProperty);
        var neighbourAbove = directionToNeighbour == Direction.Up;
        if ((directionToNeighbour == Direction.Up || directionToNeighbour == Direction.Down)
            && (half == DoubleBlockHalf.lower) == neighbourAbove)
        {
            if (IsDoorOwner(neighbourState.Owner)
                && neighbourState.GetValue(HalfProperty) != half)
                return neighbourState.SetValue(HalfProperty, half);
            return Blocks.AIR.DefaultBlockState;
        }
        if (half == DoubleBlockHalf.lower && directionToNeighbour == Direction.Down
            && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        return state;
    }

    //CanSurvive the lower half needs support below and the upper needs itself below, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var below = pos.Offset(Direction.Down);
        var belowState = level.GetBlockState(below);
        if (state.GetValue(HalfProperty) == DoubleBlockHalf.lower)
            return belowState is { Owner: BlockBehaviour behaviour }
                && behaviour.IsFaceSturdy(level, below, belowState.Value, Direction.Up);
        return belowState is { } lower && ReferenceEquals(lower.Owner, this);
    }

    //AffectNeighborsAfterRemoval removes the other half without drops when this one is gone, mirrors NC's DoorBlock drop suppression
    //When this position is being replaced by another copper door state (weathering oxidation) both halves are kept so UpdateShape realigns them
    public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
        bool movedByPiston)
    {
        if (level.GetBlockState(pos) is { } replacement && IsDoorOwner(replacement.Owner)) return;
        var half = state.GetValue(HalfProperty);
        var otherPos = half == DoubleBlockHalf.lower ? pos.Offset(Direction.Up) : pos.Offset(Direction.Down);
        if (level.GetBlockState(otherPos) is not { } other
            || !ReferenceEquals(other.Owner, this)
            || other.GetValue(HalfProperty) == half)
            return;
        level.SetBlock(otherPos, Blocks.AIR.DefaultBlockState,
            BlockUpdateFlags.Neighbours | BlockUpdateFlags.Clients);
    }

    //IsPathfindable doors are passable on land and in air when open, never in water, maps to vanilla isPathfindable
    public override bool IsPathfindable(BlockState state, PathComputationType type) => type switch
    {
        PathComputationType.WATER => false,
        _ => state.GetValue(OpenProperty),
    };

    //IsOpen whether the door state is open, maps to vanilla isOpen
    public bool IsOpen(BlockState state) => state.GetValue(OpenProperty);

    //UseOn bare-hand open and close, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
    {
        if (!CanOpenByHand) return false;
        var updated = state.Cycle(OpenProperty);
        level.SetBlock(pos, updated, BlockUpdateFlags.Clients);
        PlaySound(level, pos, updated.GetValue(OpenProperty));
        return true;
    }

    //NeighborChanged opens and marks powered when a signal appears on itself or the other half, maps to vanilla neighborChanged
    public override void NeighborChanged(ServerLevel level, BlockPos pos, BlockState state, RegBlock changedBlock,
        bool movedByPiston)
    {
        if (ReferenceEquals(changedBlock, this)) return;
        var other = pos.Offset(state.GetValue(HalfProperty) == DoubleBlockHalf.lower ? Direction.Up : Direction.Down);
        var signal = level.HasNeighborSignal(pos) || level.HasNeighborSignal(other);
        if (signal == state.GetValue(PoweredProperty)) return;
        if (signal != state.GetValue(OpenProperty)) PlaySound(level, pos, signal);
        level.SetBlock(pos, state.SetValue(PoweredProperty, signal).SetValue(OpenProperty, signal),
            BlockUpdateFlags.Clients);
    }

    //OnExplosionHit a wind charge opens an unpowered lower half, maps to vanilla onExplosionHit
    public override void OnExplosionHit(BlockState state, ServerLevel level, BlockPos pos, NacreCraft.Game.World.Level.Explosion explosion,
        Action<ItemStack, BlockPos> onHit)
    {
        if (explosion.CanTriggerBlocks && state.GetValue(HalfProperty) == DoubleBlockHalf.lower
            && !state.GetValue(PoweredProperty))
            SetOpen(level, state, pos, !state.GetValue(OpenProperty));
        base.OnExplosionHit(state, level, pos, explosion, onHit);
    }

    //SetOpen opens or closes a door half and plays the sound, maps to vanilla setOpen
    public void SetOpen(ServerLevel level, BlockState state, BlockPos pos, bool shouldOpen)
    {
        if (state.GetValue(OpenProperty) == shouldOpen) return;
        level.SetBlock(pos, state.SetValue(OpenProperty, shouldOpen), BlockUpdateFlags.Clients);
        PlaySound(level, pos, shouldOpen);
    }

    //SetOpen entity-aware overload kept for vanilla call-shape parity, maps to vanilla setOpen
    public void SetOpen(NacreCraft.Registry.Entity? sourceEntity, ServerLevel level, BlockState state, BlockPos pos,
        bool shouldOpen)
        => SetOpen(level, state, pos, shouldOpen);

    //PlaySound open and close sound, the pitch jitters between 0.9 and 1.0, maps to vanilla playSound
    private void PlaySound(ServerLevel level, BlockPos pos, bool opening)
    {
        var sound = opening ? SoundEvents.CopperDoorOpen : SoundEvents.CopperDoorClose;
        level.PlaySound(sound, SoundSource.Blocks, pos, 1f, Random.Shared.NextSingle() * 0.1f + 0.9f);
        level.GameEvent(null, opening ? GameEvent.BlockOpen : GameEvent.BlockClose, pos);
    }

    //GetHinge hinge side decision, it first checks the left and right columns for blocking blocks and existing lower door halves, and only falls back to which side of the door the click is on
    //Maps to vanilla getHinge
    private static DoorHingeSide GetHinge(ServerLevel level, BlockPos pos, Direction placeDirection, Vec3 hitLocal)
    {
        var abovePos = pos.Offset(Direction.Up);
        var leftDirection = placeDirection.CounterClockWise;
        var leftPos = pos.Offset(leftDirection);
        var rightDirection = placeDirection.ClockWise;
        var rightPos = pos.Offset(rightDirection);
        var leftState = level.GetBlockState(leftPos);
        var leftAboveState = level.GetBlockState(abovePos.Offset(leftDirection));
        var rightState = level.GetBlockState(rightPos);
        var rightAboveState = level.GetBlockState(abovePos.Offset(rightDirection));
        var balance = (IsFullBlock(leftState, leftPos) ? -1 : 0)
            + (IsFullBlock(leftAboveState, abovePos.Offset(leftDirection)) ? -1 : 0)
            + (IsFullBlock(rightState, rightPos) ? 1 : 0)
            + (IsFullBlock(rightAboveState, abovePos.Offset(rightDirection)) ? 1 : 0);
        var doorLeft = IsLowerDoor(leftState);
        var doorRight = IsLowerDoor(rightState);
        if (doorLeft && !doorRight || balance > 0) return DoorHingeSide.right;
        if (doorRight && !doorLeft || balance < 0) return DoorHingeSide.left;
        var stepX = placeDirection.StepX;
        var stepZ = placeDirection.StepZ;
        var right = stepX < 0 && hitLocal.Z < 0.5 || stepX > 0 && hitLocal.Z > 0.5
            || stepZ < 0 && hitLocal.X > 0.5 || stepZ > 0 && hitLocal.X < 0.5;
        return right ? DoorHingeSide.right : DoorHingeSide.left;
    }

    //IsFullBlock whether this state's collision shape fills the block, maps to vanilla isCollisionShapeFullBlock
    private static bool IsFullBlock(BlockState? state, BlockPos pos)
        => state is { Owner: BlockBehaviour behaviour }
            && behaviour.IsCollisionShapeFullBlock(state.Value, EmptyBlockGetter.Instance, pos);

    //IsLowerDoor whether this state is the lower half of another door, maps to doorLeft/doorRight in vanilla getHinge
    private static bool IsLowerDoor(BlockState? state)
    {
        if (state is not { } doorState) return false;
        return IsDoorOwner(doorState.Owner)
            && doorState.HasProperty(HalfProperty)
            && doorState.GetValue(HalfProperty) == DoubleBlockHalf.lower;
    }

    private static bool IsDoorOwner(RegBlock owner)
        => owner is WeatheringCopperDoorBlock || owner is Blocks.DoorBlock;

    //Rotate turns the facing with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing and cycles the hinge, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
    {
        if (mirror == StructureMirror.None) return state;
        var rotated = Rotate(state,
            StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));
        return rotated.Cycle(HingeProperty);
    }

    //RandomTicks participates in random ticks, maps to vanilla isRandomlyTicking
    public override bool RandomTicks => true;

    //IsRandomlyTicking only blocks with a next oxidation stage keep ticking, maps to vanilla isRandomlyTicking
    public bool IsRandomlyTicking(BlockState state) => WeatheringCopper.GetNext(state.Owner).IsPresent;

    //RandomTick advances oxidation on the lower half only, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!IsRandomlyTicking(state)) return;
        if (state.GetValue(HalfProperty) != DoubleBlockHalf.lower) return;
        ((ChangeOverTimeBlock<WeatherState>)this).ChangeOverTime(state, level, pos, random);
    }

    //GetAge the configured oxidation stage, maps to vanilla getAge
    public WeatherState GetAge() => _weatherState;

    //BlockSetTypeFromName infers the vanilla block set type from the registry name, copper doors always use copper
    private static string BlockSetTypeFromName(string name)
    {
        if (name.Contains("copper_door", StringComparison.Ordinal)) return "copper";
        const string suffix = "_door";
        return name.EndsWith(suffix, StringComparison.Ordinal) ? name[..^suffix.Length] : "copper";
    }

    //CanonicalName recovers a registry path from the decoded block set type and oxidation stage
    private static string CanonicalName(string blockSetType, WeatherState state)
        => blockSetType != "copper"
            ? blockSetType + "_door"
            : state switch
            {
                WeatherState.Exposed => "exposed_copper_door",
                WeatherState.Weathered => "weathered_copper_door",
                WeatherState.Oxidized => "oxidized_copper_door",
                _ => "copper_door",
            };

    //GetNext the next oxidation state with copied properties, maps to vanilla getNext
    public Optional<BlockState> GetNext(BlockState state) => WeatheringCopper.NextState(state);

    //GetChanceModifier oxidation chance multiplier for the current stage, maps to vanilla getChanceModifier
    public float GetChanceModifier() => WeatheringCopper.ChanceModifierFor(_weatherState);
}
