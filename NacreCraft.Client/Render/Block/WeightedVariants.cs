using NacreCraft.Client.Render.Model;
using NacreCraft.Client.Render.Model.Sprite;
using NacreCraft.Util.Random;

namespace NacreCraft.Client.Render.Block;

//WeightedVariants a random weighted set of blockstate models, maps to
//net.minecraft.client.renderer.block.dispatch.WeightedVariants
public sealed class WeightedVariants : BlockStateModel
{
    private readonly WeightedList<BlockStateModel> _list;
    private readonly Material.Baked _particleMaterial;
    private readonly int _materialFlags;

    public WeightedVariants(WeightedList<BlockStateModel> list)
    {
        _list = list;
        var first = list.Unwrap()[0].Value;
        _particleMaterial = first.ParticleMaterial();
        var flags = 0;
        foreach (var entry in list.Unwrap()) flags |= entry.Value.MaterialFlags();
        _materialFlags = flags;
    }

    public void CollectParts(RandomSource random, List<BlockStateModelPart> parts)
        => _list.GetRandomOrThrow(random).CollectParts(random, parts);

    public Material.Baked ParticleMaterial() => _particleMaterial;

    public int MaterialFlags() => _materialFlags;

    public sealed record Unbaked(WeightedList<BlockStateModel.Unbaked> Entries) : BlockStateModel.Unbaked
    {
        public BlockStateModel Bake(ModelBaker baker) => new WeightedVariants(Entries.Map(model => model.Bake(baker)));

        public void ResolveDependencies(ResolvableModel.Resolver resolver)
        {
            foreach (var entry in Entries.Unwrap()) entry.Value.ResolveDependencies(resolver);
        }
    }
}
