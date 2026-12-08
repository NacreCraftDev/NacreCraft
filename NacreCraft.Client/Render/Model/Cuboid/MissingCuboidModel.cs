using System.Numerics;
using NacreCraft.Client.Render.Model.Geometry;
using NacreCraft.Client.Render.Model.Sprite;
using NacreCraft.Client.Render.Texture;
using NacreCraft.Registry;

namespace NacreCraft.Client.Render.Model.Cuboid;

//MissingCuboidModel the builtin magenta/black cube used whenever a model cannot be resolved, maps to
//net.minecraft.client.resources.model.cuboid.MissingCuboidModel
public static class MissingCuboidModel
{
    public const string TextureSlot = "missingno";

    public static readonly Identifier Location = Identifier.WithDefaultNamespace("builtin/missing");

    public static UnbakedModel MissingModel()
    {
        var fullFaceUv = new CuboidFace.UvRect(0f, 0f, 16f, 16f);
        var faces = new Dictionary<Direction, CuboidFace>();
        foreach (var direction in Enum.GetValues<Direction>())
            faces[direction] = new CuboidFace(direction, -1, TextureSlot, fullFaceUv, Quadrant.R0);
        var cube = new CuboidModelElement(Vector3.Zero, new Vector3(16f), faces);
        var textureData = new TextureSlots.Data.Builder()
            .AddReference("particle", TextureSlot)
            .AddTexture(TextureSlot, new Material(MissingTextureAtlasSprite.GetLocation()))
            .Build();
        return new CuboidModel(new UnbakedCuboidGeometry(new[] { cube }), null, null,
            ItemTransforms.NoTransforms, textureData, null);
    }
}
