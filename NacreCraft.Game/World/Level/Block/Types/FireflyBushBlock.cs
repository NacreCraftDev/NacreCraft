using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.Block;

//FireflyBushBlock firefly bush, maps to vanilla net.minecraft.world.level.block.FireflyBushBlock
//A vegetation plant that can be spread to a neighbouring air cell with bone meal; the client ambient particles and sounds have no server hook
public class FireflyBushBlock : Blocks.VegetationBlock, BonemealableBlock
{
    private readonly string _name;

    public FireflyBushBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
        => BonemealableBlock.HasSpreadableNeighbourPos(level, pos, state);

    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        => true;

    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        var target = BonemealableBlock.FindSpreadableNeighbourPos(level, pos, state);
        if (target.IsPresent) level.SetBlock(target.Get(), DefaultBlockState, BlockUpdateFlags.All);
    }
}
