using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.Block;

//TallFlowerBlock tall flower, maps to vanilla net.minecraft.world.level.block.TallFlowerBlock
//A double-height flower that drops itself when bone mealed
public class TallFlowerBlock : DoublePlantBlock, BonemealableBlock
{
    private readonly string _name;

    public TallFlowerBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state) => true;

    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        => true;

    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        var item = NacreCraft.Game.World.Items.Items.ItemForBlock(this);
        if (item is null || ReferenceEquals(item, NacreCraft.Game.World.Items.Items.AIR)) return;
        var stack = new NacreCraft.Game.World.Items.ItemStack(item.BuiltInRegistryHolder, 1,
            DataComponentPatch.Empty);
        BlockBehaviour.PopResource(level, pos, stack);
    }
}
