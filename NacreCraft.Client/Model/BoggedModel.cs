using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//BoggedModel bogged skeleton with mushrooms, maps to vanilla net.minecraft.client.model.monster.skeleton.BoggedModel
public sealed class BoggedModel : HumanoidModel
{
    public BoggedModel() : base(CreateRoot()) { }

    public static ModelPart CreateRoot()
    {
        var mushrooms = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        void AddMushroom(string name, int u, int v, float minY, float x, float y, float z, float xRot, float yRot, float zRot)
            => mushrooms.AddChild(name, new ModelPartBuilder(64f, 32f).TexOffs(u, v)
                .AddBox(-3f, minY, 0f, 6f, 4f, 0f)
                .Build(PartPose.OffsetAndRotation(x, y, z, xRot, yRot, zRot), 64f, 32f));
        AddMushroom("red_mushroom_1", 50, 16, -3, 3, -8, 3, 0, 0.7853982f, 0);
        AddMushroom("red_mushroom_2", 50, 16, -3, 3, -8, 3, 0, 2.3561945f, 0);
        AddMushroom("brown_mushroom_1", 50, 22, -3, -3, -8, -3, 0, 0.7853982f, 0);
        AddMushroom("brown_mushroom_2", 50, 22, -3, -3, -8, -3, 0, 2.3561945f, 0);
        AddMushroom("brown_mushroom_3", 50, 28, -4, -2, -1, 4, -MathF.PI / 2f, 0, 0.7853982f);
        AddMushroom("brown_mushroom_4", 50, 28, -4, -2, -1, 4, -MathF.PI / 2f, 0, 2.3561945f);

        var skeletonRoot = SkeletonModel.CreateSkeletonRoot();
        var head = skeletonRoot.GetChild("head");
        head.AddChild("mushrooms", mushrooms);
        return skeletonRoot;
    }
}

//ParchedModel parched skeleton model with combined inner/outer body, maps to vanilla SkeletonModel.createSingleModelDualBodyLayer
public sealed class ParchedModel : HumanoidModel
{
    public ParchedModel() : base(CreateRoot()) { }

    public static ModelPart CreateRoot()
    {
        var body = new ModelPartBuilder(64f, 64f).TexOffs(16, 16)
            .AddBox(-4f, 0f, -2f, 8f, 12f, 4f)
            .TexOffs(28, 0).AddBox(-4f, 10f, -2f, 8f, 1f, 4f)
            .TexOffs(16, 48).Grow(0.025f).AddBox(-4f, 0f, -2f, 8f, 12f, 4f)
            .Build(PartPose.Zero, 64f, 64f);
        var emptyHat = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        var head = new ModelPartBuilder(64f, 64f).TexOffs(0, 0)
            .AddBox(-4f, -8f, -4f, 8f, 8f, 8f)
            .TexOffs(0, 32).Grow(0.2f).AddBox(-4f, -8f, -4f, 8f, 8f, 8f)
            .Build(PartPose.Zero, 64f, 64f)
            .AddChild("hat", emptyHat);
        var rightArm = new ModelPartBuilder(64f, 64f).TexOffs(40, 16)
            .AddBox(-1f, -2f, -1f, 2f, 12f, 2f)
            .TexOffs(42, 33).AddBox(-1.55f, -2.025f, -1.5f, 3f, 12f, 3f)
            .Build(PartPose.Offset(-5.5f, 2f, 0f), 64f, 64f);
        var leftArm = new ModelPartBuilder(64f, 64f).TexOffs(56, 16)
            .AddBox(-1f, -2f, -1f, 2f, 12f, 2f)
            .TexOffs(40, 48).AddBox(-1.45f, -2.025f, -1.5f, 3f, 12f, 3f)
            .Build(PartPose.Offset(5.5f, 2f, 0f), 64f, 64f);
        var rightLeg = new ModelPartBuilder(64f, 64f).TexOffs(0, 16)
            .AddBox(-1f, 0f, -1f, 2f, 12f, 2f)
            .TexOffs(0, 49).AddBox(-1.5f, 0f, -1.5f, 3f, 12f, 3f)
            .Build(PartPose.Offset(-2f, 12f, 0f), 64f, 64f);
        var leftLeg = new ModelPartBuilder(64f, 64f).TexOffs(0, 16)
            .AddBox(-1f, 0f, -1f, 2f, 12f, 2f)
            .TexOffs(4, 49).AddBox(-1.5f, 0f, -1.5f, 3f, 12f, 3f)
            .Build(PartPose.Offset(2f, 12f, 0f), 64f, 64f);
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
