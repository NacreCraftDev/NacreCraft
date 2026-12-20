using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//MinecartModel minecart model, maps to vanilla net.minecraft.client.model.object.cart.MinecartModel
public sealed class MinecartModel : EntityModel
{
    public MinecartModel() : base(CreateRoot()) { }

    public static ModelPart CreateRoot()
    {
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("bottom", new ModelPartBuilder(64f, 32f).TexOffs(0, 10)
            .AddBox(-10f, -8f, -1f, 20f, 16f, 2f)
            .Build(PartPose.OffsetAndRotation(0f, 4f, 0f, MathF.PI / 2f, 0f, 0f), 64f, 32f));
        var side = new ModelPartBuilder(64f, 32f).TexOffs(0, 0)
            .AddBox(-8f, -9f, -1f, 16f, 8f, 2f);
        root.AddChild("front", side.Build(PartPose.OffsetAndRotation(-9f, 4f, 0f, 0f, 4.712389f, 0f), 64f, 32f));
        root.AddChild("back", side.Build(PartPose.OffsetAndRotation(9f, 4f, 0f, 0f, 1.5707964f, 0f), 64f, 32f));
        root.AddChild("left", side.Build(PartPose.OffsetAndRotation(0f, 4f, -7f, 0f, MathF.PI, 0f), 64f, 32f));
        root.AddChild("right", side.Build(PartPose.Offset(0f, 4f, 7f), 64f, 32f));
        return root;
    }
}
