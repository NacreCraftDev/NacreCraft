using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using StateDirection = NacreCraft.Registry.Enums.Direction;

namespace NacreCraft.Game.World.Level.Block;

//CocoaBlock cocoa pod attached to jungle log sides, maps to vanilla net.minecraft.world.level.block.CocoaBlock
//Grows through age 0-2 on random ticks and bone meal; ages four, and breaks when its supporting log side disappears
public class CocoaBlock : HorizontalDirectionalBlock, BonemealableBlock
{
    //MaxAge fully grown cocoa age, maps to vanilla MAX_AGE
    public const int MaxAge = 2;

    //AgeProperty cocoa age 0-2, maps to vanilla AGE (BlockStateProperties.AGE_2)
    public static readonly IntegerProperty AgeProperty = new("age", 0, 2);

    //ShapeByAge pod shape for each age, rotated to the four horizontal facings, maps to vanilla SHAPES
    private static readonly Dictionary<Direction, VoxelShape>[] ShapeByAge = BuildShapes();

    public CocoaBlock(string name) : base(name) { }

    //Properties states follow age|facing in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["age"] = AgeProperty,
        ["facing"] = FacingProperty,
    };

    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(AgeProperty, 0)
            .SetValue(FacingProperty, StateDirection.north);

    //BuildShapes builds and rotates the three pod sizes around the four horizontal sides, maps to vanilla SHAPES
    private static Dictionary<Direction, VoxelShape>[] BuildShapes()
    {
        var shapes = new Dictionary<Direction, VoxelShape>[MaxAge + 1];
        for (var age = 0; age <= MaxAge; age++)
        {
            var shape = NacreCraft.Registry.Block.Column(4 + (age * 2), 7 - (age * 2), 12.0)
                .Move(0.0, 0.0, (age - 5) / 16.0)
                .Optimize();
            shapes[age] = Shapes.RotateHorizontal(shape);
        }
        return shapes;
    }

    //Cocoa has collision, takes part in random ticks and is destroyed by pistons, maps to vanilla Properties
    public override bool RandomTicks => true;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //GetShape selects the pod size by age and rotates it to the facing, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => ShapeByAge[state.GetValue(AgeProperty)][state.GetValue(FacingProperty).ToPrimitive()];

    //CanSurvive the cell in the facing direction, where the pod attaches, must be in supports_cocoa, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var supportPos = pos.Offset(state.GetValue(FacingProperty).ToPrimitive());
        return level.GetBlockState(supportPos) is { } supportState && supportState.Is(BlockTags.SupportsCocoa);
    }

    //GetStateForPlacement checks the horizontal looking directions for a surviving attachment, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetStateForPlacement(level, pos, face, horizontalFacing, horizontalFacing);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
    {
        var baseDirection = lookingDirection.IsHorizontal ? lookingDirection : horizontalFacing;
        if (!baseDirection.IsHorizontal) baseDirection = Direction.North;
        var candidates = new[]
        {
            baseDirection,
            baseDirection.ClockWise,
            baseDirection.CounterClockWise,
            baseDirection.Opposite,
        };
        foreach (var direction in candidates)
        {
            var state = DefaultBlockState.SetValue(FacingProperty, direction.ToState());
            if (CanSurvive(level, pos, state)) return state;
        }
        return null;
    }

    //UpdateShape breaks the pod when the supporting side disappears, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour == state.GetValue(FacingProperty).ToPrimitive() && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //RandomTick advances the age with a one in five chance while below max age, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        var age = state.GetValue(AgeProperty);
        if (random.NextInt(5) != 0 || age >= MaxAge) return;
        level.SetBlock(pos, state.SetValue(AgeProperty, age + 1), BlockUpdateFlags.Clients);
    }

    //IsValidBonemealTarget bone meal progresses cocoa until max age, maps to vanilla isValidBonemealTarget
    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
        => state.GetValue(AgeProperty) < MaxAge;

    //IsBonemealSuccess bone meal always succeeds when the target is valid, maps to vanilla isBonemealSuccess
    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

    //PerformBonemeal advances the age by one capped at max age, maps to vanilla performBonemeal
    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        var age = Math.Min(MaxAge, state.GetValue(AgeProperty) + 1);
        level.SetBlock(pos, state.SetValue(AgeProperty, age), BlockUpdateFlags.Clients);
    }

    //Cocoa does not block pathfinding, maps to vanilla isPathfindable
    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;
}
