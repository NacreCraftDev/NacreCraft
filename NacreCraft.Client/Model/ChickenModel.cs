using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Render.Entity.State;

namespace NacreCraft.Client.Model;

//ChickenModel adult chicken model, maps to vanilla net.minecraft.client.model.animal.chicken.AdultChickenModel
//Head with beak/wattle, body, two legs and two flapping wings on a 64x32 skin
public sealed class ChickenModel : EntityModel
{
    private const float DegreesToRadians = MathF.PI / 180f;

    private readonly ModelPart _head;
    private readonly ModelPart _rightLeg;
    private readonly ModelPart _leftLeg;
    private readonly ModelPart _rightWing;
    private readonly ModelPart _leftWing;

    public ChickenModel() : base(CreateRoot())
    {
        _head = Root.GetChild("head");
        _rightLeg = Root.GetChild("right_leg");
        _leftLeg = Root.GetChild("left_leg");
        _rightWing = Root.GetChild("right_wing");
        _leftWing = Root.GetChild("left_wing");
    }

    private static ModelPart CreateRoot()
    {
        var beak = new ModelPartBuilder(64f, 32f).TexOffs(14, 0).AddBox(-2f, -4f, -4f, 4f, 2f, 2f).Build();
        var wattle = new ModelPartBuilder(64f, 32f).TexOffs(14, 4).AddBox(-1f, -2f, -3f, 2f, 2f, 2f).Build();
        var head = new ModelPartBuilder(64f, 32f).TexOffs(0, 0)
            .AddBox(-2f, -6f, -2f, 4f, 6f, 3f)
            .Build(PartPose.Offset(0f, 15f, -4f))
            .AddChild("beak", beak)
            .AddChild("red_thing", wattle);
        var body = new ModelPartBuilder(64f, 32f).TexOffs(0, 9)
            .AddBox(-3f, -4f, -3f, 6f, 8f, 6f)
            .Build(PartPose.OffsetAndRotation(0f, 16f, 0f, MathF.PI / 2f, 0f, 0f));
        var rightLeg = new ModelPartBuilder(64f, 32f).TexOffs(26, 0).AddBox(-1f, 0f, -3f, 3f, 5f, 3f)
            .Build(PartPose.Offset(-2f, 19f, 1f));
        var leftLeg = new ModelPartBuilder(64f, 32f).TexOffs(26, 0).AddBox(-1f, 0f, -3f, 3f, 5f, 3f)
            .Build(PartPose.Offset(1f, 19f, 1f));
        var rightWing = new ModelPartBuilder(64f, 32f).TexOffs(24, 13).AddBox(0f, 0f, -3f, 1f, 4f, 6f)
            .Build(PartPose.Offset(-4f, 13f, 0f));
        var leftWing = new ModelPartBuilder(64f, 32f).TexOffs(24, 13).AddBox(-1f, 0f, -3f, 1f, 4f, 6f)
            .Build(PartPose.Offset(4f, 13f, 0f));

        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("head", head)
            .AddChild("body", body)
            .AddChild("right_leg", rightLeg)
            .AddChild("left_leg", leftLeg)
            .AddChild("right_wing", rightWing)
            .AddChild("left_wing", leftWing);
        return root;
    }

    public override void SetupAnim(EntityRenderState state)
    {
        _head.XRot = state.XRot * DegreesToRadians;
        _head.YRot = state.YRot * DegreesToRadians;
        var swing = state.WalkAnimationPos;
        var amount = state.WalkAnimationSpeed;
        _rightLeg.XRot = MathF.Cos(swing * 0.6662f) * 1.4f * amount;
        _leftLeg.XRot = MathF.Cos(swing * 0.6662f + MathF.PI) * 1.4f * amount;
        //Wings are driven from the idle clock because flap state is not synced to the client yet
        var flap = (MathF.Sin(state.AgeInTicks * 0.6f) + 1f) * 0.2f * amount;
        _rightWing.ZRot = flap;
        _leftWing.ZRot = -flap;
    }
}
