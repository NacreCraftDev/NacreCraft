using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//SheepWoolModel sheep wool layer, maps to vanilla minecraft:sheep#wool (SheepFurModel)
//Inflated wool boxes over the same quadruped pivots; shares the base sheep walk animation
public sealed class SheepWoolModel : QuadrupedModel
{
    public SheepWoolModel() : base(CreateRoot()) { }

    //CreateRoot builds the 64x32 wool layer geometry
    public static ModelPart CreateRoot()
    {
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("head", new ModelPartBuilder(64f, 32f).TexOffs(0, 0).Grow(0.6f)
            .AddBox(-3f, -4f, -4f, 6f, 6f, 6f)
            .Build(PartPose.Offset(0f, 6f, -8f), 64f, 32f));
        root.AddChild("body", new ModelPartBuilder(64f, 32f).TexOffs(28, 8).Grow(1.75f)
            .AddBox(-4f, -10f, -7f, 8f, 16f, 6f)
            .Build(PartPose.OffsetAndRotation(0f, 5f, 2f, MathF.PI / 2f, 0f, 0f), 64f, 32f));
        root.AddChild("right_hind_leg", BuildLeg(-3f, 24f - 12f, 7f));
        root.AddChild("left_hind_leg", BuildLeg(3f, 24f - 12f, 7f));
        root.AddChild("right_front_leg", BuildLeg(-3f, 24f - 12f, -5f));
        root.AddChild("left_front_leg", BuildLeg(3f, 24f - 12f, -5f));
        return root;
    }

    private static ModelPart BuildLeg(float x, float y, float z)
        => new ModelPartBuilder(64f, 32f).TexOffs(0, 16).Grow(0.5f)
            .AddBox(-2f, 0f, -2f, 4f, 6f, 4f)
            .Build(PartPose.Offset(x, y, z), 64f, 32f);
}
