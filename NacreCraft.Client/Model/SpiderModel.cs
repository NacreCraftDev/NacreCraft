using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Render.Entity.State;

namespace NacreCraft.Client.Model;

//SpiderModel spider model, maps to vanilla net.minecraft.client.model.monster.spider.SpiderModel
//Two body segments, a head and eight angled legs on a 64x32 skin
public sealed class SpiderModel : EntityModel
{
    private const float DegreesToRadians = MathF.PI / 180f;

    private readonly ModelPart _head;
    private readonly ModelPart _body0;
    private readonly ModelPart _body1;
    private readonly ModelPart _rightHindLeg;
    private readonly ModelPart _leftHindLeg;
    private readonly ModelPart _rightMiddleHindLeg;
    private readonly ModelPart _leftMiddleHindLeg;
    private readonly ModelPart _rightMiddleFrontLeg;
    private readonly ModelPart _leftMiddleFrontLeg;
    private readonly ModelPart _rightFrontLeg;
    private readonly ModelPart _leftFrontLeg;

    public SpiderModel() : base(CreateRoot())
    {
        _head = Root.GetChild("head");
        _body0 = Root.GetChild("body0");
        _body1 = Root.GetChild("body1");
        _rightHindLeg = Root.GetChild("right_hind_leg");
        _leftHindLeg = Root.GetChild("left_hind_leg");
        _rightMiddleHindLeg = Root.GetChild("right_middle_hind_leg");
        _leftMiddleHindLeg = Root.GetChild("left_middle_hind_leg");
        _rightMiddleFrontLeg = Root.GetChild("right_middle_front_leg");
        _leftMiddleFrontLeg = Root.GetChild("left_middle_front_leg");
        _rightFrontLeg = Root.GetChild("right_front_leg");
        _leftFrontLeg = Root.GetChild("left_front_leg");
    }

    private static ModelPart CreateRoot()
    {
        const float legZRot = 0.7853982f;
        const float legYRotSpan = 0.3926991f;
        var head = new ModelPartBuilder(64f, 32f).TexOffs(32, 4).AddBox(-4f, -4f, -8f, 8f, 8f, 8f)
            .Build(PartPose.Offset(0f, 15f, -3f));
        var body0 = new ModelPartBuilder(64f, 32f).TexOffs(0, 0).AddBox(-3f, -3f, -3f, 6f, 6f, 6f)
            .Build(PartPose.Offset(0f, 15f, 0f));
        var body1 = new ModelPartBuilder(64f, 32f).TexOffs(0, 12).AddBox(-5f, -4f, -6f, 10f, 8f, 12f)
            .Build(PartPose.Offset(0f, 15f, 9f));
        var rightLeg = new ModelPartBuilder(64f, 32f).TexOffs(18, 0).AddBox(-15f, -1f, -1f, 16f, 2f, 2f);
        var leftLeg = new ModelPartBuilder(64f, 32f).TexOffs(18, 0).Mirror().AddBox(-1f, -1f, -1f, 16f, 2f, 2f);

        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("head", head).AddChild("body0", body0).AddChild("body1", body1)
            .AddChild("right_hind_leg", rightLeg.Build(PartPose.OffsetAndRotation(-4f, 15f, 2f, 0f, legZRot, -legZRot)))
            .AddChild("left_hind_leg", leftLeg.Build(PartPose.OffsetAndRotation(4f, 15f, 2f, 0f, -legZRot, legZRot)))
            .AddChild("right_middle_hind_leg", rightLeg.Build(PartPose.OffsetAndRotation(-4f, 15f, 1f, 0f, legYRotSpan, -0.58119464f)))
            .AddChild("left_middle_hind_leg", leftLeg.Build(PartPose.OffsetAndRotation(4f, 15f, 1f, 0f, -legYRotSpan, 0.58119464f)))
            .AddChild("right_middle_front_leg", rightLeg.Build(PartPose.OffsetAndRotation(-4f, 15f, 0f, 0f, -legYRotSpan, -0.58119464f)))
            .AddChild("left_middle_front_leg", leftLeg.Build(PartPose.OffsetAndRotation(4f, 15f, 0f, 0f, legYRotSpan, 0.58119464f)))
            .AddChild("right_front_leg", rightLeg.Build(PartPose.OffsetAndRotation(-4f, 15f, -1f, 0f, -legZRot, -legZRot)))
            .AddChild("left_front_leg", leftLeg.Build(PartPose.OffsetAndRotation(4f, 15f, -1f, 0f, legZRot, legZRot)));
        return root;
    }

    public override void SetupAnim(EntityRenderState state)
    {
        _head.YRot = state.YRot * DegreesToRadians;
        _head.XRot = state.XRot * DegreesToRadians;
        var animationPos = state.WalkAnimationPos * 0.6662f;
        var amount = state.WalkAnimationSpeed;
        var swingHind = -(MathF.Cos(animationPos * 2f) * 0.4f) * amount;
        var swingMiddleHind = -(MathF.Cos(animationPos * 2f + MathF.PI) * 0.4f) * amount;
        var swingMiddleFront = -(MathF.Cos(animationPos * 2f + MathF.PI / 2f) * 0.4f) * amount;
        var swingFront = -(MathF.Cos(animationPos * 2f + 3f * MathF.PI / 2f) * 0.4f) * amount;
        var stepHind = MathF.Abs(MathF.Sin(animationPos) * 0.4f) * amount;
        var stepMiddleHind = MathF.Abs(MathF.Sin(animationPos + MathF.PI) * 0.4f) * amount;
        var stepMiddleFront = MathF.Abs(MathF.Sin(animationPos + MathF.PI / 2f) * 0.4f) * amount;
        var stepFront = MathF.Abs(MathF.Sin(animationPos + 3f * MathF.PI / 2f) * 0.4f) * amount;
        _rightHindLeg.YRot += swingHind;
        _leftHindLeg.YRot -= swingHind;
        _rightMiddleHindLeg.YRot += swingMiddleHind;
        _leftMiddleHindLeg.YRot -= swingMiddleHind;
        _rightMiddleFrontLeg.YRot += swingMiddleFront;
        _leftMiddleFrontLeg.YRot -= swingMiddleFront;
        _rightFrontLeg.YRot += swingFront;
        _leftFrontLeg.YRot -= swingFront;
        _rightHindLeg.ZRot += stepHind;
        _leftHindLeg.ZRot -= stepHind;
        _rightMiddleHindLeg.ZRot += stepMiddleHind;
        _leftMiddleHindLeg.ZRot -= stepMiddleHind;
        _rightMiddleFrontLeg.ZRot += stepMiddleFront;
        _leftMiddleFrontLeg.ZRot -= stepMiddleFront;
        _rightFrontLeg.ZRot += stepFront;
        _leftFrontLeg.ZRot -= stepFront;
    }
}
