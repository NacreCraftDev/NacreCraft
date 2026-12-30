using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//LeafLitterBlock leaf litter, maps to vanilla net.minecraft.world.level.block.LeafLitterBlock
//A replaceable one-pixel sheet of one to four leaf segments facing a horizontal direction; placement on the same block adds a segment
public class LeafLitterBlock : Blocks.VegetationBlock
{
    //FacingProperty the starting corner direction of the segment ring, maps to vanilla FACING
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.HorizontalFacing;

    //AmountProperty number of leaf segments 1-4, maps to vanilla SEGMENT_AMOUNT
    public static readonly IntegerProperty AmountProperty = new("segment_amount", 1, 4);

    //BaseShapes the single quarter-cell segment shape rotated to each horizontal facing, maps to getShapeCalculator
    private static readonly Dictionary<Direction, VoxelShape> BaseShapes =
        Shapes.RotateHorizontal(NacreCraft.Registry.Block.Box(0.0, 0.0, 0.0, 8.0, 1.0, 8.0));

    private readonly string _name;

    public LeafLitterBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow facing|segment_amount in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
        ["segment_amount"] = AmountProperty,
    };

    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(FacingProperty, StateDirection.north)
            .SetValue(AmountProperty, 1);

    //Leaf litter is replaceable, has no collision and is destroyed by pistons, maps to vanilla Properties
    public override bool CanBeReplaced => true;

    public override bool HasCollision => false;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //CanSurvive leaf litter sits on any block with a sturdy upward face, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var belowPos = pos.Offset(Direction.Down);
        return level.GetBlockState(belowPos) is { } below
               && below.Owner is BlockBehaviour behaviour
               && behaviour.IsFaceSturdy(level, belowPos, below, Direction.Up);
    }

    //GetShape unions the quarter segments around the facing and wraps them in one encompassing box, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
    {
        var shape = Shapes.Empty();
        var direction = state.GetValue(FacingProperty).ToPrimitive();
        var count = state.GetValue(AmountProperty);
        for (var i = 0; i < count; i++)
        {
            shape = Shapes.Or(shape, BaseShapes[direction]);
            direction = direction.CounterClockWise;
        }
        return shape.SingleEncompassing();
    }

    //GetStateForPlacement adds a segment when the clicked cell already holds leaf litter, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        if (level.GetBlockState(pos) is { } existing && ReferenceEquals(existing.Owner, this))
            return existing.SetValue(AmountProperty, Math.Min(4, existing.GetValue(AmountProperty) + 1));
        return DefaultBlockState.SetValue(FacingProperty, horizontalFacing.Opposite.ToState());
    }

    //Rotate turns the facing with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));
}
