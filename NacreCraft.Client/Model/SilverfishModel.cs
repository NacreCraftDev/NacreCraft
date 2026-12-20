using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Render.Entity.State;

namespace NacreCraft.Client.Model;

//SilverfishModel silverfish model, maps to vanilla net.minecraft.client.model.monster.silverfish.SilverfishModel
//Seven body segments plus three overlapping body layers with sine wiggle
public sealed class SilverfishModel : EntityModel
{
    private static readonly int[][] BodySizes =
    {
        new[] { 3, 2, 2 }, new[] { 4, 3, 2 }, new[] { 6, 4, 3 }, new[] { 3, 3, 3 },
        new[] { 2, 2, 3 }, new[] { 2, 1, 2 }, new[] { 1, 1, 2 }
    };
    private static readonly int[][] BodyTexs =
    {
        new[] { 0, 0 }, new[] { 0, 4 }, new[] { 0, 9 }, new[] { 0, 16 },
        new[] { 0, 22 }, new[] { 11, 0 }, new[] { 13, 4 }
    };

    private readonly ModelPart[] _bodyParts = new ModelPart[7];
    private readonly ModelPart[] _bodyLayers = new ModelPart[3];

    public SilverfishModel() : base(CreateRoot())
    {
        for (var i = 0; i < 7; i++) _bodyParts[i] = Root.GetChild(GetSegmentName(i));
        for (var i = 0; i < 3; i++) _bodyLayers[i] = Root.GetChild("layer" + i);
    }

    private static string GetSegmentName(int i) => "segment" + i;

    public static ModelPart CreateRoot()
    {
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        var zPlacement = new float[7];
        var placement = -3.5f;
        for (var i = 0; i < 7; i++)
        {
            var size = BodySizes[i];
            var tex = BodyTexs[i];
            root.AddChild(GetSegmentName(i), new ModelPartBuilder(64f, 32f).TexOffs(tex[0], tex[1])
                .AddBox(size[0] * -0.5f, 0f, size[2] * -0.5f, size[0], size[1], size[2])
                .Build(PartPose.Offset(0f, 24 - size[1], placement), 64f, 32f));
            zPlacement[i] = placement;
            if (i < 6) placement += (size[2] + BodySizes[i + 1][2]) * 0.5f;
        }
        root.AddChild("layer0", new ModelPartBuilder(64f, 32f).TexOffs(20, 0)
            .AddBox(-5f, 0f, BodySizes[2][2] * -0.5f, 10f, 8f, BodySizes[2][2])
            .Build(PartPose.Offset(0f, 16f, zPlacement[2]), 64f, 32f));
        root.AddChild("layer1", new ModelPartBuilder(64f, 32f).TexOffs(20, 11)
            .AddBox(-3f, 0f, BodySizes[4][2] * -0.5f, 6f, 4f, BodySizes[4][2])
            .Build(PartPose.Offset(0f, 20f, zPlacement[4]), 64f, 32f));
        root.AddChild("layer2", new ModelPartBuilder(64f, 32f).TexOffs(20, 18)
            .AddBox(-3f, 0f, BodySizes[4][2] * -0.5f, 6f, 5f, BodySizes[1][2])
            .Build(PartPose.Offset(0f, 19f, zPlacement[1]), 64f, 32f));
        return root;
    }

    public override void SetupAnim(EntityRenderState state)
    {
        for (var i = 0; i < _bodyParts.Length; i++)
        {
            _bodyParts[i].YRot = MathF.Cos(state.AgeInTicks * 0.9f + i * 0.15f * MathF.PI)
                * MathF.PI * 0.05f * (1 + Math.Abs(i - 2));
            _bodyParts[i].X = MathF.Sin(state.AgeInTicks * 0.9f + i * 0.15f * MathF.PI)
                * MathF.PI * 0.2f * Math.Abs(i - 2);
        }
        _bodyLayers[0].YRot = _bodyParts[2].YRot;
        _bodyLayers[1].YRot = _bodyParts[4].YRot;
        _bodyLayers[1].X = _bodyParts[4].X;
        _bodyLayers[2].YRot = _bodyParts[1].YRot;
        _bodyLayers[2].X = _bodyParts[1].X;
    }
}
