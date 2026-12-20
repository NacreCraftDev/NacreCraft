using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Render.Entity.State;

namespace NacreCraft.Client.Model;

//CreeperModel creeper model, maps to vanilla net.minecraft.client.model.monster.creeper.CreeperModel
//Head, body and four short legs on a 64x32 skin
public sealed class CreeperModel : EntityModel
{
    private const float DegreesToRadians = MathF.PI / 180f;

    private readonly ModelPart _head;
    private readonly ModelPart _rightHindLeg;
    private readonly ModelPart _leftHindLeg;
    private readonly ModelPart _rightFrontLeg;
    private readonly ModelPart _leftFrontLeg;

    public CreeperModel() : base(CreateRoot())
    {
        _head = Root.GetChild("head");
        _rightHindLeg = Root.GetChild("right_hind_leg");
        _leftHindLeg = Root.GetChild("left_hind_leg");
        _rightFrontLeg = Root.GetChild("right_front_leg");
        _leftFrontLeg = Root.GetChild("left_front_leg");
    }

    private static ModelPart CreateRoot()
    {
        var head = new ModelPartBuilder(64f, 32f).TexOffs(0, 0).AddBox(-4f, -8f, -4f, 8f, 8f, 8f)
            .Build(PartPose.Offset(0f, 6f, 0f));
        var body = new ModelPartBuilder(64f, 32f).TexOffs(16, 16).AddBox(-4f, 0f, -2f, 8f, 12f, 4f)
            .Build(PartPose.Offset(0f, 6f, 0f));
        var leg = new ModelPartBuilder(64f, 32f).TexOffs(0, 16).AddBox(-2f, 0f, -2f, 4f, 6f, 4f);

        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("head", head)
            .AddChild("body", body)
            .AddChild("right_hind_leg", leg.Build(PartPose.Offset(-2f, 18f, 4f)))
            .AddChild("left_hind_leg", leg.Build(PartPose.Offset(2f, 18f, 4f)))
            .AddChild("right_front_leg", leg.Build(PartPose.Offset(-2f, 18f, -4f)))
            .AddChild("left_front_leg", leg.Build(PartPose.Offset(2f, 18f, -4f)));
        return root;
    }

    public override void SetupAnim(EntityRenderState state)
    {
        _head.YRot = state.YRot * DegreesToRadians;
        _head.XRot = state.XRot * DegreesToRadians;
        var swing = state.WalkAnimationPos;
        var amount = state.WalkAnimationSpeed;
        _rightHindLeg.XRot = MathF.Cos(swing * 0.6662f) * 1.4f * amount;
        _leftHindLeg.XRot = MathF.Cos(swing * 0.6662f + MathF.PI) * 1.4f * amount;
        _rightFrontLeg.XRot = MathF.Cos(swing * 0.6662f + MathF.PI) * 1.4f * amount;
        _leftFrontLeg.XRot = MathF.Cos(swing * 0.6662f) * 1.4f * amount;
    }
}
