using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Render.Entity.State;

namespace NacreCraft.Client.Model;

//BabyChickenModel baby chicken model, maps to vanilla net.minecraft.client.model.animal.chicken.BabyChickenModel
//Small headless chick body, legs and wings on a 16x16 skin
public sealed class BabyChickenModel : EntityModel
{
    private const float DegreesToRadians = MathF.PI / 180f;

    private readonly ModelPart _rightLeg;
    private readonly ModelPart _leftLeg;
    private readonly ModelPart _rightWing;
    private readonly ModelPart _leftWing;

    public BabyChickenModel() : base(CreateRoot())
    {
        _rightLeg = Root.GetChild("right_leg");
        _leftLeg = Root.GetChild("left_leg");
        _rightWing = Root.GetChild("right_wing");
        _leftWing = Root.GetChild("left_wing");
    }

    public static ModelPart CreateRoot()
    {
        var body = new ModelPartBuilder(16f, 16f).TexOffs(0, 0)
            .AddBox(-2f, -2.25f, -0.75f, 4f, 4f, 4f)
            .TexOffs(10, 8).AddBox(-1f, -0.25f, -1.75f, 2f, 1f, 1f)
            .Build(PartPose.Offset(0f, 20.25f, -1.25f), 16f, 16f);
        var leftLeg = new ModelPartBuilder(16f, 16f).TexOffs(2, 2)
            .AddBox(-0.5f, 0f, 0f, 1f, 2f, 0f)
            .TexOffs(0, 1).AddBox(-0.5f, 2f, -1f, 1f, 0f, 1f)
            .Build(PartPose.Offset(1f, 22f, 0.5f), 16f, 16f);
        var rightLeg = new ModelPartBuilder(16f, 16f).TexOffs(0, 2)
            .AddBox(-0.5f, 0f, 0f, 1f, 2f, 0f)
            .TexOffs(0, 0).AddBox(-0.5f, 2f, -1f, 1f, 0f, 1f)
            .Build(PartPose.Offset(-1f, 22f, 0.5f), 16f, 16f);
        var rightWing = new ModelPartBuilder(16f, 16f).TexOffs(6, 8)
            .AddBox(0f, 0f, -1f, 1f, 0f, 2f)
            .Build(PartPose.Offset(2f, 20f, 0f), 16f, 16f);
        var leftWing = new ModelPartBuilder(16f, 16f).TexOffs(4, 8)
            .AddBox(-1f, 0f, -1f, 1f, 0f, 2f)
            .Build(PartPose.Offset(-2f, 20f, 0f), 16f, 16f);

        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("body", body)
            .AddChild("left_leg", leftLeg)
            .AddChild("right_leg", rightLeg)
            .AddChild("right_wing", rightWing)
            .AddChild("left_wing", leftWing);
        return root;
    }

    public override void SetupAnim(EntityRenderState state)
    {
        var swing = state.WalkAnimationPos;
        var amount = state.WalkAnimationSpeed;
        _rightLeg.XRot = MathF.Cos(swing * 0.6662f) * 1.4f * amount;
        _leftLeg.XRot = MathF.Cos(swing * 0.6662f + MathF.PI) * 1.4f * amount;
        var flap = (MathF.Sin(state.AgeInTicks * 0.6f) + 1f) * 0.2f * amount;
        _rightWing.ZRot = flap;
        _leftWing.ZRot = -flap;
    }
}
