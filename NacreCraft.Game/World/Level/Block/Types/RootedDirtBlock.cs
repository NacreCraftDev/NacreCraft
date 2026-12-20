using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.Block;

//RootedDirtBlock rooted dirt, maps to vanilla net.minecraft.world.level.block.RootedDirtBlock
//Bone meal grows hanging roots into the empty cell below
public class RootedDirtBlock : BlockBehaviour, BonemealableBlock
{
    private readonly string _name;

    public RootedDirtBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
    {
        var below = pos.Offset(Direction.Down);
        return level.GetBlockState(below) is { } belowState && belowState.IsAir
               && below.Y >= level.MinBuildHeight && below.Y < level.MaxBuildHeight;
    }

    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        => true;

    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        var below = pos.Offset(Direction.Down);
        if (level.GetBlockState(below) is { } belowState && belowState.IsAir
            && below.Y >= level.MinBuildHeight && below.Y < level.MaxBuildHeight)
            level.SetBlock(below, Blocks.GetState("hanging_roots"), BlockUpdateFlags.All);
    }

    //GetParticlePos bone meal particles show below the rooted dirt where the roots appear, maps to vanilla RootedDirtBlock.getParticlePos
    public BlockPos GetParticlePos(BlockPos pos) => pos.Offset(Direction.Down);
}
