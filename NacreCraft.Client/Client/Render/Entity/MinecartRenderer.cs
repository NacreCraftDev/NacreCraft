using System.Numerics;
using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Model;
using NacreCraft.Client.Render.Model;
using NacreCraft.Client.Render.Rendertype;
using NacreCraft.Client.Render.Entity.State;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Registry;
using NacreCraft.Registry.State;

namespace NacreCraft.Client.Render.Entity;

//MinecartRenderer minecart renderer, maps to vanilla AbstractMinecartRenderer/MinecartRenderer
//Renders the cart shell and an optional display block (chest/furnace/tnt/command block) using the vanilla transforms
public sealed class MinecartRenderer : EntityRenderer
{
    private const float DegreesToRadians = MathF.PI / 180f;
    private readonly BlockStateModelMapper? _mapper;
    private readonly BlockState? _displayBlock;
    private readonly float _displayOffset;
    private readonly EntityModel _model = new MinecartModel();

    public MinecartRenderer(BlockStateModelMapper mapper, BlockState? displayBlock = null, float displayOffset = 6f)
    {
        _mapper = mapper;
        _displayBlock = displayBlock;
        _displayOffset = displayOffset;
    }

    public override EntityModel Model => _model;

    public override Identifier Texture => Identifier.WithDefaultNamespace("entity/minecart/minecart");

    public override float ShadowRadius => 0.7f;

    public override void Render(PoseStack poseStack, EntityVertexBuilder builder, EntityRenderState state)
    {
        var yaw = state.YBodyRot;
        var pitch = state.XRot;
        //Display block is drawn before the final axis flip, scaled 0.75 and raised by its display offset
        if (_displayBlock is { } blockState && _mapper?.GetModel(blockState) is { } blockModel)
        {
            //Block display quads sample the block atlas, unlike the cart shell skin
            builder.UseRenderType(RenderTypes.ItemCutout(RenderTypes.BlockAtlasLocation));
            poseStack.PushPose();
            //NC block model coordinates are 0..16; normalize before the vanilla display transform
            poseStack.Scale(1f / 16f, 1f / 16f, 1f / 16f);
            poseStack.Rotate(Quaternion.CreateFromAxisAngle(Vector3.UnitY, 90f * DegreesToRadians));
            poseStack.Translate(-0.5f, (_displayOffset - 8f) / 16f, 0.5f);
            poseStack.Scale(0.75f, 0.75f, 0.75f);
            poseStack.Rotate(Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -pitch * DegreesToRadians));
            poseStack.Rotate(Quaternion.CreateFromAxisAngle(Vector3.UnitY, (180f - yaw) * DegreesToRadians));
            poseStack.Translate(0f, 0.375f, 0f);
            var pose = poseStack.Copy();
            var normal = poseStack.Normal();
            foreach (Direction direction in Enum.GetValues<Direction>())
            foreach (var quad in blockModel.GetCullfaceQuads(direction))
                builder.AddQuad(quad, pose, normal, -1, 0, state.LightCoords, state.Position);
            foreach (var quad in blockModel.GetNoCullQuads())
                builder.AddQuad(quad, pose, normal, -1, 0, state.LightCoords, state.Position);
            poseStack.PopPose();
        }

        builder.UseRenderType(RenderType(state));
        poseStack.PushPose();
        poseStack.Scale(-1f, -1f, 1f);
        poseStack.Rotate(Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -pitch * DegreesToRadians));
        poseStack.Rotate(Quaternion.CreateFromAxisAngle(Vector3.UnitY, (180f - yaw) * DegreesToRadians));
        poseStack.Translate(0f, 0.375f, 0f);
        _model.SetupAnim(state);
        _model.RenderToBuffer(poseStack, builder, state.LightCoords, 0, -1, state.Position);
        poseStack.PopPose();
    }
}
