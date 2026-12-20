using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Model.Geom;

namespace NacreCraft.Client.Model;

//Model renderable model root, maps to vanilla net.minecraft.client.model.Model
//Owns the ModelPart tree and renders it into an EntityVertexBuilder; EntityModel adds entity animation on top
public abstract class Model
{
    protected Model(ModelPart root) => Root = root;

    public ModelPart Root { get; }

    //RenderToBuffer renders the whole part tree with one light/overlay/color tuple
    //worldOffset is added after every part transform, so the entity position never participates in part rotations
    public void RenderToBuffer(PoseStack poseStack, Render.Entity.EntityVertexBuilder builder,
        int lightCoords, int overlayCoords, int color, System.Numerics.Vector3 worldOffset = default,
        System.Numerics.Matrix4x4? worldTransform = null)
        => Root.Render(poseStack, builder, lightCoords, overlayCoords, color, worldOffset,
            worldTransform ?? System.Numerics.Matrix4x4.Identity);
}
