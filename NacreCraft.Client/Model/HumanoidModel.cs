using System.Numerics;
using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Render.Entity.State;
using NacreCraft.Client.Render.Model;

namespace NacreCraft.Client.Model;

//HumanoidModel humanoid entity model, maps to vanilla net.minecraft.client.model.HumanoidModel
//Adult Steve proportions on a 64x64 skin; head/hair, body, two arms and two legs with vanilla box UVs
//SetupAnim drives the walk swing and head orientation from the render state
public class HumanoidModel : EntityModel
{
    private const float DegreesToRadians = MathF.PI / 180f;

    public ModelPart Head { get; }
    public ModelPart Hat { get; }
    public ModelPart Body { get; }
    public ModelPart RightArm { get; }
    public ModelPart LeftArm { get; }
    public ModelPart RightLeg { get; }
    public ModelPart LeftLeg { get; }

    public HumanoidModel() : this(CreateRoot())
    {
    }

    protected HumanoidModel(ModelPart root) : base(root)
    {
        Head = root.GetChild("head");
        Hat = Head.GetChild("hat");
        Body = root.GetChild("body");
        RightArm = root.GetChild("right_arm");
        LeftArm = root.GetChild("left_arm");
        RightLeg = root.GetChild("right_leg");
        LeftLeg = root.GetChild("left_leg");
    }

    //CreateRoot builds the adult humanoid part tree with vanilla texture offsets
    public static ModelPart CreateRoot()
    {
        var hat = new ModelPartBuilder().TexOffs(32, 0).Grow(0.5f)
            .AddBox(-4f, -8f, -4f, 8f, 8f, 8f)
            .Build(PartPose.Zero, 64f, 64f);
        var head = new ModelPartBuilder().TexOffs(0, 0)
            .AddBox(-4f, -8f, -4f, 8f, 8f, 8f)
            .Build(PartPose.Zero, 64f, 64f)
            .AddChild("hat", hat);
        var body = new ModelPartBuilder().TexOffs(16, 16)
            .AddBox(-4f, 0f, -2f, 8f, 12f, 4f)
            .Build(PartPose.Zero, 64f, 64f);
        var rightArm = new ModelPartBuilder().TexOffs(40, 16)
            .AddBox(-3f, -2f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(-5f, 2f, 0f), 64f, 64f);
        var leftArm = new ModelPartBuilder().TexOffs(40, 16).Mirror()
            .AddBox(-1f, -2f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(5f, 2f, 0f), 64f, 64f);
        var rightLeg = new ModelPartBuilder().TexOffs(0, 16)
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(-1.9f, 12f, 0f), 64f, 64f);
        var leftLeg = new ModelPartBuilder().TexOffs(0, 16).Mirror()
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(1.9f, 12f, 0f), 64f, 64f);

        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("head", head)
            .AddChild("body", body)
            .AddChild("right_arm", rightArm)
            .AddChild("left_arm", leftArm)
            .AddChild("right_leg", rightLeg)
            .AddChild("left_leg", leftLeg);
        return root;
    }

    //SetupAnim swings the limbs and turns the head, maps to vanilla HumanoidModel.setupAnim
    public override void SetupAnim(EntityRenderState state)
    {
        Head.YRot = state.YRot * DegreesToRadians;
        Head.XRot = state.XRot * DegreesToRadians;
        var swing = state.WalkAnimationPos;
        var amount = state.WalkAnimationSpeed;
        RightArm.XRot = MathF.Cos(swing * 0.6662f) * 2f * amount * 0.5f;
        LeftArm.XRot = MathF.Cos(swing * 0.6662f + MathF.PI) * 2f * amount * 0.5f;
        RightLeg.XRot = MathF.Cos(swing * 0.6662f + MathF.PI) * 1.4f * amount;
        LeftLeg.XRot = MathF.Cos(swing * 0.6662f) * 1.4f * amount;
        RightLeg.YRot = 0.005f;
        LeftLeg.YRot = -0.005f;
        RightLeg.ZRot = 0.005f;
        LeftLeg.ZRot = -0.005f;
    }
}
