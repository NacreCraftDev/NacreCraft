using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Render.Entity.State;

namespace NacreCraft.Client.Model;

//QuadrupedModel four-legged animal model, maps to vanilla net.minecraft.client.model.QuadrupedModel
//Head, body and four legs driven by the shared walk cycle; concrete animals replace boxes/pose through CreateRoot
public class QuadrupedModel : EntityModel
{
    public ModelPart Head { get; }
    public ModelPart Body { get; }
    public ModelPart RightHindLeg { get; }
    public ModelPart LeftHindLeg { get; }
    public ModelPart RightFrontLeg { get; }
    public ModelPart LeftFrontLeg { get; }

    protected QuadrupedModel(ModelPart root) : base(root)
    {
        Head = root.GetChild("head");
        Body = root.GetChild("body");
        RightHindLeg = root.GetChild("right_hind_leg");
        LeftHindLeg = root.GetChild("left_hind_leg");
        RightFrontLeg = root.GetChild("right_front_leg");
        LeftFrontLeg = root.GetChild("left_front_leg");
    }

    //CreateBodyMesh builds the shared quadruped head/body/leg layout, maps to vanilla createBodyMesh
    protected static ModelPart CreateBodyMesh(int legSize, bool mirrorLeft, bool mirrorRight,
        float textureWidth = 64f, float textureHeight = 64f)
    {
        var head = new ModelPartBuilder().TexOffs(0, 0)
            .AddBox(-4f, -4f, -8f, 8f, 8f, 8f)
            .Build(PartPose.Offset(0f, 18 - legSize, -6f), textureWidth, textureHeight);
        var body = new ModelPartBuilder().TexOffs(28, 8)
            .AddBox(-5f, -10f, -7f, 10f, 16f, 8f)
            .Build(PartPose.OffsetAndRotation(0f, 17 - legSize, 2f, MathF.PI / 2f, 0f, 0f), textureWidth, textureHeight);
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>())
            .AddChild("head", head)
            .AddChild("body", body);
        CreateLegs(root, legSize, mirrorLeft, mirrorRight, textureWidth, textureHeight);
        return root;
    }

    //CreateLegs builds the four legs of a quadruped, maps to vanilla QuadrupedModel.createLegs
    protected static void CreateLegs(ModelPart root, int legSize, bool mirrorLeft, bool mirrorRight,
        float textureWidth = 64f, float textureHeight = 64f)
    {
        root.AddChild("right_hind_leg", BuildLeg(0, 16, legSize, mirrorRight, -3f, 24 - legSize, 7f, textureWidth, textureHeight));
        root.AddChild("left_hind_leg", BuildLeg(0, 16, legSize, mirrorLeft, 3f, 24 - legSize, 7f, textureWidth, textureHeight));
        root.AddChild("right_front_leg", BuildLeg(0, 16, legSize, mirrorRight, -3f, 24 - legSize, -5f, textureWidth, textureHeight));
        root.AddChild("left_front_leg", BuildLeg(0, 16, legSize, mirrorLeft, 3f, 24 - legSize, -5f, textureWidth, textureHeight));
    }

    //BuildLeg creates one leg with a mirrored variant and its hip/shoulder offset
    protected static ModelPart BuildLeg(int u, int v, int legSize, bool mirror, float x, float y, float z,
        float textureWidth = 64f, float textureHeight = 64f)
        => new ModelPartBuilder().TexOffs(u, v).Mirror(mirror)
            .AddBox(-2f, 0f, -2f, 4f, legSize, 4f)
            .Build(PartPose.Offset(x, y, z), textureWidth, textureHeight);

    public override void SetupAnim(EntityRenderState state)
    {
        Head.XRot = state.XRot * (MathF.PI / 180f);
        Head.YRot = state.YRot * (MathF.PI / 180f);
        var swing = state.WalkAnimationPos;
        var amount = state.WalkAnimationSpeed;
        RightHindLeg.XRot = MathF.Cos(swing * 0.6662f) * 1.4f * amount;
        LeftHindLeg.XRot = MathF.Cos(swing * 0.6662f + MathF.PI) * 1.4f * amount;
        RightFrontLeg.XRot = MathF.Cos(swing * 0.6662f + MathF.PI) * 1.4f * amount;
        LeftFrontLeg.XRot = MathF.Cos(swing * 0.6662f) * 1.4f * amount;
    }
}
