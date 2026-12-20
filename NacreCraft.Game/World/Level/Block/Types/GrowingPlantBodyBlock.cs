using NacreCraft.Game.World.Level.Material;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//GrowingPlantBodyBlock base of the body segments, maps to vanilla net.minecraft.world.level.block.GrowingPlantBodyBlock
//A body converts into a head when its forward cell stops being part of the column, finds the tip above for bone meal
//and lets the tip perform the actual growth
public class GrowingPlantBodyBlock : GrowingPlantBlock, BonemealableBlock
{
    public GrowingPlantBodyBlock(string name)
        : this(name, Direction.Up, Shapes.Block(), false)
    {
    }

    public GrowingPlantBodyBlock(string name, Direction growthDirection, VoxelShape shape, bool scheduleFluidTicks)
        : base(name, growthDirection, shape, scheduleFluidTicks)
    {
    }

    //UpdateHeadAfterConvertedFromBody converts the body state into the head state when the body becomes the new tip
    //cave vines carry their berries property through this conversion, maps to vanilla updateHeadAfterConvertedFromBody
    protected virtual BlockState UpdateHeadAfterConvertedFromBody(BlockState bodyState, BlockState headState)
        => headState;

    //UpdateShape schedules a support retry when the attachment cell disappears, converts into a head when the forward
    //cell is no longer part of the column, and reschedules the water tick for underwater plants; maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour == GrowthDirection.Opposite && !CanSurvive(level, pos, state))
            level.ScheduleTick(pos, this, 1);
        if (directionToNeighbour == GrowthDirection && !IsBodyState(neighbourState) && !IsHeadState(neighbourState))
            return UpdateHeadAfterConvertedFromBody(state, CreateHeadState(level.Random));
        if (ScheduleFluidTicks)
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //CreateHeadState the head state placed when a body converts, randomizes the age for a normal head
    //maps to vanilla headBlock.getStateForPlacement(random)
    protected virtual BlockState CreateHeadState(RandomSource random)
    {
        var head = GetHeadBlock();
        if (head is GrowingPlantHeadBlock headBlock) return headBlock.GetStateForPlacement(random);
        return head.DefaultBlockState.TrySetValue(GrowingPlantHeadBlock.Age25, random.NextInt(25));
    }

    //IsValidBonemealTarget whether the tip has room to grow forward, maps to vanilla isValidBonemealTarget
    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
    {
        if (FindHeadPos(level, pos) is not { } headPos) return false;
        var growthPos = headPos.Offset(GrowthDirection);
        return level.GetBlockState(growthPos) is { } growthState
            && CanGrowIntoHead(growthState)
            && GrowingPlantHeadBlock.IsInsideBuildHeight(level, growthPos);
    }

    //IsBonemealSuccess bone meal always succeeds when the target is valid, maps to vanilla isBonemealSuccess
    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

    //PerformBonemeal delegates the growth to the tip found at the top of the body chain, maps to vanilla performBonemeal
    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        if (FindHeadPos(level, pos) is { } headPos && level.GetBlockState(headPos) is { } headState)
            PerformHeadBonemeal(level, random, headPos, headState);
    }

    //FindHeadPos walks forward through body segments until the first non-body cell and returns it when it is the head
    //maps to vanilla BlockUtil.getTopConnectedBlock
    protected BlockPos? FindHeadPos(ServerLevel level, BlockPos pos)
    {
        var forwardPos = pos.Offset(GrowthDirection);
        while (level.GetBlockState(forwardPos) is { } forwardState && IsBodyState(forwardState))
            forwardPos = forwardPos.Offset(GrowthDirection);
        return level.GetBlockState(forwardPos) is { } headState && IsHeadState(headState) ? forwardPos : null;
    }

    //CanGrowIntoHead whether the state at the growth cell accepts a new head segment
    protected virtual bool CanGrowIntoHead(BlockState state)
        => GetHeadBlock() is GrowingPlantHeadBlock headBlock && headBlock.CanGrowIntoInternal(state);

    //GetHeadBlocksToGrowWhenBonemealed how many segments the head grows per bone meal
    protected virtual int GetHeadBlocksToGrowWhenBonemealed(RandomSource random)
        => GetHeadBlock() is GrowingPlantHeadBlock headBlock
            ? headBlock.GetBlocksToGrowWhenBonemealedInternal(random)
            : 1;

    //PerformHeadBonemeal grows the tip forward; normal heads handle it themselves, while a structurally compatible
    //head falls back to the same age-advancing loop using the shared age property
    protected virtual void PerformHeadBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        if (state.Owner is GrowingPlantHeadBlock headBlock)
        {
            headBlock.PerformBonemeal(level, random, pos, state);
            return;
        }
        if (!IsHeadState(state)) return;
        var forwardPos = pos.Offset(GrowthDirection);
        var nextAge = Math.Min(state.GetValueOrElse(GrowingPlantHeadBlock.Age25, 0) + 1, GrowingPlantHeadBlock.MaxAge);
        var blocksToGrow = GetHeadBlocksToGrowWhenBonemealed(random);
        for (var i = 0; i < blocksToGrow; i++)
        {
            if (!GrowingPlantHeadBlock.IsInsideBuildHeight(level, forwardPos)) break;
            if (level.GetBlockState(forwardPos) is not { } forwardState || !CanGrowIntoHead(forwardState)) break;
            level.SetBlock(forwardPos,
                state.TrySetValue(GrowingPlantHeadBlock.Age25, nextAge), BlockUpdateFlags.All);
            forwardPos = forwardPos.Offset(GrowthDirection);
            nextAge = Math.Min(nextAge + 1, GrowingPlantHeadBlock.MaxAge);
        }
    }

    //GetBodyBlock a body is its own body block, maps to vanilla getBodyBlock
    protected override BlockBehaviour GetBodyBlock() => this;
}
