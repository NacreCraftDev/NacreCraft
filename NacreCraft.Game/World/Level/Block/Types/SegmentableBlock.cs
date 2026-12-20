using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Context;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using RegBlock = NacreCraft.Registry.Block;
using StateDirection = NacreCraft.Registry.Enums.Direction;

namespace NacreCraft.Game.World.Level.Block;

//SegmentableBlock behavior contract for blocks made of 1-4 segments in one cell, maps to vanilla net.minecraft.world.level.block.SegmentableBlock
//Segments are added one at a time by clicking again with the same item and shape their union clockwise from FACING
//The segment count property generic is passed by the implementer: flower beds use flower_amount while vanilla's default AMOUNT is segment_amount
public interface SegmentableBlock
{
    //MIN_SEGMENT minimum segment count, maps to vanilla MIN_SEGMENT
    const int MinSegment = 1;

    //MAX_SEGMENT maximum segment count, maps to vanilla MAX_SEGMENT
    const int MaxSegment = 4;

    //AMOUNT default segment count property, maps to vanilla BlockStateProperties.SEGMENT_AMOUNT
    //The shared BlockStateProperties does not carry it yet, so it is declared here with the vanilla name and range
    public static readonly IntegerProperty AMOUNT = new("segment_amount", MinSegment, MaxSegment);

    //GetShapeCalculator builds the shape function that unions the clockwise quarter shapes for the current amount, maps to vanilla getShapeCalculator
    public Func<BlockState, VoxelShape> GetShapeCalculator(EnumProperty<StateDirection> facing, IntegerProperty amount)
    {
        var shapes = Shapes.RotateHorizontal(RegBlock.Box(0.0, 0.0, 0.0, 8.0, GetShapeHeight(), 8.0));
        return state =>
        {
            var shape = Shapes.Empty();
            var direction = state.GetValue(facing).ToPrimitive();
            var count = state.GetValue(amount);
            for (var i = 0; i < count; i++)
            {
                shape = Shapes.Or(shape, shapes[direction]);
                direction = direction.CounterClockWise;
            }
            return shape.SingleEncompassing();
        };
    }

    //GetSegmentAmountProperty the property carrying the segment count, maps to vanilla getSegmentAmountProperty
    IntegerProperty GetSegmentAmountProperty() => AMOUNT;

    //GetShapeHeight the segment height in pixels, maps to vanilla getShapeHeight
    double GetShapeHeight() => 1.0;

    //CanBeReplaced a matching item placed again on a non-full segmentable block adds one segment, maps to vanilla canBeReplaced
    bool CanBeReplaced(BlockState state, BlockPlaceContext context, IntegerProperty segment)
    {
        if (context.IsSecondaryUseActive() || state.GetValue(segment) >= MaxSegment) return false;
        var held = context.GetItemInHand();
        if (held.IsEmpty()) return false;
        var blockItem = NacreCraft.Game.World.Items.Items.ItemForBlock(state.Owner);
        return blockItem is not null && ReferenceEquals(held.GetItem(), blockItem);
    }

    //GetStateForPlacement adds one segment when placed on the same block, otherwise places one segment facing opposite the player, maps to vanilla getStateForPlacement
    BlockState GetStateForPlacement(BlockPlaceContext context, NacreCraft.Registry.Block block, IntegerProperty segment,
        EnumProperty<StateDirection> facing)
    {
        var placedOn = context.GetLevel().GetBlockState(context.GetClickedPos());
        if (placedOn is { } existing && ReferenceEquals(existing.Owner, block))
            return existing.SetValue(segment, Math.Min(MaxSegment, existing.GetValue(segment) + 1));
        return block.DefaultBlockState.SetValue(facing, context.GetHorizontalDirection().Opposite.ToState());
    }
}
