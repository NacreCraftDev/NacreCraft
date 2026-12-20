using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//BabyPigModel baby pig model, maps to vanilla net.minecraft.client.model.animal.pig.BabyPigModel
//Compact pig with short legs on a 32x32 skin
public sealed class BabyPigModel : QuadrupedModel
{
    public BabyPigModel() : base(CreateRoot()) { }

    public static ModelPart CreateRoot()
    {
        var head = new ModelPartBuilder(32f, 32f).TexOffs(0, 15).Grow(0.025f)
            .AddBox(-3.5f, -5f, -5f, 7f, 6f, 6f)
            .TexOffs(6, 27).Grow(0.015f)
            .AddBox(-1.5f, -1.975f, -6f, 3f, 2f, 1f)
            .Build(PartPose.Offset(0f, 19f, -2f), 32f, 32f);
        var body = new ModelPartBuilder(32f, 32f).TexOffs(0, 0)
            .AddBox(-3.5f, -3f, -4.5f, 7f, 6f, 9f)
            .Build(PartPose.Offset(0f, 19f, 0.5f), 32f, 32f);
        ModelPart Leg(int u, int v, float x, float z)
            => new ModelPartBuilder(32f, 32f).TexOffs(u, v)
                .AddBox(-1f, 0f, -1f, 2f, 2f, 2f)
                .Build(PartPose.Offset(x, 22f, z), 32f, 32f);
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>())
            .AddChild("head", head)
            .AddChild("body", body)
            .AddChild("left_front_leg", Leg(0, 0, 2.5f, -3f))
            .AddChild("right_front_leg", Leg(23, 0, -2.5f, -3f))
            .AddChild("left_hind_leg", Leg(0, 4, 2.5f, 4f))
            .AddChild("right_hind_leg", Leg(23, 4, -2.5f, 4f));
        return root;
    }
}
