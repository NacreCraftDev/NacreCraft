using System.Numerics;
using System.Text.Json;
using NacreCraft.Client.Blaze3d.Vertex;

namespace NacreCraft.Client.Render.Model.Cuboid;

//ItemTransform one display-context transform of an item model, maps to
//net.minecraft.client.resources.model.cuboid.ItemTransform
public sealed record ItemTransform(Vector3 Rotation, Vector3 Translation, Vector3 Scale)
{
    public static readonly ItemTransform NoTransform = new(Vector3.Zero, Vector3.Zero, Vector3.One);

    public const float MaxTranslation = 5f;
    public const float MaxScale = 4f;

    //Apply writes the transform into the pose stack, including the vanilla -0.5 pivot correction
    public void Apply(bool applyLeftHandFix, PoseStack pose)
    {
        if (this == NoTransform)
        {
            pose.Translate(-0.5f, -0.5f, -0.5f);
            return;
        }

        var translation = Translation;
        var rotation = Rotation;
        if (applyLeftHandFix)
        {
            translation.X = -translation.X;
            rotation.Y = -rotation.Y;
            rotation.Z = -rotation.Z;
        }

        pose.Translate(translation.X, translation.Y, translation.Z);
        var radians = rotation * (MathF.PI / 180f);
        var matrix = Matrix4x4.CreateRotationX(radians.X)
            * Matrix4x4.CreateRotationY(radians.Y)
            * Matrix4x4.CreateRotationZ(radians.Z);
        pose.Rotate(Quaternion.CreateFromRotationMatrix(matrix));
        pose.Scale(Scale.X, Scale.Y, Scale.Z);
        pose.Translate(-0.5f, -0.5f, -0.5f);
    }

    public static ItemTransform Parse(JsonElement element)
    {
        var rotation = TryVector3(element, "rotation") ?? Vector3.Zero;
        var translation = (TryVector3(element, "translation") ?? Vector3.Zero) * 0.0625f;
        translation = Vector3.Clamp(translation, new Vector3(-MaxTranslation), new Vector3(MaxTranslation));
        var scale = TryVector3(element, "scale") ?? Vector3.One;
        scale = Vector3.Clamp(scale, new Vector3(-MaxScale), new Vector3(MaxScale));
        return new ItemTransform(rotation, translation, scale);
    }

    private static Vector3? TryVector3(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var node) || node.ValueKind != JsonValueKind.Array || node.GetArrayLength() != 3)
            return null;
        return new Vector3(node[0].GetSingle(), node[1].GetSingle(), node[2].GetSingle());
    }
}
