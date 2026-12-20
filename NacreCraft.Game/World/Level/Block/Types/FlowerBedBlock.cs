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
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//FlowerBedBlock pink petals and wildflowers, maps to vanilla net.minecraft.world.level.block.FlowerBedBlock
//A flat patch of one to four flower segments facing a horizontal direction; placement on the same block adds a segment
//and bone meal adds the next segment or pops an extra item once full
public class FlowerBedBlock : Blocks.VegetationBlock, BonemealableBlock
{
    //FacingProperty the starting corner direction of the segment ring, maps to vanilla FACING
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.HorizontalFacing;

    //AmountProperty number of flower segments 1-4, maps to vanilla FLOWER_AMOUNT
    public static readonly IntegerProperty AmountProperty = new("flower_amount", 1, 4);

    //BaseShapes the single quarter-cell segment shape rotated to each horizontal facing, maps to getShapeCalculator
    private static readonly Dictionary<Direction, VoxelShape> BaseShapes =
        Shapes.RotateHorizontal(NacreCraft.Registry.Block.Box(0.0, 0.0, 0.0, 8.0, 3.0, 8.0));

    private readonly string _name;

    public FlowerBedBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow facing|flower_amount in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
        ["flower_amount"] = AmountProperty,
    };

    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(FacingProperty, StateDirection.north)
            .SetValue(AmountProperty, 1);

    //Flower beds have no collision and are destroyed by pistons; they can be replaced to add segments, maps to vanilla Properties
    public override bool CanBeReplaced => true;

    public override bool HasCollision => false;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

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

    //GetStateForPlacement adds a segment when the clicked cell already holds this flower bed, maps to vanilla getStateForPlacement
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

    //IsValidBonemealTarget flower beds always accept bone meal, maps to vanilla isValidBonemealTarget
    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state) => true;

    //IsBonemealSuccess bone meal always succeeds, maps to vanilla isBonemealSuccess
    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

    //PerformBonemeal adds a segment up to four or drops an extra flower bed item once full, maps to vanilla performBonemeal
    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        var currentAmount = state.GetValue(AmountProperty);
        if (currentAmount < 4)
        {
            level.SetBlock(pos, state.SetValue(AmountProperty, currentAmount + 1), BlockUpdateFlags.Clients);
            return;
        }
        var item = NacreCraft.Game.World.Items.Items.ItemForBlock(this);
        if (item is null || ReferenceEquals(item, NacreCraft.Game.World.Items.Items.AIR)) return;
        PopResource(level, pos,
            new NacreCraft.Game.World.Items.ItemStack(item.BuiltInRegistryHolder, 1,
                NacreCraft.Game.World.Items.Component.DataComponentPatch.Empty));
    }
}
