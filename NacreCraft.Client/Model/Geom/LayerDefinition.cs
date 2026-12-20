using NacreCraft.Registry;

namespace NacreCraft.Client.Model.Geom;

//ModelLayerLocation identifies one baked model layer inside the entity model set, maps to vanilla ModelLayerLocation
public readonly record struct ModelLayerLocation(Identifier Model, string Layer)
{
    public override string ToString() => Model + "#" + Layer;
}

//LayerDefinition a model root factory plus its texture size, maps to vanilla geom.builders.LayerDefinition
public sealed record LayerDefinition(ModelPart Root, float TextureWidth = 64f, float TextureHeight = 64f)
{
    public static LayerDefinition Create(ModelPart root, float textureWidth, float textureHeight)
        => new(root, textureWidth, textureHeight);
}
