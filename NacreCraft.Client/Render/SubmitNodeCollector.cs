using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Render.Block;
using NacreCraft.Client.Render.Rendertype;

namespace NacreCraft.Client.Render;

//SubmitNodeCollector collects render submissions for one frame, maps to
//net.minecraft.client.renderer.SubmitNodeCollector
//NC currently declares only the block-model submission used by BlockModelRenderState; the ordered
//entity/text/particle/gizmo submission set will be added as those renderers become submit-based
public interface SubmitNodeCollector
{
    void SubmitBlockModel(PoseStack poseStack, RenderType renderType, List<BlockStateModelPart> parts,
        int[] tints, int lightCoords, int overlayCoords, int outlineColor);
}
