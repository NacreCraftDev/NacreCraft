using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//PigModel pig model, maps to vanilla net.minecraft.client.model.animal.pig.PigModel
//Shared quadruped body with a short-snouted head on a 64x64 pig skin
public sealed class PigModel : QuadrupedModel
{
    public PigModel() : base(CreateRoot()) { }

    private static ModelPart CreateRoot()
    {
        var root = CreateBodyMesh(6, mirrorLeft: true, mirrorRight: false);
        var head = new ModelPartBuilder().TexOffs(0, 0)
            .AddBox(-4f, -4f, -8f, 8f, 8f, 8f)
            .TexOffs(16, 16).AddBox(-2f, 0f, -9f, 4f, 3f, 1f)
            .Build(PartPose.Offset(0f, 12f, -6f));
        root.AddChild("head", head);
        return root;
    }
}
