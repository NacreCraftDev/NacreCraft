using System.Numerics;
using NacreCraft.Client.Render.Model.Geometry;
using NacreCraft.Client.Render.Model.Sprite;

namespace NacreCraft.Client.Render.Model.Cuboid;

//UnbakedCuboidGeometry the standard box-element geometry of a block/item model, maps to
//net.minecraft.client.resources.model.cuboid.UnbakedCuboidGeometry
public sealed record UnbakedCuboidGeometry(IReadOnlyList<CuboidModelElement> Elements) : UnbakedGeometry
{
    public QuadCollection Bake(TextureSlots textureSlots, ModelBaker modelBaker, ModelState modelState, ModelDebugName debugName)
        => Bake(Elements, textureSlots, modelBaker, modelState, debugName);

    public static QuadCollection Bake(IReadOnlyList<CuboidModelElement> elements, TextureSlots textures,
        ModelBaker modelBaker, ModelState modelState, ModelDebugName name)
    {
        var builder = new QuadCollection.Builder();
        foreach (var element in elements)
        {
            var from = element.From;
            var to = element.To;
            var drawXFaces = true;
            var drawYFaces = true;
            var drawZFaces = true;
            if (from.X == to.X)
            {
                drawYFaces = false;
                drawZFaces = false;
            }
            if (from.Y == to.Y)
            {
                drawXFaces = false;
                drawZFaces = false;
            }
            if (from.Z == to.Z)
            {
                drawXFaces = false;
                drawYFaces = false;
            }
            if (!drawXFaces && !drawYFaces && !drawZFaces) continue;

            foreach (var (facing, face) in element.Faces)
            {
                var shouldDraw = facing.Axis() switch
                {
                    DirectionAxis.X => drawXFaces,
                    DirectionAxis.Y => drawYFaces,
                    _ => drawZFaces
                };
                if (!shouldDraw) continue;

                var material = modelBaker.Materials().ResolveSlot(textures, face.Texture, name);
                var quad = FaceBakery.BakeQuad(modelBaker, from, to, face, material, facing,
                    modelState, element.Rotation, element.Shade, element.LightEmission);
                if (face.CullForDirection is { } cull)
                    builder.AddCulledFace(cull, quad);
                else
                    builder.AddUnculledFace(quad);
            }
        }

        return builder.Build();
    }
}
