using System.Numerics;
using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//ArrowModel arrow projectile model, maps to vanilla net.minecraft.client.model.object.projectile.ArrowModel
//Root scaled 0.9 with angled fletching cross planes and a scaled 0.8 back plane on a 32x32 skin
public sealed class ArrowModel : EntityModel
{
    public ArrowModel() : base(CreateRoot()) { }

    public static ModelPart CreateRoot()
    {
        var cross = new ModelPartBuilder(32f, 32f).TexOffs(0, 0).UvScale(1f, 0.8f)
            .AddBox(-12f, -2f, 0f, 16f, 4f, 0f);
        var cross1 = cross.Build(PartPose.OffsetAndRotation(0f, 0f, 0f, 0.7853982f, 0f, 0f), 32f, 32f);
        var cross2 = cross.Build(PartPose.OffsetAndRotation(0f, 0f, 0f, 2.3561945f, 0f, 0f), 32f, 32f);
        var back = new ModelPartBuilder(32f, 32f).TexOffs(0, 0)
            .AddBox(0f, -2.5f, -2.5f, 0f, 5f, 5f)
            .Build(PartPose.OffsetAndRotation(-11f, 0f, 0f, 0.7853982f, 0f, 0f).WithScale(0.8f, 0.8f, 0.8f), 32f, 32f);
        var scaledRoot = new ModelPart(PartPose.Zero.WithScale(0.9f, 0.9f, 0.9f),
            new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        scaledRoot.AddChild("back", back).AddChild("cross_1", cross1).AddChild("cross_2", cross2);
        return scaledRoot;
    }
}
