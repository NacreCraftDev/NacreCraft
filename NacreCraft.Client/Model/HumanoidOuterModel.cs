using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//HumanoidOuterModel inflated humanoid clothing mesh, maps to HumanoidModel.createMesh(new CubeDeformation(0.25f), 0)
//modernLayout selects the player skin left arm/leg regions; the old layout mirrors the shared limbs (stray clothing)
public sealed class HumanoidOuterModel : HumanoidModel
{
    public HumanoidOuterModel(bool modernLayout, float textureWidth = 64f, float textureHeight = 64f,
        float grow = 0.25f)
        : base(CreateRoot(modernLayout, textureWidth, textureHeight, grow)) { }

    public static ModelPart CreateRoot(bool modernLayout, float textureWidth = 64f, float textureHeight = 64f,
        float grow = 0.25f)
    {
        var hat = new ModelPartBuilder(textureWidth, textureHeight).TexOffs(32, 0).Grow(grow + 0.5f)
            .AddBox(-4f, -8f, -4f, 8f, 8f, 8f)
            .Build(PartPose.Zero, textureWidth, textureHeight);
        var head = new ModelPartBuilder(textureWidth, textureHeight).TexOffs(0, 0).Grow(grow)
            .AddBox(-4f, -8f, -4f, 8f, 8f, 8f)
            .Build(PartPose.Zero, textureWidth, textureHeight)
            .AddChild("hat", hat);
        var body = new ModelPartBuilder(textureWidth, textureHeight).TexOffs(16, 16).Grow(grow)
            .AddBox(-4f, 0f, -2f, 8f, 12f, 4f)
            .Build(PartPose.Zero, textureWidth, textureHeight);
        var rightArm = new ModelPartBuilder(textureWidth, textureHeight).TexOffs(40, 16).Grow(grow)
            .AddBox(-3f, -2f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(-5f, 2f, 0f), textureWidth, textureHeight);
        ModelPart leftArm = modernLayout
            ? new ModelPartBuilder(textureWidth, textureHeight).TexOffs(32, 48).Grow(grow)
                .AddBox(-1f, -2f, -2f, 4f, 12f, 4f)
                .Build(PartPose.Offset(5f, 2f, 0f), textureWidth, textureHeight)
            : new ModelPartBuilder(textureWidth, textureHeight).TexOffs(40, 16).Grow(grow).Mirror()
                .AddBox(-1f, -2f, -2f, 4f, 12f, 4f)
                .Build(PartPose.Offset(5f, 2f, 0f), textureWidth, textureHeight);
        var rightLeg = new ModelPartBuilder(textureWidth, textureHeight).TexOffs(0, 16).Grow(grow)
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(-1.9f, 12f, 0f), textureWidth, textureHeight);
        ModelPart leftLeg = modernLayout
            ? new ModelPartBuilder(textureWidth, textureHeight).TexOffs(16, 48).Grow(grow)
                .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
                .Build(PartPose.Offset(1.9f, 12f, 0f), textureWidth, textureHeight)
            : new ModelPartBuilder(textureWidth, textureHeight).TexOffs(0, 16).Grow(grow).Mirror()
                .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
                .Build(PartPose.Offset(1.9f, 12f, 0f), textureWidth, textureHeight);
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
