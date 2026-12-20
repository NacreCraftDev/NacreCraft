using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Render.Entity.State;

namespace NacreCraft.Client.Model;

//EndermiteModel endermite model, maps to vanilla net.minecraft.client.model.monster.endermite.EndermiteModel
//Four body segments animated with a small sine wiggle
public sealed class EndermiteModel : EntityModel
{
    private static readonly int[][] BodySizes = { new[] { 4, 3, 2 }, new[] { 6, 4, 5 }, new[] { 3, 3, 1 }, new[] { 1, 2, 1 } };
    private static readonly int[][] BodyTexs = { new[] { 0, 0 }, new[] { 0, 5 }, new[] { 0, 14 }, new[] { 0, 18 } };
    private readonly ModelPart[] _bodyParts = new ModelPart[4];

    public EndermiteModel() : base(CreateRoot())
    {
        for (var i = 0; i < 4; i++) _bodyParts[i] = Root.GetChild(CreateSegmentName(i));
    }

    private static string CreateSegmentName(int i) => "segment" + i;

    public static ModelPart CreateRoot()
    {
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        var placement = -3.5f;
        for (var i = 0; i < 4; i++)
        {
            var size = BodySizes[i];
            var tex = BodyTexs[i];
            root.AddChild(CreateSegmentName(i), new ModelPartBuilder(64f, 32f).TexOffs(tex[0], tex[1])
                .AddBox(size[0] * -0.5f, 0f, size[2] * -0.5f, size[0], size[1], size[2])
                .Build(PartPose.Offset(0f, 24 - size[1], placement), 64f, 32f));
            if (i < 3) placement += (size[2] + BodySizes[i + 1][2]) * 0.5f;
        }
        return root;
    }

    public override void SetupAnim(EntityRenderState state)
    {
        for (var i = 0; i < _bodyParts.Length; i++)
        {
            _bodyParts[i].YRot = MathF.Cos(state.AgeInTicks * 0.9f + i * 0.15f * MathF.PI)
                * MathF.PI * 0.01f * (1 + Math.Abs(i - 2));
            _bodyParts[i].X = MathF.Sin(state.AgeInTicks * 0.9f + i * 0.15f * MathF.PI)
                * MathF.PI * 0.1f * Math.Abs(i - 2);
        }
    }
}
