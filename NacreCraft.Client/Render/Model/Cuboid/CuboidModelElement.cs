using System.Numerics;
using System.Text.Json;

namespace NacreCraft.Client.Render.Model.Cuboid;

//CuboidModelElement one box element with its faces and optional rotation, maps to
//net.minecraft.client.resources.model.cuboid.CuboidModelElement
public sealed record CuboidModelElement(
    Vector3 From,
    Vector3 To,
    IReadOnlyDictionary<Direction, CuboidFace> Faces,
    CuboidRotation? Rotation = null,
    bool Shade = true,
    int LightEmission = 0)
{
    public const float MinExtent = -16f;
    public const float MaxExtent = 32f;

    public CuboidModelElement(Vector3 from, Vector3 to, IReadOnlyDictionary<Direction, CuboidFace> faces)
        : this(from, to, faces, null, true, 0)
    {
    }

    public static CuboidModelElement Parse(JsonElement element)
    {
        var from = ParsePosition(element, "from");
        var to = ParsePosition(element, "to");
        var faces = new Dictionary<Direction, CuboidFace>();
        if (element.TryGetProperty("faces", out var faceObject))
        foreach (var property in faceObject.EnumerateObject())
        {
            var direction = DirectionExtensions.ByName(property.Name)
                ?? throw new FormatException($"Unknown facing: {property.Name}");
            faces[direction] = CuboidFace.Parse(property.Value);
        }
        var rotation = element.TryGetProperty("rotation", out var rotationNode)
            ? CuboidRotation.Parse(rotationNode)
            : null;
        var shade = !element.TryGetProperty("shade", out var shadeNode) || shadeNode.GetBoolean();
        var lightEmission = element.TryGetProperty("light_emission", out var lightNode)
            ? Math.Clamp(lightNode.GetInt32(), 0, 15)
            : 0;
        return new CuboidModelElement(from, to, faces, rotation, shade, lightEmission);
    }

    private static Vector3 ParsePosition(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var node) || node.GetArrayLength() != 3)
            throw new FormatException($"Expected 3 {name} values");
        var value = new Vector3(node[0].GetSingle(), node[1].GetSingle(), node[2].GetSingle());
        if (value.X < MinExtent || value.Y < MinExtent || value.Z < MinExtent
            || value.X > MaxExtent || value.Y > MaxExtent || value.Z > MaxExtent)
            throw new FormatException($"'{name}' specifier exceeds the allowed boundaries: {value}");
        return value;
    }
}
