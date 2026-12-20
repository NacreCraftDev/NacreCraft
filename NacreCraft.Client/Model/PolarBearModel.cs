using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//PolarBearModel polar bear model, maps to vanilla net.minecraft.client.model.animal.polarbear.PolarBearModel
//Large bear body/head/legs at 128x64 skin; the 1.2 layer scaling is applied by PolarBearRenderer.ModelScale
public sealed class PolarBearModel : QuadrupedModel
{
    public PolarBearModel() : base(CreateRoot()) { }

    public static ModelPart CreateRoot()
    {
        var head = new ModelPartBuilder(128f, 64f).TexOffs(0, 0)
            .AddBox(-3.5f, -3f, -3f, 7f, 7f, 7f)
            .TexOffs(0, 44).AddBox(-2.5f, 1f, -6f, 5f, 3f, 3f)
            .TexOffs(26, 0).AddBox(-4.5f, -4f, -1f, 2f, 2f, 1f)
            .TexOffs(26, 0).Mirror().AddBox(2.5f, -4f, -1f, 2f, 2f, 1f).Mirror(false)
            .Build(PartPose.Offset(0f, 10f, -16f), 128f, 64f);
        var body = new ModelPartBuilder(128f, 64f).TexOffs(0, 19)
            .AddBox(-5f, -13f, -7f, 14f, 14f, 11f)
            .TexOffs(39, 0).AddBox(-4f, -25f, -7f, 12f, 12f, 10f)
            .Build(PartPose.OffsetAndRotation(-2f, 9f, 12f, MathF.PI / 2f, 0f, 0f), 128f, 64f);
        ModelPart HindLeg(float x) => new ModelPartBuilder(128f, 64f).TexOffs(50, 22)
            .AddBox(-2f, 0f, -2f, 4f, 10f, 8f).Build(PartPose.Offset(x, 14f, 6f), 128f, 64f);
        ModelPart FrontLeg(float x) => new ModelPartBuilder(128f, 64f).TexOffs(50, 40)
            .AddBox(-2f, 0f, -2f, 4f, 10f, 6f).Build(PartPose.Offset(x, 14f, -8f), 128f, 64f);
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("head", head)
            .AddChild("body", body)
            .AddChild("right_hind_leg", HindLeg(-4.5f))
            .AddChild("left_hind_leg", HindLeg(4.5f))
            .AddChild("right_front_leg", FrontLeg(-3.5f))
            .AddChild("left_front_leg", FrontLeg(3.5f));
        return root;
    }
}

//BabyPolarBearModel baby polar bear model, maps to vanilla net.minecraft.client.model.animal.polarbear.BabyPolarBearModel
public sealed class BabyPolarBearModel : QuadrupedModel
{
    public BabyPolarBearModel() : base(CreateRoot()) { }

    public static ModelPart CreateRoot()
    {
        var head = new ModelPartBuilder(64f, 64f).TexOffs(0, 0)
            .AddBox(-3f, -2.625f, -4.25f, 6f, 5f, 4f)
            .TexOffs(20, 3).AddBox(-2f, 0.375f, -6.25f, 4f, 2f, 2f)
            .TexOffs(20, 0).AddBox(-4f, -3.625f, -2.75f, 2f, 2f, 1f)
            .TexOffs(26, 0).AddBox(2f, -3.625f, -2.75f, 2f, 2f, 1f)
            .Build(PartPose.Offset(0f, 18.625f, -5.75f), 64f, 64f);
        var body = new ModelPartBuilder(64f, 64f).TexOffs(0, 9)
            .AddBox(-4f, -3.5f, -6f, 8f, 7f, 12f)
            .Build(PartPose.Offset(0f, 17.5f, 0f), 64f, 64f);
        ModelPart Leg(int u, float x, float z) => new ModelPartBuilder(64f, 64f).TexOffs(u, z > 0 ? 34 : 28)
            .AddBox(-1.5f, -0.5f, -1.5f, 3f, 3f, 3f).Build(PartPose.Offset(x, 21.5f, z), 64f, 64f);
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("body", body)
            .AddChild("head", head)
            .AddChild("right_hind_leg", Leg(0, -2.5f, 4.5f))
            .AddChild("left_hind_leg", Leg(12, 2.5f, 4.5f))
            .AddChild("right_front_leg", Leg(0, -2.5f, -4.5f))
            .AddChild("left_front_leg", Leg(12, 2.5f, -4.5f));
        return root;
    }
}
