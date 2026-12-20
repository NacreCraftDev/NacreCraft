using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//CowModel cow model, maps to vanilla net.minecraft.client.model.animal.cow.CowModel
//Horned head, long body and twelve-unit legs on a 64x64 cow skin
public sealed class CowModel : QuadrupedModel
{
    public CowModel() : base(CreateRoot()) { }

    private static ModelPart CreateRoot()
    {
        var head = new ModelPartBuilder().TexOffs(0, 0)
            .AddBox(-4f, -4f, -6f, 8f, 8f, 6f)
            .TexOffs(1, 33).AddBox(-3f, 1f, -7f, 6f, 3f, 1f)
            .TexOffs(22, 0).AddBox(-5f, -5f, -5f, 1f, 3f, 1f)
            .TexOffs(22, 0).AddBox(4f, -5f, -5f, 1f, 3f, 1f)
            .Build(PartPose.Offset(0f, 4f, -8f));
        var body = new ModelPartBuilder().TexOffs(18, 4)
            .AddBox(-6f, -10f, -7f, 12f, 18f, 10f)
            .TexOffs(52, 0).AddBox(-2f, 2f, -8f, 4f, 6f, 1f)
            .Build(PartPose.OffsetAndRotation(0f, 5f, 2f, MathF.PI / 2f, 0f, 0f));
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>())
            .AddChild("head", head)
            .AddChild("body", body);
        root.AddChild("right_hind_leg", BuildLeg(0, 16, 12, false, -4f, 12f, 7f));
        root.AddChild("left_hind_leg", BuildLeg(0, 16, 12, true, 4f, 12f, 7f));
        root.AddChild("right_front_leg", BuildLeg(0, 16, 12, false, -4f, 12f, -5f));
        root.AddChild("left_front_leg", BuildLeg(0, 16, 12, true, 4f, 12f, -5f));
        return root;
    }
}
