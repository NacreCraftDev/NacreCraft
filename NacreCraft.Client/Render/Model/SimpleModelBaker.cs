using System.Numerics;
using NacreCraft.Client.Render.Block;
using NacreCraft.Client.Render.Model.Geometry;
using NacreCraft.Client.Render.Model.Sprite;
using NacreCraft.Client.Render.Texture;
using NacreCraft.Client.Render.Texture.Atlas;
using NacreCraft.Registry;

namespace NacreCraft.Client.Render.Model;

//SimpleModelBaker the concrete ModelBaker used by the live block path, maps to the vanilla ModelBakery
//model/material context but keeps NC's atlas lookup instead of the full AtlasManager
public sealed class SimpleModelBaker : ModelBaker
{
    private readonly Func<Identifier, ResolvedModel?>? _modelLookup;
    private readonly Material.Baked _missingMaterial;
    private readonly ModelBaker.Interner _interner = new IdentityInterner();

    public SimpleModelBaker(ITextureAtlas atlas, TextureAtlasSprite missingSprite,
        Func<Identifier, ResolvedModel?>? modelLookup = null)
    {
        _modelLookup = modelLookup;
        Materials = new AtlasMaterialBaker(atlas, missingSprite);
        _missingMaterial = new Material.Baked(missingSprite, false);
    }

    public MaterialBaker Materials { get; }

    public ResolvedModel GetModel(Identifier location)
        => _modelLookup?.Invoke(location)
            ?? throw new InvalidOperationException($"Model {location} is not available through this baker");

    public BlockStateModelPart MissingBlockModelPart()
        => new SimpleModelWrapper(QuadCollection.Empty, true, _missingMaterial);

    MaterialBaker ModelBaker.Materials() => Materials;

    public ModelBaker.Interner GetInterner() => _interner;

    public T Compute<T>(ModelBaker.SharedOperationKey<T> key) => key.Compute(this);

    //AtlasMaterialBaker resolves Material sprite ids through ITextureAtlas
    private sealed class AtlasMaterialBaker : MaterialBaker
    {
        private readonly ITextureAtlas _atlas;

        public AtlasMaterialBaker(ITextureAtlas atlas, TextureAtlasSprite missingSprite) : base(missingSprite)
            => _atlas = atlas;

        protected override Material.Baked? Bake(Material material)
            => BakeForSprite(material, _atlas.GetSprite(material.Sprite.ToString()));
    }

    private sealed class IdentityInterner : ModelBaker.Interner
    {
        public Vector3 Vector(Vector3 vector) => vector;
        public BakedQuad.MaterialInfo MaterialInfo(BakedQuad.MaterialInfo materialInfo) => materialInfo;
    }
}
