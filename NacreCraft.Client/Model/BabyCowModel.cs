using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//BabyCowModel baby cow/mooshroom model, maps to vanilla net.minecraft.client.model.animal.cow.BabyCowModel
//Large head with horns/snout, compact horizontal body and short legs on a 64x64 skin
public sealed class BabyCowModel : QuadrupedModel
{
    public BabyCowModel() : base(CreateRoot()) { }

    public static ModelPart CreateRoot()
    {
        var head = new ModelPartBuilder().TexOffs(0, 18)
            .AddBox(-3f, -4.569f, -4.8333f, 6f, 6f, 5f)
            .TexOffs(8, 29).AddBox(3f, -5.569f, -3.8333f, 1f, 2f, 1f)
            .TexOffs(4, 29).Mirror().AddBox(-4f, -5.569f, -3.8333f, 1f, 2f, 1f).Mirror(false)
            .TexOffs(12, 29).AddBox(-2f, -1.569f, -5.8333f, 4f, 3f, 1f)
            .Build(PartPose.Offset(0f, 13.569f, -5.1667f));
        var body = new ModelPartBuilder().TexOffs(0, 0)
            .AddBox(-7f, -7f, -1f, 8f, 6f, 12f)
            .Build(PartPose.Offset(3f, 19f, -5f));
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>())
            .AddChild("head", head)
            .AddChild("body", body)
            .AddChild("right_front_leg", new ModelPartBuilder().TexOffs(22, 18)
                .AddBox(-1.5f, 0f, -1.5f, 3f, 6f, 3f).Build(PartPose.Offset(-2.5f, 18f, -3.5f)))
            .AddChild("left_front_leg", new ModelPartBuilder().TexOffs(34, 18)
                .AddBox(-1.5f, 0f, -1.5f, 3f, 6f, 3f).Build(PartPose.Offset(2.5f, 18f, -3.5f)))
            .AddChild("right_hind_leg", new ModelPartBuilder().TexOffs(22, 27)
                .AddBox(-1.5f, 0f, -1.5f, 3f, 6f, 3f).Build(PartPose.Offset(-2.5f, 18f, 3.5f)))
            .AddChild("left_hind_leg", new ModelPartBuilder().TexOffs(34, 27)
                .AddBox(-1.5f, 0f, -1.5f, 3f, 6f, 3f).Build(PartPose.Offset(2.5f, 18f, 3.5f)));
        return root;
    }
}
