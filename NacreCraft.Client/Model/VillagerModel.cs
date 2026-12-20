using System.Numerics;
using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Render.Entity.State;

namespace NacreCraft.Client.Model;

//VillagerModel adult villager model, maps to vanilla net.minecraft.client.model.npc.VillagerModel
//64x64 villager skin with tall head, nose, hat/hat_rim, jacket and crossed arms
public class VillagerModel : EntityModel
{
    private const float DegreesToRadians = MathF.PI / 180f;

    protected readonly ModelPart Head;
    protected readonly ModelPart RightLeg;
    protected readonly ModelPart LeftLeg;
    protected readonly ModelPart Arms;

    public VillagerModel() : base(CreateRoot())
    {
        Head = Root.GetChild("head");
        RightLeg = Root.GetChild("right_leg");
        LeftLeg = Root.GetChild("left_leg");
        Arms = Root.GetChild("arms");
    }

    protected VillagerModel(ModelPart root) : base(root)
    {
        Head = root.GetChild("head");
        RightLeg = root.GetChild("right_leg");
        LeftLeg = root.GetChild("left_leg");
        Arms = root.GetChild("arms");
    }

    public static ModelPart CreateRoot()
    {
        var hatRim = new ModelPartBuilder(64f, 64f).TexOffs(30, 47)
            .AddBox(-8f, -8f, -6f, 16f, 16f, 1f)
            .Build(PartPose.OffsetAndRotation(0f, 0f, 0f, -MathF.PI / 2f, 0f, 0f), 64f, 64f);
        var hat = new ModelPartBuilder(64f, 64f).TexOffs(32, 0).Grow(0.51f)
            .AddBox(-4f, -10f, -4f, 8f, 10f, 8f)
            .Build(PartPose.Zero, 64f, 64f)
            .AddChild("hat_rim", hatRim);
        var nose = new ModelPartBuilder(64f, 64f).TexOffs(24, 0)
            .AddBox(-1f, -1f, -6f, 2f, 4f, 2f)
            .Build(PartPose.Offset(0f, -2f, 0f), 64f, 64f);
        var head = new ModelPartBuilder(64f, 64f).TexOffs(0, 0)
            .AddBox(-4f, -10f, -4f, 8f, 10f, 8f)
            .Build(PartPose.Zero, 64f, 64f)
            .AddChild("hat", hat)
            .AddChild("nose", nose);
        var jacket = new ModelPartBuilder(64f, 64f).TexOffs(0, 38).Grow(0.5f)
            .AddBox(-4f, 0f, -3f, 8f, 20f, 6f)
            .Build(PartPose.Zero, 64f, 64f);
        var body = new ModelPartBuilder(64f, 64f).TexOffs(16, 20)
            .AddBox(-4f, 0f, -3f, 8f, 12f, 6f)
            .Build(PartPose.Zero, 64f, 64f)
            .AddChild("jacket", jacket);
        var arms = new ModelPartBuilder(64f, 64f).TexOffs(44, 22)
            .AddBox(-8f, -2f, -2f, 4f, 8f, 4f)
            .TexOffs(44, 22).Mirror().AddBox(4f, -2f, -2f, 4f, 8f, 4f).Mirror(false)
            .TexOffs(40, 38).AddBox(-4f, 2f, -2f, 8f, 4f, 4f)
            .Build(PartPose.OffsetAndRotation(0f, 3f, -1f, -0.75f, 0f, 0f), 64f, 64f);
        var rightLeg = new ModelPartBuilder(64f, 64f).TexOffs(0, 22)
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(-2f, 12f, 0f), 64f, 64f);
        var leftLeg = new ModelPartBuilder(64f, 64f).TexOffs(0, 22).Mirror()
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(2f, 12f, 0f), 64f, 64f);
        //LayerDefinitions applies the villagerLikeScale 0.9375 mesh transformer into the root pose
        var rootPose = new PartPose(new Vector3(0f, 1.501f, 0f), Vector3.Zero, new Vector3(0.9375f));
        var root = new ModelPart(rootPose, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("head", head)
            .AddChild("body", body)
            .AddChild("arms", arms)
            .AddChild("right_leg", rightLeg)
            .AddChild("left_leg", leftLeg);
        return root;
    }

    public override void SetupAnim(EntityRenderState state)
    {
        Head.YRot = state.YRot * DegreesToRadians;
        Head.XRot = state.XRot * DegreesToRadians;
        RightLeg.XRot = MathF.Cos(state.WalkAnimationPos * 0.6662f) * 1.4f * state.WalkAnimationSpeed * 0.5f;
        LeftLeg.XRot = MathF.Cos(state.WalkAnimationPos * 0.6662f + MathF.PI) * 1.4f * state.WalkAnimationSpeed * 0.5f;
        RightLeg.YRot = 0f;
        LeftLeg.YRot = 0f;
    }
}

//BabyVillagerModel baby villager model, maps to vanilla net.minecraft.client.model.npc.BabyVillagerModel
public sealed class BabyVillagerModel : VillagerModel
{
    public BabyVillagerModel() : base(CreateBabyRoot()) { }

    public static ModelPart CreateBabyRoot()
    {
        var rightHand = new ModelPartBuilder(64f, 64f).TexOffs(36, 15)
            .AddBox(-1f, -2.4925f, -1.8401f, 2f, 4f, 2f)
            .TexOffs(16, 15).AddBox(5f, -2.4925f, -1.8401f, 2f, 4f, 2f)
            .Build(PartPose.OffsetAndRotation(-3f, 1.4025f, -0.9599f, -1.0472f, 0f, 0f), 64f, 64f);
        var middleArm = new ModelPartBuilder(64f, 64f).TexOffs(24, 17)
            .AddBox(-2f, -0.9924f, -0.9825f, 4f, 2f, 2f)
            .Build(PartPose.OffsetAndRotation(0f, 0.9024f, -1.8175f, -1.0472f, 0f, 0f), 64f, 64f);
        var arms = new ModelPart(PartPose.Offset(0f, 17.5f, 0f), new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>())
            .AddChild("right_hand", rightHand).AddChild("middlearm_r1", middleArm);
        var head = new ModelPartBuilder(64f, 64f).TexOffs(0, 0)
            .AddBox(-4f, -8f, -3.5f, 8f, 8f, 7f)
            .Build(PartPose.Offset(0f, 16f, 0f), 64f, 64f)
            .AddChild("hat", new ModelPartBuilder(64f, 64f).TexOffs(0, 30).Grow(0.3f)
                .AddBox(-4f, -4f, -3.5f, 8f, 8f, 7f).Build(PartPose.Offset(0f, -4f, 0f), 64f, 64f))
            .AddChild("hat_rim", new ModelPartBuilder(64f, 64f).TexOffs(0, 45)
                .AddBox(-7f, -0.5f, -6f, 14f, 1f, 12f).Build(PartPose.Offset(0f, -4.5f, 0f), 64f, 64f))
            .AddChild("nose", new ModelPartBuilder(64f, 64f).TexOffs(23, 0)
                .AddBox(-1f, 0f, -0.5f, 2f, 2f, 1f).Build(PartPose.Offset(0f, -2f, -4f), 64f, 64f));
        var body = new ModelPartBuilder(64f, 64f).TexOffs(0, 15)
            .AddBox(-2f, -2.75f, -1.5f, 4f, 5f, 3f)
            .Build(PartPose.Offset(0f, 18.75f, 0f), 64f, 64f);
        var bbMain = new ModelPartBuilder(64f, 64f).TexOffs(16, 21).Grow(0.2f)
            .AddBox(-2.5f, -8f, -1.5f, 4f, 6f, 3f)
            .Build(PartPose.Offset(0.5f, 24f, 0f), 64f, 64f);
        var rightLeg = new ModelPartBuilder(64f, 64f).TexOffs(8, 23)
            .AddBox(-1f, -0.5f, -1f, 2f, 3f, 2f)
            .Build(PartPose.Offset(-1f, 21.5f, 0f), 64f, 64f);
        var leftLeg = new ModelPartBuilder(64f, 64f).TexOffs(0, 23)
            .AddBox(-1f, -0.5f, -1f, 2f, 3f, 2f)
            .Build(PartPose.Offset(1f, 21.5f, 0f), 64f, 64f);
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("arms", arms)
            .AddChild("head", head)
            .AddChild("body", body)
            .AddChild("bb_main", bbMain)
            .AddChild("right_leg", rightLeg)
            .AddChild("left_leg", leftLeg);
        return root;
    }
}
