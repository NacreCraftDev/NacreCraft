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

//BambooSaplingBlock bamboo sapling, maps to vanilla net.minecraft.world.level.block.BambooSaplingBlock
//Planted on bamboo-supporting soil; random ticks and bone meal grow a bamboo stalk above it when the cell is air
public class BambooSaplingBlock : BlockBehaviour, BonemealableBlock
{
    //Shape thin column eight pixels wide reaching twelve pixels high
    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(8.0, 0.0, 12.0);

    private readonly string _name;

    public BambooSaplingBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Bamboo saplings have no collision, take part in random ticks and are destroyed by pistons, maps to vanilla Properties
    public override bool HasCollision => false;

    public override bool RandomTicks => true;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => Shape;

    //CanSurvive the block below must be in supports_bamboo, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
        => level.GetBlockState(pos.Offset(Direction.Down)) is { } below && below.Is(BlockTags.SupportsBamboo);

    //UpdateShape removes itself without support and turns into bamboo when a bamboo stalk appears above, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (!CanSurvive(level, pos, state)) return Blocks.AIR.DefaultBlockState;
        if (directionToNeighbour == Direction.Up && IsBamboo(neighbourState))
            return Blocks.GetState("bamboo");
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //IsBamboo whether the state is the bamboo stalk block, maps to neighbourState.is(Blocks.BAMBOO)
    private static bool IsBamboo(BlockState state)
        => ReferenceEquals(state.Owner, Blocks.GetBlock("bamboo"));

    //RandomTick grows bamboo above on a third of random ticks when the cell is air and bright enough, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        var above = pos.Offset(Direction.Up);
        if (random.NextInt(3) != 0) return;
        if (level.GetBlockState(above) is not { IsAir: true }) return;
        if (level.GetMaxLocalRawBrightness(above) < 9) return;
        GrowBamboo(level, pos);
    }

    //IsValidBonemealTarget bone meal works when the cell above is air and inside build height, maps to vanilla override
    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
    {
        var above = pos.Offset(Direction.Up);
        return level.GetBlockState(above) is { IsAir: true }
               && above.Y >= level.MinBuildHeight && above.Y < level.MaxBuildHeight;
    }

    //IsBonemealSuccess bone meal always succeeds when the target is valid, maps to vanilla override
    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

    //PerformBonemeal grows the bamboo stalk above, maps to vanilla override
    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        => GrowBamboo(level, pos);

    //GrowBamboo places a small-leaved bamboo stalk above, maps to vanilla growBamboo
    protected void GrowBamboo(ServerLevel level, BlockPos pos)
    {
        var bamboo = Blocks.GetState("bamboo")
            .TrySetValue(BlockStateProperties.BambooLeavesProperty, NacreCraft.Registry.Enums.BambooLeaves.small);
        level.SetBlock(pos.Offset(Direction.Up), bamboo, BlockUpdateFlags.All);
    }
}
