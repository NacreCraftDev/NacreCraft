using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Render.Entity.State;

namespace NacreCraft.Client.Model;

//ArmorStandModel armor stand model, maps to vanilla net.minecraft.client.model.object.armorstand.ArmorStandModel
//Thin wooden stand parts with body sticks and base plate on a 64x64 skin; default flags hide arms and hat
public sealed class ArmorStandModel : HumanoidModel
{
    private readonly ModelPart _rightBodyStick;
    private readonly ModelPart _leftBodyStick;
    private readonly ModelPart _shoulderStick;
    private readonly ModelPart _basePlate;

    public ArmorStandModel() : base(CreateRoot())
    {
        _rightBodyStick = Root.GetChild("right_body_stick");
        _leftBodyStick = Root.GetChild("left_body_stick");
        _shoulderStick = Root.GetChild("shoulder_stick");
        _basePlate = Root.GetChild("base_plate");
        Hat.Visible = false;
        RightArm.Visible = false;
        LeftArm.Visible = false;
    }

    public static ModelPart CreateRoot()
    {
        var emptyHat = new ModelPartBuilder(64f, 64f).TexOffs(32, 0).Grow(0.5f)
            .AddBox(-4f, -8f, -4f, 8f, 8f, 8f)
            .Build(PartPose.Zero, 64f, 64f);
        var head = new ModelPartBuilder(64f, 64f).TexOffs(0, 0)
            .AddBox(-1f, -7f, -1f, 2f, 7f, 2f)
            .Build(PartPose.Offset(0f, 1f, 0f), 64f, 64f)
            .AddChild("hat", emptyHat);
        var body = new ModelPartBuilder(64f, 64f).TexOffs(0, 26)
            .AddBox(-6f, 0f, -1.5f, 12f, 3f, 3f)
            .Build(PartPose.Zero, 64f, 64f);
        var rightArm = new ModelPartBuilder(64f, 64f).TexOffs(24, 0)
            .AddBox(-2f, -2f, -1f, 2f, 12f, 2f)
            .Build(PartPose.Offset(-5f, 2f, 0f), 64f, 64f);
        var leftArm = new ModelPartBuilder(64f, 64f).TexOffs(32, 16).Mirror()
            .AddBox(0f, -2f, -1f, 2f, 12f, 2f)
            .Build(PartPose.Offset(5f, 2f, 0f), 64f, 64f);
        var rightLeg = new ModelPartBuilder(64f, 64f).TexOffs(8, 0)
            .AddBox(-1f, 0f, -1f, 2f, 11f, 2f)
            .Build(PartPose.Offset(-1.9f, 12f, 0f), 64f, 64f);
        var leftLeg = new ModelPartBuilder(64f, 64f).TexOffs(40, 16).Mirror()
            .AddBox(-1f, 0f, -1f, 2f, 11f, 2f)
            .Build(PartPose.Offset(1.9f, 12f, 0f), 64f, 64f);
        var rightBodyStick = new ModelPartBuilder(64f, 64f).TexOffs(16, 0)
            .AddBox(-3f, 3f, -1f, 2f, 7f, 2f)
            .Build(PartPose.Zero, 64f, 64f);
        var leftBodyStick = new ModelPartBuilder(64f, 64f).TexOffs(48, 16)
            .AddBox(1f, 3f, -1f, 2f, 7f, 2f)
            .Build(PartPose.Zero, 64f, 64f);
        var shoulderStick = new ModelPartBuilder(64f, 64f).TexOffs(0, 48)
            .AddBox(-4f, 10f, -1f, 8f, 2f, 2f)
            .Build(PartPose.Zero, 64f, 64f);
        var basePlate = new ModelPartBuilder(64f, 64f).TexOffs(0, 32)
            .AddBox(-6f, 11f, -6f, 12f, 1f, 12f)
            .Build(PartPose.Offset(0f, 12f, 0f), 64f, 64f);
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("head", head)
            .AddChild("body", body)
            .AddChild("right_arm", rightArm)
            .AddChild("left_arm", leftArm)
            .AddChild("right_leg", rightLeg)
            .AddChild("left_leg", leftLeg)
            .AddChild("right_body_stick", rightBodyStick)
            .AddChild("left_body_stick", leftBodyStick)
            .AddChild("shoulder_stick", shoulderStick)
            .AddChild("base_plate", basePlate);
        return root;
    }

    public override void SetupAnim(EntityRenderState state)
    {
        base.SetupAnim(state);
    }
}
