using System.Numerics;
using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Model;
using NacreCraft.Client.Render.Entity.State;

namespace NacreCraft.Client.Render.Entity;

//LivingEntityRenderer base for animated living models, maps to vanilla net.minecraft.client.renderer.entity.LivingEntityRenderer
//Applies the vanilla body rotation, the model-space axis flip and the 1.501 block model offset before rendering the part tree
public abstract class LivingEntityRenderer : EntityRenderer
{
    private const float DegreesToRadians = MathF.PI / 180f;

    public override void Render(PoseStack poseStack, EntityVertexBuilder builder, EntityRenderState state)
    {
        poseStack.PushPose();
        RenderModel(poseStack, builder, state, GetModel(state));
        poseStack.PopPose();
    }

    //GetModel selects the adult or baby baked layer; renderers with dedicated baby models override this
    protected virtual EntityModel GetModel(EntityRenderState state) => Model;

    //HasBabyModel whether GetModel already supplies a correctly proportioned baby layer (no extra 0.5 scale)
    protected virtual bool HasBabyModel => false;

    //ModelScale renderer-specific uniform scale (husk 1.0625, wither skeleton 1.2, cave spider 0.7)
    protected virtual float ModelScale => 1f;

    //GetModelScale per-state override for renderers whose adult/baby layers differ in scale (polar bear 1.2 adult)
    protected virtual float GetModelScale(EntityRenderState state) => ModelScale;

    //BuildLivingTransform builds the shared living-entity transform applied after the whole model tree
    protected virtual Matrix4x4 BuildLivingTransform(EntityRenderState state)
    {
        //Build the living transform separately and apply it after the whole part tree. The part tree must compose in
        //model space first; nesting the living scale/rotation above part pivots would transform pivots in world space.
        var living = new PoseStack();
        living.Translate(0f, -1.501f, 0f);
        living.Scale(-1f, -1f, 1f);
        var bodyRot = state.YBodyRot;
        living.Rotate(Quaternion.CreateFromAxisAngle(Vector3.UnitY, (180f - bodyRot) * DegreesToRadians));
        var scale = GetModelScale(state);
        if (state.IsBaby && !HasBabyModel) scale *= 0.5f;
        living.Scale(scale, scale, scale);
        return living.Copy();
    }

    //RenderModel animates and writes one model using the shared living transform; layered renderers reuse it
    protected void RenderModel(PoseStack poseStack, EntityVertexBuilder builder, EntityRenderState state,
        EntityModel model, int color = -1)
    {
        model.SetupAnim(state);
        model.RenderToBuffer(poseStack, builder, state.LightCoords, 0, color, state.Position, BuildLivingTransform(state));
    }
}

//MobRenderer mob renderer base, maps to vanilla net.minecraft.client.renderer.entity.MobRenderer
//The model is supplied by the concrete renderer; the shared living transform handles orientation and scale
public abstract class MobRenderer : LivingEntityRenderer
{
    private readonly float _shadowRadius;

    protected MobRenderer(EntityModel model, float shadowRadius = 0f)
    {
        Model = model;
        _shadowRadius = shadowRadius;
    }

    public override EntityModel Model { get; }

    //ShadowRadius matching vanilla MobRenderer/LivingEntityRenderer shadow radius argument
    public override float ShadowRadius => _shadowRadius;

    //EntityTexture resolves a path under textures/entity in the default namespace
    //TextureManager ids are relative to textures/ and omit .png, so the prefix/suffix are added by TextureContents.Load
    protected static NacreCraft.Registry.Identifier EntityTexture(string path)
    {
        if (path.StartsWith("textures/", StringComparison.Ordinal)) path = path["textures/".Length..];
        if (path.EndsWith(".png", StringComparison.Ordinal)) path = path[..^4];
        if (!path.StartsWith("entity/", StringComparison.Ordinal)) path = "entity/" + path;
        return NacreCraft.Registry.Identifier.WithDefaultNamespace(path);
    }

    //EntityTexture normalizes a full resource texture path from variant metadata to a TextureManager logical id
    protected static NacreCraft.Registry.Identifier EntityTexture(NacreCraft.Registry.Identifier texturePath)
    {
        var path = texturePath.Path;
        if (path.StartsWith("textures/", StringComparison.Ordinal)) path = path["textures/".Length..];
        if (path.EndsWith(".png", StringComparison.Ordinal)) path = path[..^4];
        return NacreCraft.Registry.Identifier.FromNamespaceAndPath(texturePath.Namespace, path);
    }
}
