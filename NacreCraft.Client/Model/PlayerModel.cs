using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//PlayerModel player skin model, maps to vanilla net.minecraft.client.model.PlayerModel / humanoid player layer
//Uses the 64x64 skin layout with separate left arm/leg texture regions and overlay children (jacket/pants/sleeves)
public sealed class PlayerModel : HumanoidModel
{
    public PlayerModel() : base(CreatePlayerRoot()) { }

    //CreatePlayerRoot builds the player layer with the modern 64x64 skin UV layout and overlay parts
    public static ModelPart CreatePlayerRoot()
    {
        var hat = new ModelPartBuilder().TexOffs(32, 0).Grow(0.5f)
            .AddBox(-4f, -8f, -4f, 8f, 8f, 8f)
            .Build(PartPose.Zero, 64f, 64f);
        var head = new ModelPartBuilder().TexOffs(0, 0)
            .AddBox(-4f, -8f, -4f, 8f, 8f, 8f)
            .Build(PartPose.Zero, 64f, 64f)
            .AddChild("hat", hat);

        var jacket = new ModelPartBuilder().TexOffs(16, 32).Grow(0.25f)
            .AddBox(-4f, 0f, -2f, 8f, 12f, 4f)
            .Build(PartPose.Zero, 64f, 64f);
        var body = new ModelPartBuilder().TexOffs(16, 16)
            .AddBox(-4f, 0f, -2f, 8f, 12f, 4f)
            .Build(PartPose.Zero, 64f, 64f)
            .AddChild("jacket", jacket);

        var rightSleeve = new ModelPartBuilder().TexOffs(40, 32).Grow(0.25f)
            .AddBox(-3f, -2f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Zero, 64f, 64f);
        var rightArm = new ModelPartBuilder().TexOffs(40, 16)
            .AddBox(-3f, -2f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(-5f, 2f, 0f), 64f, 64f)
            .AddChild("right_sleeve", rightSleeve);

        var leftSleeve = new ModelPartBuilder().TexOffs(48, 48).Grow(0.25f)
            .AddBox(-1f, -2f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Zero, 64f, 64f);
        var leftArm = new ModelPartBuilder().TexOffs(32, 48)
            .AddBox(-1f, -2f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(5f, 2f, 0f), 64f, 64f)
            .AddChild("left_sleeve", leftSleeve);

        var rightPants = new ModelPartBuilder().TexOffs(0, 32).Grow(0.25f)
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Zero, 64f, 64f);
        var rightLeg = new ModelPartBuilder().TexOffs(0, 16)
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(-1.9f, 12f, 0f), 64f, 64f)
            .AddChild("right_pants", rightPants);

        var leftPants = new ModelPartBuilder().TexOffs(0, 48).Grow(0.25f)
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Zero, 64f, 64f);
        var leftLeg = new ModelPartBuilder().TexOffs(16, 48)
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f)
            .Build(PartPose.Offset(1.9f, 12f, 0f), 64f, 64f)
            .AddChild("left_pants", leftPants);

        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("head", head)
            .AddChild("body", body)
            .AddChild("right_arm", rightArm)
            .AddChild("left_arm", leftArm)
            .AddChild("right_leg", rightLeg)
            .AddChild("left_leg", leftLeg);
        return root;
    }
}
