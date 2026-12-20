using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//SlimeModel slime inner face/body model, maps to vanilla net.minecraft.client.model.monster.slime.SlimeModel inner body layer
public sealed class SlimeModel : EntityModel
{
    public SlimeModel() : base(CreateInnerRoot()) { }

    public static ModelPart CreateInnerRoot()
    {
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("cube", new ModelPartBuilder(64f, 32f).TexOffs(0, 16)
            .AddBox(-3f, 17f, -3f, 6f, 6f, 6f).Build(PartPose.Zero, 64f, 32f));
        root.AddChild("right_eye", new ModelPartBuilder(64f, 32f).TexOffs(32, 0)
            .AddBox(-3.25f, 18f, -3.5f, 2f, 2f, 2f).Build(PartPose.Zero, 64f, 32f));
        root.AddChild("left_eye", new ModelPartBuilder(64f, 32f).TexOffs(32, 4)
            .AddBox(1.25f, 18f, -3.5f, 2f, 2f, 2f).Build(PartPose.Zero, 64f, 32f));
        root.AddChild("mouth", new ModelPartBuilder(64f, 32f).TexOffs(32, 8)
            .AddBox(0f, 21f, -3.5f, 1f, 1f, 1f).Build(PartPose.Zero, 64f, 32f));
        return root;
    }
}

//SlimeOuterModel slime outer translucent layer, maps to vanilla SLIME_OUTER cube layer
public sealed class SlimeOuterModel : EntityModel
{
    public SlimeOuterModel() : base(CreateOuterRoot()) { }

    public static ModelPart CreateOuterRoot()
    {
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("cube", new ModelPartBuilder(64f, 32f).TexOffs(0, 0)
            .AddBox(-4f, 16f, -4f, 8f, 8f, 8f).Build(PartPose.Zero, 64f, 32f));
        return root;
    }
}
