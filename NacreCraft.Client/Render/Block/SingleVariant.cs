using NacreCraft.Client.Render.Model;
using NacreCraft.Client.Render.Model.Sprite;
using NacreCraft.Util.Random;

namespace NacreCraft.Client.Render.Block;

//SingleVariant a blockstate model with exactly one baked part, maps to
//net.minecraft.client.renderer.block.dispatch.SingleVariant
public sealed record SingleVariant(BlockStateModelPart Model) : BlockStateModel
{
    public void CollectParts(RandomSource random, List<BlockStateModelPart> parts) => parts.Add(Model);

    public Material.Baked ParticleMaterial() => Model.ParticleMaterial();

    public int MaterialFlags() => Model.MaterialFlags();

    //Unbaked a single-variant blockstate before its model is baked
    public sealed record Unbaked(Variant Variant) : BlockStateModel.Unbaked
    {
        public BlockStateModel Bake(ModelBaker baker) => new SingleVariant(Variant.Bake(baker));

        public void ResolveDependencies(ResolvableModel.Resolver resolver) => Variant.ResolveDependencies(resolver);
    }
}
