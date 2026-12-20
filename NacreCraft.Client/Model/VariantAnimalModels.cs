using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Render.Entity.State;

namespace NacreCraft.Client.Model;

//ColdCowModel cold cow variant, maps to vanilla net.minecraft.client.model.animal.cow.ColdCowModel
//Thicker body coat with offset horns on a 64x64 skin
public sealed class ColdCowModel : QuadrupedModel
{
    public ColdCowModel() : base(CreateRoot()) { }

    public static ModelPart CreateRoot()
    {
        var rightHorn = new ModelPartBuilder(64f, 64f).TexOffs(0, 40)
            .AddBox(-1.5f, -4.5f, -0.5f, 2f, 6f, 2f)
            .Build(PartPose.OffsetAndRotation(-4.5f, -2.5f, -3.5f, MathF.PI / 2f, 0f, 0f), 64f, 64f);
        var leftHorn = new ModelPartBuilder(64f, 64f).TexOffs(0, 32)
            .AddBox(-1.5f, -3f, -0.5f, 2f, 6f, 2f)
            .Build(PartPose.OffsetAndRotation(5.5f, -2.5f, -5f, MathF.PI / 2f, 0f, 0f), 64f, 64f);
        var head = new ModelPartBuilder(64f, 64f).TexOffs(0, 0)
            .AddBox(-4f, -4f, -6f, 8f, 8f, 6f)
            .TexOffs(9, 33).AddBox(-3f, 1f, -7f, 6f, 3f, 1f)
            .Build(PartPose.Offset(0f, 4f, -8f), 64f, 64f)
            .AddChild("right_horn", rightHorn)
            .AddChild("left_horn", leftHorn);
        var body = new ModelPartBuilder(64f, 64f).TexOffs(20, 32).Grow(0.5f)
            .AddBox(-6f, -10f, -7f, 12f, 18f, 10f)
            .TexOffs(18, 4).Grow(0f)
            .AddBox(-6f, -10f, -7f, 12f, 18f, 10f)
            .TexOffs(52, 0).AddBox(-2f, 2f, -8f, 4f, 6f, 1f)
            .Build(PartPose.OffsetAndRotation(0f, 5f, 2f, MathF.PI / 2f, 0f, 0f), 64f, 64f);
        ModelPart Leg(float x, float z, bool mirror)
            => new ModelPartBuilder(64f, 64f).TexOffs(0, 16).Mirror(mirror)
                .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
                .Build(PartPose.Offset(x, 12f, z), 64f, 64f);
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("head", head)
            .AddChild("body", body)
            .AddChild("right_hind_leg", Leg(-4f, 7f, false))
            .AddChild("left_hind_leg", Leg(4f, 7f, true))
            .AddChild("right_front_leg", Leg(-4f, -5f, false))
            .AddChild("left_front_leg", Leg(4f, -5f, true));
        return root;
    }
}

//WarmCowModel warm cow variant, maps to vanilla net.minecraft.client.model.animal.cow.WarmCowModel
//Cow model with extra side fur/ear boxes around the head
public sealed class WarmCowModel : QuadrupedModel
{
    public WarmCowModel() : base(CreateRoot()) { }

    public static ModelPart CreateRoot()
    {
        var head = new ModelPartBuilder(64f, 64f).TexOffs(0, 0)
            .AddBox(-4f, -4f, -6f, 8f, 8f, 6f)
            .TexOffs(1, 33).AddBox(-3f, 1f, -7f, 6f, 3f, 1f)
            .TexOffs(27, 0).AddBox(-8f, -3f, -5f, 4f, 2f, 2f)
            .TexOffs(39, 0).AddBox(-8f, -5f, -5f, 2f, 2f, 2f)
            .TexOffs(27, 0).Mirror().AddBox(4f, -3f, -5f, 4f, 2f, 2f).Mirror(false)
            .TexOffs(39, 0).Mirror().AddBox(6f, -5f, -5f, 2f, 2f, 2f).Mirror(false)
            .Build(PartPose.Offset(0f, 4f, -8f), 64f, 64f);
        var body = new ModelPartBuilder(64f, 64f).TexOffs(18, 4)
            .AddBox(-6f, -10f, -7f, 12f, 18f, 10f)
            .TexOffs(52, 0).AddBox(-2f, 2f, -8f, 4f, 6f, 1f)
            .Build(PartPose.OffsetAndRotation(0f, 5f, 2f, MathF.PI / 2f, 0f, 0f), 64f, 64f);
        ModelPart Leg(float x, float z, bool mirror)
            => new ModelPartBuilder(64f, 64f).TexOffs(0, 16).Mirror(mirror)
                .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
                .Build(PartPose.Offset(x, 12f, z), 64f, 64f);
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("head", head)
            .AddChild("body", body)
            .AddChild("right_hind_leg", Leg(-4f, 7f, false))
            .AddChild("left_hind_leg", Leg(4f, 7f, true))
            .AddChild("right_front_leg", Leg(-4f, -5f, false))
            .AddChild("left_front_leg", Leg(4f, -5f, true));
        return root;
    }
}

//ColdPigModel cold pig variant, maps to vanilla net.minecraft.client.model.animal.pig.ColdPigModel
public sealed class ColdPigModel : QuadrupedModel
{
    public ColdPigModel() : base(CreateRoot()) { }

    public static ModelPart CreateRoot()
    {
        var root = CreateBodyMesh(6, mirrorLeft: true, mirrorRight: false);
        var head = new ModelPartBuilder().TexOffs(0, 0)
            .AddBox(-4f, -4f, -8f, 8f, 8f, 8f)
            .TexOffs(16, 16).AddBox(-2f, 0f, -9f, 4f, 3f, 1f)
            .Build(PartPose.Offset(0f, 12f, -6f));
        var body = new ModelPartBuilder().TexOffs(28, 8)
            .AddBox(-5f, -10f, -7f, 10f, 16f, 8f)
            .TexOffs(28, 32).Grow(0.5f)
            .AddBox(-5f, -10f, -7f, 10f, 16f, 8f)
            .Build(PartPose.OffsetAndRotation(0f, 11f, 2f, MathF.PI / 2f, 0f, 0f));
        root.AddChild("head", head);
        root.AddChild("body", body);
        return root;
    }
}

//ColdChickenModel cold chicken variant, maps to vanilla net.minecraft.client.model.animal.chicken.ColdChickenModel
public sealed class ColdChickenModel : EntityModel
{
    private const float DegreesToRadians = MathF.PI / 180f;

    private readonly ModelPart _head;
    private readonly ModelPart _rightLeg;
    private readonly ModelPart _leftLeg;
    private readonly ModelPart _rightWing;
    private readonly ModelPart _leftWing;

    public ColdChickenModel() : base(CreateRoot())
    {
        _head = Root.GetChild("head");
        _rightLeg = Root.GetChild("right_leg");
        _leftLeg = Root.GetChild("left_leg");
        _rightWing = Root.GetChild("right_wing");
        _leftWing = Root.GetChild("left_wing");
    }

    public static ModelPart CreateRoot()
    {
        var beak = new ModelPartBuilder(64f, 32f).TexOffs(14, 0)
            .AddBox(-2f, -4f, -4f, 4f, 2f, 2f).Build(PartPose.Zero, 64f, 32f);
        var redThing = new ModelPartBuilder(64f, 32f).TexOffs(14, 4)
            .AddBox(-1f, -2f, -3f, 2f, 2f, 2f).Build(PartPose.Zero, 64f, 32f);
        var head = new ModelPartBuilder(64f, 32f).TexOffs(0, 0)
            .AddBox(-2f, -6f, -2f, 4f, 6f, 3f)
            .TexOffs(44, 0).AddBox(-3f, -7f, -2.015f, 6f, 3f, 4f)
            .Build(PartPose.Offset(0f, 15f, -4f), 64f, 32f)
            .AddChild("beak", beak)
            .AddChild("red_thing", redThing);
        var body = new ModelPartBuilder(64f, 32f).TexOffs(0, 9)
            .AddBox(-3f, -4f, -3f, 6f, 8f, 6f)
            .TexOffs(38, 9).AddBox(0f, 3f, -1f, 0f, 3f, 5f)
            .Build(PartPose.OffsetAndRotation(0f, 16f, 0f, MathF.PI / 2f, 0f, 0f), 64f, 32f);
        var rightLeg = new ModelPartBuilder(64f, 32f).TexOffs(26, 0)
            .AddBox(-1f, 0f, -3f, 3f, 5f, 3f).Build(PartPose.Offset(-2f, 19f, 1f), 64f, 32f);
        var leftLeg = new ModelPartBuilder(64f, 32f).TexOffs(26, 0)
            .AddBox(-1f, 0f, -3f, 3f, 5f, 3f).Build(PartPose.Offset(1f, 19f, 1f), 64f, 32f);
        var rightWing = new ModelPartBuilder(64f, 32f).TexOffs(24, 13)
            .AddBox(0f, 0f, -3f, 1f, 4f, 6f).Build(PartPose.Offset(-4f, 13f, 0f), 64f, 32f);
        var leftWing = new ModelPartBuilder(64f, 32f).TexOffs(24, 13)
            .AddBox(-1f, 0f, -3f, 1f, 4f, 6f).Build(PartPose.Offset(4f, 13f, 0f), 64f, 32f);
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
        var flap = (MathF.Sin(state.AgeInTicks * 0.6f) + 1f) * 0.2f * amount;
        _rightWing.ZRot = flap;
        _leftWing.ZRot = -flap;
    }
}
