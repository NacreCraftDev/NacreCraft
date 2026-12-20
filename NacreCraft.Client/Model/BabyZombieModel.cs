using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//BabyZombieModel baby zombie-family model, maps to vanilla net.minecraft.client.model.monster.zombie.BabyZombieModel
//Big head/hat and short 2x5 limbs on a 64x64 skin; same part names as HumanoidModel
public sealed class BabyZombieModel : HumanoidModel
{
    public BabyZombieModel(float grow = 0f) : base(CreateBabyRoot(grow)) { }

    public static ModelPart CreateBabyRoot(float grow = 0f)
    {
        var hat = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        var head = new ModelPartBuilder().TexOffs(3, 3)
            .AddBox(-3f, -6.25f, -3f, 6f, 6f, 6f)
            .TexOffs(35, 3).Grow(0.25f)
            .AddBox(-3f, -6.15f, -3f, 6f, 6f, 6f)
            .Build(PartPose.Offset(0f, 15.25f, 0f))
            .AddChild("hat", hat);
        var body = new ModelPartBuilder().TexOffs(16, 16).Grow(grow)
            .AddBox(-2f, -2.5f, -1f, 4f, 5f, 2f)
            .Build(PartPose.Offset(0f, 17.5f, 0f));
        var rightArm = new ModelPartBuilder().TexOffs(36, 16).Grow(grow)
            .AddBox(-1f, -0.5f, -1f, 2f, 5f, 2f)
            .Build(PartPose.Offset(-3f, 15.5f, 0f));
        var leftArm = new ModelPartBuilder().TexOffs(28, 16).Grow(grow)
            .AddBox(-1f, -0.5f, -1f, 2f, 5f, 2f)
            .Build(PartPose.Offset(3f, 15.5f, 0f));
        var rightLeg = new ModelPartBuilder().TexOffs(8, 16).Grow(grow)
            .AddBox(-1f, 0f, -1f, 2f, 4f, 2f)
            .Build(PartPose.Offset(-1f, 20f, 0f));
        var leftLeg = new ModelPartBuilder().TexOffs(0, 16).Grow(grow)
            .AddBox(-1f, 0f, -1f, 2f, 4f, 2f)
            .Build(PartPose.Offset(1f, 20f, 0f));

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
