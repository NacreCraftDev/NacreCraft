using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Render.Entity.State;

namespace NacreCraft.Client.Model;

//SquidModel squid model, maps to vanilla net.minecraft.client.model.animal.squid.SquidModel
//12x16x12 body with eight tentacles arranged radially on a 64x32 skin
public class SquidModel : EntityModel
{
    private readonly ModelPart[] _tentacles = new ModelPart[8];

    public SquidModel() : base(CreateRoot())
    {
        for (var i = 0; i < 8; i++) _tentacles[i] = Root.GetChild(CreateTentacleName(i));
    }

    protected SquidModel(ModelPart root) : base(root)
    {
        for (var i = 0; i < 8; i++) _tentacles[i] = root.GetChild(CreateTentacleName(i));
    }

    protected static string CreateTentacleName(int i) => "tentacle" + i;

    public static ModelPart CreateRoot()
    {
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("body", new ModelPartBuilder(64f, 32f).TexOffs(0, 0).Grow(0.02f)
            .AddBox(-6f, -8f, -6f, 12f, 16f, 12f)
            .Build(PartPose.Offset(0f, 8f, 0f), 64f, 32f));
        var tentacle = new ModelPartBuilder(64f, 32f).TexOffs(48, 0)
            .AddBox(-1f, 0f, -1f, 2f, 18f, 2f);
        for (var i = 0; i < 8; i++)
        {
            var angle = i * MathF.PI * 2f / 8f;
            var x = MathF.Cos(angle) * 5f;
            var z = MathF.Sin(angle) * 5f;
            var yRot = i * MathF.PI * -2f / 8f + MathF.PI / 2f;
            root.AddChild(CreateTentacleName(i),
                tentacle.Build(PartPose.OffsetAndRotation(x, 15f, z, 0f, yRot, 0f), 64f, 32f));
        }
        return root;
    }

    public override void SetupAnim(EntityRenderState state)
    {
        var tentacleAngle = MathF.Sin(state.AgeInTicks * 0.2f) * 0.2f + state.WalkAnimationSpeed * 0.3f;
        foreach (var tentacle in _tentacles) tentacle.XRot = tentacleAngle;
    }
}

//BabySquidModel baby squid model, maps to vanilla net.minecraft.client.model.animal.squid.BabySquidModel
public sealed class BabySquidModel : SquidModel
{
    public BabySquidModel() : base(CreateBabyRoot()) { }

    public static ModelPart CreateBabyRoot()
    {
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        root.AddChild("body", new ModelPartBuilder(32f, 32f).TexOffs(0, 0)
            .AddBox(-4f, -5f, -4f, 8f, 10f, 8f)
            .Build(PartPose.Offset(0f, 13f, 0f), 32f, 32f));
        var tentacle = new ModelPartBuilder(32f, 32f).TexOffs(0, 18)
            .AddBox(-1f, -0.5f, -1f, 2f, 6f, 2f);
        for (var i = 0; i < 8; i++)
        {
            var angle = i * MathF.PI * 2f / 8f;
            var x = MathF.Cos(angle) * 3f;
            var z = MathF.Sin(angle) * 3f;
            var yRot = i * MathF.PI * -2f / 8f + MathF.PI / 2f;
            root.AddChild(CreateTentacleName(i),
                tentacle.Build(PartPose.OffsetAndRotation(x, 18.5f, z, 0f, yRot, 0f), 32f, 32f));
        }
        return root;
    }
}
