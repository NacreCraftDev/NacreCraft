using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//DrownedModel drowned humanoid model, maps to vanilla net.minecraft.client.model.monster.zombie.DrownedModel
//Modern 64x64 humanoid layout with a separate left arm/leg region; grow=0.25 produces the outer layer mesh
public sealed class DrownedModel : HumanoidModel
{
    public DrownedModel(float grow = 0f) : base(CreateRoot(grow)) { }

    public static ModelPart CreateRoot(float grow)
    {
        var hat = new ModelPartBuilder().TexOffs(32, 0).Grow(0.5f + grow)
            .AddBox(-4f, -8f, -4f, 8f, 8f, 8f)
            .Build(PartPose.Zero, 64f, 64f);
        var head = new ModelPartBuilder().TexOffs(0, 0).Grow(grow)
            .AddBox(-4f, -8f, -4f, 8f, 8f, 8f)
            .Build(PartPose.Zero, 64f, 64f)
            .AddChild("hat", hat);
        var body = new ModelPartBuilder().TexOffs(16, 16).Grow(grow)
            .AddBox(-4f, 0f, -2f, 8f, 12f, 4f)
            .Build(PartPose.Zero, 64f, 64f);
        var rightArm = new ModelPartBuilder().TexOffs(40, 16).Grow(grow)
            .AddBox(-3f, -2f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(-5f, 2f, 0f), 64f, 64f);
        var leftArm = new ModelPartBuilder().TexOffs(32, 48).Grow(grow)
            .AddBox(-1f, -2f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(5f, 2f, 0f), 64f, 64f);
        var rightLeg = new ModelPartBuilder().TexOffs(0, 16).Grow(grow)
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(-1.9f, 12f, 0f), 64f, 64f);
        var leftLeg = new ModelPartBuilder().TexOffs(16, 48).Grow(grow)
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(1.9f, 12f, 0f), 64f, 64f);
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("head", head)
            .AddChild("body", body)
            .AddChild("right_arm", rightArm)
            .AddChild("left_arm", leftArm)
            .AddChild("right_leg", rightLeg)
            .AddChild("left_leg", leftLeg);
        return root;
    }
}
