using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//GrowingPlantBlock base of the head/body plant family, maps to vanilla net.minecraft.world.level.block.GrowingPlantBlock
//Cave vines, twisting vines, weeping vines and kelp all share this vertical growth column: the head grows forward and
//the body converts into the head when its own forward cell is no longer part of the column
public class GrowingPlantBlock : BlockBehaviour
{
    //GrowthDirection the direction the column grows in, UP for kelp and twisting vines, DOWN for cave and weeping vines
    protected readonly Direction GrowthDirection;

    //ScheduleFluidTicks whether this plant sits in water and must reschedule the water tick, only kelp does
    protected readonly bool ScheduleFluidTicks;

    //Shape visual shape of this segment
    protected readonly VoxelShape Shape;

    private readonly string _name;

    public GrowingPlantBlock(string name)
        : this(name, Direction.Up, Shapes.Block(), false)
    {
    }

    public GrowingPlantBlock(string name, Direction growthDirection, VoxelShape shape, bool scheduleFluidTicks)
    {
        _name = name;
        GrowthDirection = growthDirection;
        Shape = shape;
        ScheduleFluidTicks = scheduleFluidTicks;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Growing plants have no collision, do not occlude light and are destroyed by pistons, maps to vanilla Properties
    public override bool HasCollision => false;

    public override bool CanOcclude => false;

    public override bool HasFluidState => ScheduleFluidTicks;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //GetStateForPlacement when the forward cell already belongs to the column the placed segment is a body, otherwise
    //the head state with a random age, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        var forwardPos = pos.Offset(GrowthDirection);
        if (level.GetBlockState(forwardPos) is { } forwardState
            && (IsHeadState(forwardState) || IsBodyState(forwardState)))
            return GetBodyBlock().DefaultBlockState;
        return GetStateForPlacement(level.Random);
    }

    //GetStateForPlacement the head state for placement, heads randomize their age, bodies keep the default state
    //maps to vanilla getStateForPlacement(RandomSource)
    public virtual BlockState GetStateForPlacement(RandomSource random) => DefaultBlockState;

    //IsHeadState whether the state is the matching head block; overridable so a structurally compatible head can be used
    protected virtual bool IsHeadState(BlockState state) => ReferenceEquals(state.Owner, GetHeadBlock());

    //IsBodyState whether the state is the matching body block
    protected virtual bool IsBodyState(BlockState state) => ReferenceEquals(state.Owner, GetBodyBlock());

    //CanSurvive the cell opposite the growth direction must hold the plant: a head, a body, or a sturdy face
    //maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var attachedToPos = pos.Offset(GrowthDirection.Opposite);
        if (level.GetBlockState(attachedToPos) is not { } attachedToState) return false;
        if (!CanAttachTo(attachedToState)) return false;
        return IsHeadState(attachedToState)
            || IsBodyState(attachedToState)
            || (attachedToState.Owner is BlockBehaviour behaviour
                && behaviour.IsFaceSturdy(level, attachedToPos, attachedToState, GrowthDirection));
    }

    //Tick when support is gone destroy this segment with drops, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!CanSurvive(level, pos, state))
            level.BlockUpdateSink?.DestroyBlock(pos, true, BlockUpdateFlags.UpdateLimitDefault);
    }

    //CanAttachTo extra attachment refusal a block type may add, kelp rejects the cannot_support_kelp tag
    protected virtual bool CanAttachTo(BlockState state) => true;

    //CanAttachToInternal bridge for a body to reuse its head's attachment rule
    internal bool CanAttachToInternal(BlockState state) => CanAttachTo(state);

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => Shape;

    //GetHeadBlock the head segment of this plant family; a single-block plant is its own head
    protected virtual NacreCraft.Registry.Block GetHeadBlock() => this;

    //GetBodyBlock the body segment of this plant family; a single-block plant is its own body
    protected virtual NacreCraft.Registry.Block GetBodyBlock() => this;
}
