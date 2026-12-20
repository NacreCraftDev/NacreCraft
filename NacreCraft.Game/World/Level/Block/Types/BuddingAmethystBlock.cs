using NacreCraft.Game.World.Level.Material;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//BuddingAmethystBlock budding amethyst, maps to vanilla net.minecraft.world.level.block.BuddingAmethystBlock
//On random ticks it grows a bud stage into an adjacent direction, advancing small -> medium -> large -> cluster
public class BuddingAmethystBlock : AmethystBlock
{
    public const int GrowthChance = 5;

    private static readonly Direction[] Directions = Direction.Values;

    public BuddingAmethystBlock(string name) : base(name) { }

    //RandomTicks budding amethyst grows buds on random ticks, maps to vanilla randomTicks()
    public override bool RandomTicks => true;

    //RandomTick picks a random direction and advances the bud there to the next growth stage, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (random.NextInt(GrowthChance) != 0) return;
        var growDirection = Directions[random.NextInt(Directions.Length)];
        var growPos = pos.Offset(growDirection);
        var relativeState = level.GetBlockState(growPos) ?? Blocks.AIR.DefaultBlockState;
        BlockBehaviour? nextStage = null;
        if (CanClusterGrowAtState(relativeState))
            nextStage = Blocks.GetBlock("small_amethyst_bud");
        else if (IsBud(relativeState, "small_amethyst_bud", growDirection))
            nextStage = Blocks.GetBlock("medium_amethyst_bud");
        else if (IsBud(relativeState, "medium_amethyst_bud", growDirection))
            nextStage = Blocks.GetBlock("large_amethyst_bud");
        else if (IsBud(relativeState, "large_amethyst_bud", growDirection))
            nextStage = Blocks.GetBlock("amethyst_cluster");
        if (nextStage is null) return;
        var targetState = nextStage.DefaultBlockState
            .SetValue(BlockStateProperties.FacingProperty, growDirection.ToState())
            .SetValue(BlockStateProperties.Waterlogged, relativeState.FluidState.Is(Fluids.Water));
        level.SetBlock(growPos, targetState, BlockUpdateFlags.Neighbours | BlockUpdateFlags.Clients);
    }

    //CanClusterGrowAtState air or a full water cell can accept a new bud, maps to vanilla canClusterGrowAtState
    public static bool CanClusterGrowAtState(BlockState state)
        => state.IsAir
            || ReferenceEquals(state.Owner, Blocks.GetBlock("water")) && state.FluidState.IsFull;

    private static bool IsBud(BlockState state, string blockPath, Direction growDirection)
        => ReferenceEquals(state.Owner, Blocks.GetBlock(blockPath))
            && state.HasProperty(BlockStateProperties.FacingProperty)
            && state.GetValue(BlockStateProperties.FacingProperty).ToPrimitive() == growDirection;
}
