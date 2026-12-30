using NacreCraft.Game.Server;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using DoubleBlockHalf = NacreCraft.Registry.Enums.DoubleBlockHalf;

namespace NacreCraft.Game.World.Level.Block;

//DoublePlantBlock double-height plant base, maps to vanilla net.minecraft.world.level.block.DoublePlantBlock
//Occupies two vertical cells; the upper half only survives above its own lower half and both halves are removed together without duplicate drops
public class DoublePlantBlock : Blocks.VegetationBlock
{
    private readonly string _name;

    public DoublePlantBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["half"] = BlockStateProperties.DoubleBlockHalfProperty,
    };

    protected override BlockState CreateDefaultState()
    {
        var state = base.CreateDefaultState();
        if (state.HasProperty(BlockStateProperties.DoubleBlockHalfProperty))
            state = state.SetValue(BlockStateProperties.DoubleBlockHalfProperty, DoubleBlockHalf.lower);
        return state;
    }

    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        var half = state.GetValue(BlockStateProperties.DoubleBlockHalfProperty);
        var neighborMatches = ReferenceEquals(neighbourState.Owner, this)
                              && neighbourState.GetValue(BlockStateProperties.DoubleBlockHalfProperty) != half;
        var keep = directionToNeighbour.AxisValue != Direction.Axis.Y
                   || (half == DoubleBlockHalf.lower) != (directionToNeighbour == Direction.Up)
                   || neighborMatches;
        if (!keep) return Blocks.AIR.DefaultBlockState;
        if (half == DoubleBlockHalf.lower && directionToNeighbour == Direction.Down
            && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        if (pos.Y < level.MaxBuildHeight - 1
            && level.GetBlockState(pos.Offset(Direction.Up)) is { Owner: BlockBehaviour above }
            && above.CanBeReplaced)
            return base.GetStateForPlacement(level, pos, face, horizontalFacing);
        return null;
    }

    public override void SetPlacedBy(ServerLevel level, BlockPos pos, BlockState state, ServerPlayer player)
    {
        var abovePos = pos.Offset(Direction.Up);
        var upperState = DefaultBlockState.SetValue(BlockStateProperties.DoubleBlockHalfProperty,
            DoubleBlockHalf.upper);
        level.SetBlock(abovePos, CopyWaterloggedFrom(level, abovePos, upperState), BlockUpdateFlags.All);
    }

    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        if (state.GetValue(BlockStateProperties.DoubleBlockHalfProperty) == DoubleBlockHalf.upper)
        {
            var below = pos.Offset(Direction.Down);
            return level.GetBlockState(below) is { } belowState
                   && ReferenceEquals(belowState.Owner, this)
                   && belowState.GetValue(BlockStateProperties.DoubleBlockHalfProperty) == DoubleBlockHalf.lower;
        }
        return base.CanSurvive(level, pos, state);
    }

    //PlaceAt places both halves together, maps to vanilla DoublePlantBlock.placeAt
    public static void PlaceAt(ServerLevel level, BlockState state, BlockPos lowerPos, int updateType)
    {
        var upperPos = lowerPos.Offset(Direction.Up);
        level.SetBlock(lowerPos, CopyWaterloggedFrom(level, lowerPos,
            state.SetValue(BlockStateProperties.DoubleBlockHalfProperty, DoubleBlockHalf.lower)), updateType);
        level.SetBlock(upperPos, CopyWaterloggedFrom(level, upperPos,
            state.SetValue(BlockStateProperties.DoubleBlockHalfProperty, DoubleBlockHalf.upper)), updateType);
    }

    //CopyWaterloggedFrom copies the water at the position into a waterlogged state, maps to vanilla DoublePlantBlock.copyWaterloggedFrom
    public static BlockState CopyWaterloggedFrom(ServerLevel level, BlockPos pos, BlockState state)
    {
        if (!state.HasProperty(BlockStateProperties.Waterlogged)) return state;
        return state.SetValue(BlockStateProperties.Waterlogged, level.GetFluidState(pos).IsWater);
    }

    //PlayerWillDestroy removes the bottom half without drops when a creative player breaks the top half, maps to vanilla DoublePlantBlock.playerWillDestroy
    public override void PlayerWillDestroy(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state)
    {
        if (player.GameType == NacreCraft.Game.World.Level.GameType.Creative)
            PreventDropFromBottomPart(level, pos, state, player);
    }

    //AffectNeighborsAfterRemoval removes the other half without drops so breaking one half only drops once, matching the NC door pattern
    public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
        bool movedByPiston)
    {
        var half = state.GetValue(BlockStateProperties.DoubleBlockHalfProperty);
        var otherPos = half == DoubleBlockHalf.lower ? pos.Offset(Direction.Up) : pos.Offset(Direction.Down);
        if (level.GetBlockState(otherPos) is not { } other
            || !ReferenceEquals(other.Owner, this)
            || other.GetValue(BlockStateProperties.DoubleBlockHalfProperty) == half)
            return;
        level.SetBlock(otherPos, Blocks.AIR.DefaultBlockState, BlockUpdateFlags.All);
    }

    //PreventDropFromBottomPart removes the bottom half of a broken upper half without drops, maps to vanilla DoublePlantBlock.preventDropFromBottomPart
    protected static void PreventDropFromBottomPart(ServerLevel level, BlockPos pos, BlockState state,
        ServerPlayer player)
    {
        if (state.GetValue(BlockStateProperties.DoubleBlockHalfProperty) != DoubleBlockHalf.upper) return;
        var bottomPos = pos.Offset(Direction.Down);
        if (level.GetBlockState(bottomPos) is not { } bottomState
            || !ReferenceEquals(bottomState.Owner, state.Owner)
            || bottomState.GetValue(BlockStateProperties.DoubleBlockHalfProperty) != DoubleBlockHalf.lower)
            return;
        var replacement = bottomState.FluidState.IsWater
            ? Blocks.WATER.DefaultBlockState
            : Blocks.AIR.DefaultBlockState;
        level.SetBlock(bottomPos, replacement, 35);
        level.LevelEvent(2001, bottomPos, bottomState.Id);
    }
}
