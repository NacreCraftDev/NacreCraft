using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//SheepModel sheep model, maps to vanilla net.minecraft.client.model.animal.sheep.SheepModel
//Narrow head and long body on a 64x32 sheep skin; the wool layer can reuse the same boxes with the wool texture
public sealed class SheepModel : QuadrupedModel
{
    public SheepModel() : base(CreateRoot()) { }

    private static ModelPart CreateRoot()
    {
        var root = CreateBodyMesh(12, mirrorLeft: false, mirrorRight: true, 64f, 32f);
        var head = new ModelPartBuilder().TexOffs(0, 0)
            .AddBox(-3f, -4f, -6f, 6f, 6f, 8f)
            .Build(PartPose.Offset(0f, 6f, -8f), 64f, 32f);
        var body = new ModelPartBuilder().TexOffs(28, 8)
            .AddBox(-4f, -10f, -7f, 8f, 16f, 6f)
            .Build(PartPose.OffsetAndRotation(0f, 5f, 2f, MathF.PI / 2f, 0f, 0f), 64f, 32f);
        root.AddChild("head", head);
        root.AddChild("body", body);
        return root;
    }
}
