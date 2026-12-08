using NacreCraft.Client.Render.Model;
using NacreCraft.Registry;

namespace NacreCraft.Client.Render.Block;

//Variant one blockstate variant: a model id plus x/y/z rotation and uv lock, maps to
//net.minecraft.client.renderer.block.dispatch.Variant
public sealed record Variant(Identifier ModelLocation, Variant.SimpleModelState State) : BlockStateModelPart.Unbaked
{
    public Variant(Identifier modelLocation) : this(modelLocation, Variant.SimpleModelState.Default)
    {
    }

    public Variant WithXRot(Quadrant x) => this with { State = State.WithX(x) };
    public Variant WithYRot(Quadrant y) => this with { State = State.WithY(y) };
    public Variant WithZRot(Quadrant z) => this with { State = State.WithZ(z) };
    public Variant WithUvLock(bool uvLock) => this with { State = State.WithUvLock(uvLock) };
    public Variant WithModel(Identifier modelLocation) => this with { ModelLocation = modelLocation };

    public BlockStateModelPart Bake(ModelBaker baker)
        => SimpleModelWrapper.Bake(baker, ModelLocation, State.AsModelState());

    public void ResolveDependencies(ResolvableModel.Resolver resolver) => resolver.MarkDependency(ModelLocation);

    //SimpleModelState the x/y/z quadrant rotation of a variant, maps to Variant.SimpleModelState
    public sealed record SimpleModelState(Quadrant X, Quadrant Y, Quadrant Z, bool UvLock)
    {
        public static readonly SimpleModelState Default = new(Quadrant.R0, Quadrant.R0, Quadrant.R0, false);

        public ModelState AsModelState() => BlockModelRotation.FromQuadrants(X, Y, Z);

        public SimpleModelState WithX(Quadrant x) => this with { X = x };
        public SimpleModelState WithY(Quadrant y) => this with { Y = y };
        public SimpleModelState WithZ(Quadrant z) => this with { Z = z };
        public SimpleModelState WithUvLock(bool uvLock) => this with { UvLock = uvLock };
    }
}
