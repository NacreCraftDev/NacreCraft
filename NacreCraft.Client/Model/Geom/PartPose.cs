using System.Numerics;

namespace NacreCraft.Client.Model.Geom;

//PartPose a model part's rest transform, maps to vanilla net.minecraft.client.model.geom.PartPose
//Offset and rotation are in model space (1/16 block units for offset, radians for rotation); scale defaults to 1
public sealed record PartPose(Vector3 Translation, Vector3 Rotation, Vector3 Scale)
{
    public static readonly PartPose Zero = new(Vector3.Zero, Vector3.Zero, Vector3.One);

    public static PartPose Offset(float x, float y, float z)
        => new(new Vector3(x, y, z), Vector3.Zero, Vector3.One);

    public static PartPose OffsetAndRotation(float x, float y, float z, float xRot, float yRot, float zRot)
        => new(new Vector3(x, y, z), new Vector3(xRot, yRot, zRot), Vector3.One);

    //WithScale returns a copy carrying a non-uniform scale
    public PartPose WithScale(float x, float y, float z) => this with { Scale = new Vector3(x, y, z) };
}
