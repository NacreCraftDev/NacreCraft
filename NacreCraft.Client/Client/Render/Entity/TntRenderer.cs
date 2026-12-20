using System.Numerics;
using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Model;
using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Render.Model;
using NacreCraft.Client.Render.Rendertype;
using NacreCraft.Client.Render.Entity.State;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Registry;

namespace NacreCraft.Client.Render.Entity;

//TntRenderer primed TNT renderer, maps to vanilla net.minecraft.client.renderer.entity.TntRenderer
//Renders the TNT block model with the vanilla translate/rotate chain; fuse swell/white flash metadata is not synced yet
public sealed class TntRenderer : EntityRenderer
{
    private readonly BlockStateModelMapper _mapper;

    public TntRenderer(BlockStateModelMapper mapper) => _mapper = mapper;

    public override EntityModel Model => PlaceholderModel.Instance;

    public override Identifier Texture => RenderTypes.BlockAtlasLocation;

    public override RenderType RenderType(EntityRenderState state) => RenderTypes.ItemCutout(RenderTypes.BlockAtlasLocation);

    public override float ShadowRadius => 0.5f;

    public override void Render(PoseStack poseStack, EntityVertexBuilder builder, EntityRenderState state)
    {
        var model = _mapper.GetModel(Blocks.TNT.DefaultBlockState);
        if (model is null) return;
        poseStack.PushPose();
        //Column-vector vanilla chain reversed for the row-vector PoseStack, with block model 0..16 normalized to 0..1
        poseStack.Scale(1f / 16f, 1f / 16f, 1f / 16f);
        poseStack.Rotate(Quaternion.CreateFromAxisAngle(Vector3.UnitY, 90f * (MathF.PI / 180f)));
        poseStack.Translate(-0.5f, -0.5f, 0.5f);
        poseStack.Rotate(Quaternion.CreateFromAxisAngle(Vector3.UnitY, -90f * (MathF.PI / 180f)));
        poseStack.Translate(0f, 0.5f, 0f);
        var pose = poseStack.Copy();
        var normal = poseStack.Normal();
        foreach (Direction direction in Enum.GetValues<Direction>())
        foreach (var quad in model.GetCullfaceQuads(direction))
            builder.AddQuad(quad, pose, normal, -1, 0, state.LightCoords, state.Position);
        foreach (var quad in model.GetNoCullQuads())
            builder.AddQuad(quad, pose, normal, -1, 0, state.LightCoords, state.Position);
        poseStack.PopPose();
    }

    private sealed class PlaceholderModel : EntityModel
    {
        public static readonly PlaceholderModel Instance = new();

        private PlaceholderModel() : base(new ModelPart(
            new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>())) { }
    }
}
