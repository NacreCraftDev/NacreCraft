using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//ZombieVillagerModel zombie villager model, maps to vanilla net.minecraft.client.model.monster.zombie.ZombieVillagerModel
//Tall villager head, nose, hat/hat_rim and robe-style body on a 64x64 skin
public class ZombieVillagerModel : HumanoidModel
{
    public ZombieVillagerModel() : base(CreateRoot()) { }

    public static ModelPart CreateRoot()
    {
        var hatRim = new ModelPartBuilder().TexOffs(30, 47)
            .AddBox(-8f, -8f, -6f, 16f, 16f, 1f)
            .Build(PartPose.OffsetAndRotation(0f, 0f, 0f, -MathF.PI / 2f, 0f, 0f), 64f, 64f);
        var hat = new ModelPartBuilder().TexOffs(32, 0).Grow(0.5f)
            .AddBox(-4f, -10f, -4f, 8f, 10f, 8f)
            .Build(PartPose.Zero, 64f, 64f)
            .AddChild("hat_rim", hatRim);
        var head = new ModelPartBuilder().TexOffs(0, 0)
            .AddBox(-4f, -10f, -4f, 8f, 10f, 8f)
            .TexOffs(24, 0).AddBox(-1f, -3f, -6f, 2f, 4f, 2f)
            .Build(PartPose.Zero, 64f, 64f)
            .AddChild("hat", hat);
        var body = new ModelPartBuilder().TexOffs(16, 20)
            .AddBox(-4f, 0f, -3f, 8f, 12f, 6f)
            .TexOffs(0, 38).Grow(0.05f)
            .AddBox(-4f, 0f, -3f, 8f, 20f, 6f)
            .Build(PartPose.Zero, 64f, 64f);
        var rightArm = new ModelPartBuilder().TexOffs(44, 22)
            .AddBox(-3f, -2f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(-5f, 2f, 0f), 64f, 64f);
        var leftArm = new ModelPartBuilder().TexOffs(44, 22).Mirror()
            .AddBox(-1f, -2f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(5f, 2f, 0f), 64f, 64f);
        var rightLeg = new ModelPartBuilder().TexOffs(0, 22)
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(-2f, 12f, 0f), 64f, 64f);
        var leftLeg = new ModelPartBuilder().TexOffs(0, 22).Mirror()
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(2f, 12f, 0f), 64f, 64f);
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

//BabyZombieVillagerModel baby zombie villager model, maps to vanilla BabyZombieVillagerModel
public sealed class BabyZombieVillagerModel : HumanoidModel
{
    public BabyZombieVillagerModel() : base(CreateRoot()) { }

    public static ModelPart CreateRoot()
    {
        var body = new ModelPartBuilder().TexOffs(0, 15)
            .AddBox(-2f, -2.75f, -1.5f, 4f, 5f, 3f)
            .TexOffs(16, 22).Grow(0.1f)
            .AddBox(-2f, -2.75f, -1.5f, 4f, 6f, 3f)
            .Build(PartPose.Offset(0f, 18.75f, 0f), 64f, 64f);
        var hat = new ModelPartBuilder().TexOffs(0, 31).Grow(0.3f)
            .AddBox(-4f, -4f, -3.5f, 8f, 8f, 7f)
            .Build(PartPose.Offset(0f, -4f, 0f), 64f, 64f);
        var hatRim = new ModelPartBuilder().TexOffs(0, 46)
            .AddBox(-7f, -0.5f, -6f, 14f, 1f, 12f)
            .Build(PartPose.Offset(0f, -4.5f, 0f), 64f, 64f);
        var nose = new ModelPartBuilder().TexOffs(23, 0)
            .AddBox(-1f, -1f, -0.5f, 2f, 2f, 1f)
            .Build(PartPose.Offset(0f, -1f, -4f), 64f, 64f);
        var head = new ModelPartBuilder().TexOffs(0, 0)
            .AddBox(-4f, -8f, -3.5f, 8f, 8f, 7f)
            .Build(PartPose.Offset(0f, 16f, 0f), 64f, 64f)
            .AddChild("hat", hat)
            .AddChild("hat_rim", hatRim)
            .AddChild("nose", nose);
        var rightArm = new ModelPartBuilder().TexOffs(24, 15)
            .AddBox(-1f, -0.5f, -1f, 2f, 5f, 2f)
            .Build(PartPose.Offset(-3f, 15.5f, 0f), 64f, 64f);
        var leftArm = new ModelPartBuilder().TexOffs(16, 15)
            .AddBox(-1f, -0.5f, -1f, 2f, 5f, 2f)
            .Build(PartPose.Offset(3f, 15.5f, 0f), 64f, 64f);
        var rightLeg = new ModelPartBuilder().TexOffs(8, 23)
            .AddBox(-1f, -0.5f, -1f, 2f, 3f, 2f)
            .Build(PartPose.Offset(-1f, 21.5f, 0f), 64f, 64f);
        var leftLeg = new ModelPartBuilder().TexOffs(0, 23)
            .AddBox(-1f, -0.5f, -1f, 2f, 3f, 2f)
            .Build(PartPose.Offset(1f, 21.5f, 0f), 64f, 64f);
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("body", body)
            .AddChild("head", head)
            .AddChild("right_arm", rightArm)
            .AddChild("left_arm", leftArm)
            .AddChild("right_leg", rightLeg)
            .AddChild("left_leg", leftLeg);
        return root;
    }
}
