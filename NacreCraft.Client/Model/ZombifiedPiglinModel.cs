using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//ZombifiedPiglinModel adult zombified piglin model, maps to vanilla AdultZombifiedPiglinModel
//Piglin head with ears/snout/tusks plus the modern 64x64 player skin body and overlay layers
public sealed class ZombifiedPiglinModel : HumanoidModel
{
    public ZombifiedPiglinModel() : base(CreateRoot()) { }

    public static ModelPart CreateRoot()
    {
        var leftEar = new ModelPartBuilder().TexOffs(51, 6)
            .AddBox(0f, 0f, -2f, 1f, 5f, 4f)
            .Build(PartPose.OffsetAndRotation(4.5f, -6f, 0f, 0f, 0f, -0.5235988f), 64f, 64f);
        var rightEar = new ModelPartBuilder().TexOffs(39, 6)
            .AddBox(-1f, 0f, -2f, 1f, 5f, 4f)
            .Build(PartPose.OffsetAndRotation(-4.5f, -6f, 0f, 0f, 0f, 0.5235988f), 64f, 64f);
        var emptyHat = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        var head = new ModelPartBuilder().TexOffs(0, 0)
            .AddBox(-5f, -8f, -4f, 10f, 8f, 8f)
            .TexOffs(31, 1).AddBox(-2f, -4f, -5f, 4f, 4f, 1f)
            .TexOffs(2, 4).AddBox(2f, -2f, -5f, 1f, 2f, 1f)
            .TexOffs(2, 0).AddBox(-3f, -2f, -5f, 1f, 2f, 1f)
            .Build(PartPose.Zero, 64f, 64f)
            .AddChild("left_ear", leftEar)
            .AddChild("right_ear", rightEar)
            .AddChild("hat", emptyHat);

        var jacket = new ModelPartBuilder().TexOffs(16, 32).Grow(0.25f)
            .AddBox(-4f, 0f, -2f, 8f, 12f, 4f)
            .Build(PartPose.Zero, 64f, 64f);
        var body = new ModelPartBuilder().TexOffs(16, 16)
            .AddBox(-4f, 0f, -2f, 8f, 12f, 4f)
            .Build(PartPose.Zero, 64f, 64f)
            .AddChild("jacket", jacket);

        var rightSleeve = new ModelPartBuilder().TexOffs(40, 32).Grow(0.25f)
            .AddBox(-3f, -2f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Zero, 64f, 64f);
        var rightArm = new ModelPartBuilder().TexOffs(40, 16)
            .AddBox(-3f, -2f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(-5f, 2f, 0f), 64f, 64f)
            .AddChild("right_sleeve", rightSleeve);

        var leftSleeve = new ModelPartBuilder().TexOffs(48, 48).Grow(0.25f)
            .AddBox(-1f, -2f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Zero, 64f, 64f);
        var leftArm = new ModelPartBuilder().TexOffs(32, 48)
            .AddBox(-1f, -2f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(5f, 2f, 0f), 64f, 64f)
            .AddChild("left_sleeve", leftSleeve);

        var rightPants = new ModelPartBuilder().TexOffs(0, 32).Grow(0.25f)
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Zero, 64f, 64f);
        var rightLeg = new ModelPartBuilder().TexOffs(0, 16)
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(-1.9f, 12f, 0f), 64f, 64f)
            .AddChild("right_pants", rightPants);

        var leftPants = new ModelPartBuilder().TexOffs(0, 48).Grow(0.25f)
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Zero, 64f, 64f);
        var leftLeg = new ModelPartBuilder().TexOffs(16, 48)
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(1.9f, 12f, 0f), 64f, 64f)
            .AddChild("left_pants", leftPants);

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

//BabyZombifiedPiglinModel baby zombified piglin model, maps to vanilla BabyZombifiedPiglinModel
public sealed class BabyZombifiedPiglinModel : HumanoidModel
{
    public BabyZombifiedPiglinModel() : base(CreateRoot()) { }

    public static ModelPart CreateRoot()
    {
        var leftEarCube = new ModelPartBuilder().TexOffs(0, 21)
            .AddBox(-0.5f, -3f, -2f, 1f, 6f, 4f)
            .Build(PartPose.OffsetAndRotation(1f, 1.75f, 0f, 0f, 0f, -0.6109f), 64f, 64f);
        var leftEar = new ModelPart(PartPose.Offset(4.2f, -4f, 0f), new List<ModelPart.Cube>(),
            new Dictionary<string, ModelPart> { ["left_ear_r1"] = leftEarCube });
        var rightEarCube = new ModelPartBuilder().TexOffs(18, 13)
            .AddBox(-0.5f, -3f, -2f, 1f, 6f, 4f)
            .Build(PartPose.OffsetAndRotation(-1f, 1.75f, 0f, 0f, 0f, 0.6109f), 64f, 64f);
        var rightEar = new ModelPart(PartPose.Offset(-4.2f, -4f, 0f), new List<ModelPart.Cube>(),
            new Dictionary<string, ModelPart> { ["right_ear_r1"] = rightEarCube });
        var emptyHat = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        var head = new ModelPartBuilder().TexOffs(21, 30)
            .AddBox(-1.5f, -3f, -4.5f, 3f, 3f, 1f)
            .TexOffs(0, 0).AddBox(-4.5f, -6f, -3.5f, 9f, 6f, 7f)
            .Build(PartPose.Offset(0f, 15f, 0f), 64f, 64f)
            .AddChild("hat", emptyHat)
            .AddChild("left_ear", leftEar)
            .AddChild("right_ear", rightEar);
        var body = new ModelPartBuilder().TexOffs(0, 13)
            .AddBox(-3f, -3f, -1f, 6f, 5f, 3f)
            .Build(PartPose.Offset(0f, 18f, -0.5f), 64f, 64f);
        var leftArm = new ModelPartBuilder().TexOffs(28, 13)
            .AddBox(-1f, 0f, -1.5f, 2f, 5f, 3f)
            .Build(PartPose.Offset(4f, 15f, 0f), 64f, 64f);
        var rightArm = new ModelPartBuilder().TexOffs(10, 30)
            .AddBox(-1f, 0f, -1.5f, 2f, 5f, 3f)
            .Build(PartPose.Offset(-4f, 15f, 0f), 64f, 64f);
        var rightLeg = new ModelPartBuilder().TexOffs(22, 23)
            .AddBox(-1.5f, 0f, -1.5f, 3f, 4f, 3f)
            .Build(PartPose.Offset(-1.5f, 20f, 0f), 64f, 64f);
        var leftLeg = new ModelPartBuilder().TexOffs(10, 23)
            .AddBox(-1.5f, 0f, -1.5f, 3f, 4f, 3f)
            .Build(PartPose.Offset(1.5f, 20f, 0f), 64f, 64f);
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("body", body)
            .AddChild("head", head)
            .AddChild("left_arm", leftArm)
            .AddChild("right_arm", rightArm)
            .AddChild("right_leg", rightLeg)
            .AddChild("left_leg", leftLeg);
        return root;
    }
}
