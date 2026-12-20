using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//SkeletonModel skeleton model, maps to vanilla net.minecraft.client.model.SkeletonModel
//Thin 2x2 arms/legs on a 64x32 skeleton skin; reuses the humanoid part names and walk animation
public sealed class SkeletonModel : HumanoidModel
{
    public SkeletonModel() : base(CreateSkeletonRoot()) { }

    //SkeletonModel wraps an externally built root for sibling layers such as stray#outer clothing
    public SkeletonModel(ModelPart root) : base(root) { }

    //CreateSkeletonRoot builds the vanilla skeleton part tree
    public static ModelPart CreateSkeletonRoot()
    {
        var hat = new ModelPartBuilder(64f, 32f).TexOffs(32, 0).Grow(0.5f)
            .AddBox(-4f, -8f, -4f, 8f, 8f, 8f)
            .Build();
        var head = new ModelPartBuilder(64f, 32f).TexOffs(0, 0)
            .AddBox(-4f, -8f, -4f, 8f, 8f, 8f)
            .Build()
            .AddChild("hat", hat);
        var body = new ModelPartBuilder(64f, 32f).TexOffs(16, 16)
            .AddBox(-4f, 0f, -2f, 8f, 12f, 4f)
            .Build();
        var rightArm = new ModelPartBuilder(64f, 32f).TexOffs(40, 16)
            .AddBox(-1f, -2f, -1f, 2f, 12f, 2f)
            .Build(PartPose.Offset(-5f, 2f, 0f));
        var leftArm = new ModelPartBuilder(64f, 32f).TexOffs(40, 16).Mirror()
            .AddBox(-1f, -2f, -1f, 2f, 12f, 2f)
            .Build(PartPose.Offset(5f, 2f, 0f));
        var rightLeg = new ModelPartBuilder(64f, 32f).TexOffs(0, 16)
            .AddBox(-1f, 0f, -1f, 2f, 12f, 2f)
            .Build(PartPose.Offset(-2f, 12f, 0f));
        var leftLeg = new ModelPartBuilder(64f, 32f).TexOffs(0, 16).Mirror()
            .AddBox(-1f, 0f, -1f, 2f, 12f, 2f)
            .Build(PartPose.Offset(2f, 12f, 0f));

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
