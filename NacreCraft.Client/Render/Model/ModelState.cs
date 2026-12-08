using System.Numerics;

namespace NacreCraft.Client.Render.Model;

//ModelState the per-bake rotation state of a model part, maps to vanilla
//net.minecraft.client.renderer.block.dispatch.ModelState
//NC cubes are baked without blockstate rotation so the defaults are identity; blockstate variant
//rotation can override these once the dispatch layer lands
public interface ModelState
{
    static readonly Matrix4x4 NoTransform = Matrix4x4.Identity;

    Matrix4x4 Transformation() => Matrix4x4.Identity;

    Matrix4x4 FaceTransformation(Direction face) => NoTransform;

    Matrix4x4 InverseFaceTransformation(Direction face) => NoTransform;
}
