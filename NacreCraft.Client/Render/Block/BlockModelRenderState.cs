using System.Numerics;
using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Render.Rendertype;
using NacreCraft.Util.Random;

namespace NacreCraft.Client.Render.Block;

//BlockModelRenderState the reusable output of BlockModel.Update, maps to
//net.minecraft.client.renderer.block.BlockModelRenderState
//NC keeps the model parts, transform and tint layers; the submit/special-renderer half waits for SubmitNodeCollector
public sealed class BlockModelRenderState
{
    public static readonly int[] EmptyTints = Array.Empty<int>();

    private List<BlockStateModelPart>? _modelParts;
    private Matrix4x4? _transformation;
    private RenderType? _renderType;
    private List<int>? _tintLayers;
    private RandomSource? _randomSource;

    public int BlockLightCoords;

    public List<BlockStateModelPart>? ModelParts => _modelParts;

    public Matrix4x4? Transformation => _transformation;

    public IReadOnlyList<int>? Tints => _tintLayers;

    public void Clear()
    {
        _modelParts = null;
        _transformation = null;
        _renderType = null;
        BlockLightCoords = 0;
        _tintLayers?.Clear();
    }

    public List<int> TintLayers() => _tintLayers ??= new List<int>();

    public List<BlockStateModelPart> SetupModel(Matrix4x4 transformation, bool hasTranslucency)
    {
        _transformation = transformation.IsIdentity ? null : transformation;
        _renderType = hasTranslucency
            ? RenderTypes.EntityTranslucent(RenderTypes.BlockAtlasLocation)
            : RenderTypes.EntityCutout(RenderTypes.BlockAtlasLocation);
        _modelParts ??= new List<BlockStateModelPart>();
        _modelParts.Clear();
        return _modelParts;
    }

    //Submit hands the parts to the collector, applying the optional element transform around the draw
    public void Submit(PoseStack poseStack, NacreCraft.Client.Render.SubmitNodeCollector collector,
        int externalLightCoords, int overlayCoords, int outlineColor)
    {
        SubmitModel(_renderType, poseStack, collector, externalLightCoords, overlayCoords, outlineColor);
    }

    //SubmitOnlyOutline submits the same parts through the block outline render type
    public void SubmitOnlyOutline(PoseStack poseStack, NacreCraft.Client.Render.SubmitNodeCollector collector,
        int lightCoords, int overlayCoords, int outlineColor)
    {
        SubmitModel(RenderTypes.Outline(RenderTypes.BlockAtlasLocation), poseStack, collector,
            lightCoords, overlayCoords, outlineColor);
    }

    //SubmitWithZOffset submits through the forward z-offset render type, used by held/third-person blocks
    public void SubmitWithZOffset(PoseStack poseStack, NacreCraft.Client.Render.SubmitNodeCollector collector,
        int lightCoords, int overlayCoords, int outlineColor)
    {
        SubmitModel(RenderTypes.EntitySolidZOffsetForward(RenderTypes.BlockAtlasLocation), poseStack, collector,
            lightCoords, overlayCoords, outlineColor);
    }

    private void SubmitModel(RenderType? renderType, PoseStack poseStack,
        NacreCraft.Client.Render.SubmitNodeCollector collector, int externalLightCoords,
        int overlayCoords, int outlineColor)
    {
        if (renderType is null || _modelParts is null || _modelParts.Count == 0) return;
        var parts = new List<BlockStateModelPart>(_modelParts);
        var tints = _tintLayers is { Count: > 0 } ? _tintLayers.ToArray() : EmptyTints;
        var lightCoords = Math.Max(externalLightCoords, BlockLightCoords);
        if (_transformation is { } transformation)
        {
            poseStack.PushPose();
            poseStack.MulPose(transformation);
            collector.SubmitBlockModel(poseStack, renderType, parts, tints, lightCoords, overlayCoords, outlineColor);
            poseStack.PopPose();
        }
        else
        {
            collector.SubmitBlockModel(poseStack, renderType, parts, tints, lightCoords, overlayCoords, outlineColor);
        }
    }

    public RandomSource ScratchRandomSource(long seed)
    {
        if (_randomSource is null)
        {
            _randomSource = RandomSource.Create(seed);
        }
        else
        {
            _randomSource.SetSeed(seed);
        }
        return _randomSource;
    }

    public bool IsEmpty() => _modelParts is null;
}
