using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//BabySheepModel baby sheep model, maps to vanilla net.minecraft.client.model.animal.sheep.BabySheepModel
//Compact sheep on a 64x32 skin; the baby wool layer reuses this geometry with the baby wool texture
public sealed class BabySheepModel : QuadrupedModel
{
    public BabySheepModel() : base(CreateRoot()) { }

    public static ModelPart CreateRoot()
    {
        var head = new ModelPartBuilder(64f, 32f).TexOffs(0, 0)
            .AddBox(-2.5f, -4.5f, -3.5f, 5f, 5f, 5f)
            .Build(PartPose.Offset(0f, 15.5f, -2.5f), 64f, 32f);
        var body = new ModelPartBuilder(64f, 32f).TexOffs(0, 10)
            .AddBox(-3f, -2f, -4.5f, 6f, 4f, 9f)
            .Build(PartPose.Offset(0f, 17f, 0.5f), 64f, 32f);
        ModelPart Leg(int u, int v, float x, float z)
            => new ModelPartBuilder(64f, 32f).TexOffs(u, v)
                .AddBox(-1f, 0f, -1f, 2f, 5f, 2f)
                .Build(PartPose.Offset(x, 19f, z), 64f, 32f);
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>())
            .AddChild("body", body)
            .AddChild("head", head)
            .AddChild("right_hind_leg", Leg(0, 23, -2f, 3f))
            .AddChild("left_hind_leg", Leg(24, 12, 2f, 3f))
            .AddChild("right_front_leg", Leg(8, 23, -2f, -2f))
            .AddChild("left_front_leg", Leg(24, 5, 2f, -2f));
        return root;
    }
}
