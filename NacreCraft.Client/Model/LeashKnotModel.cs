using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//LeashKnotModel leash fence knot model, maps to vanilla net.minecraft.client.model.object.leash.LeashKnotModel
public sealed class LeashKnotModel : EntityModel
{
    public LeashKnotModel() : base(CreateRoot()) { }

    public static ModelPart CreateRoot()
    {
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("knot", new ModelPartBuilder(32f, 32f).TexOffs(0, 0)
            .AddBox(-3f, -8f, -3f, 6f, 8f, 6f)
            .Build(PartPose.Zero, 32f, 32f));
        return root;
    }
}
