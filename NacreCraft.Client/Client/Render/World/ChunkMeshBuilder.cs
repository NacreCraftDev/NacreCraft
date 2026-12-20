using NacreCraft.Client.Render.Block;
using NacreCraft.Client.Render.Model;
using NacreCraft.Client.Render.Model.Geometry;
using NacreCraft.Primitives;
using Direction = NacreCraft.Client.Render.Model.Direction;
using NacreCraft.Client.Blaze3d.Systems;
using NacreCraft.Client.Blaze3d.Buffers;
using NacreCraft.Client.Blaze3d.Textures;
using NacreCraft.Client.Blaze3d.Shaders;
using NacreCraft.Client.Blaze3d.Pipeline;
using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Blaze3d.Vulkan;
using NacreCraft.Client.Blaze3d.Platform;
using NacreCraft.Client.Blaze3d.Font;
using NacreCraft.Registry.State;
using NacreCraft.Storage.Chunk;
using NacreCraft.Client.Blaze3d.Resource;
using NacreCraft.Client.Blaze3d.Audio;
using NacreCraft.Client.Blaze3d.Framegraph;
using NacreCraft.Client.Blaze3d.Preprocessor;
using NacreCraft.Client.Blaze3d.Util;
using NacreCraft.Client.Render;
using NacreCraft.Client.Render.Texture;
using NacreCraft.Client.Render.Texture.Atlas;
using NacreCraft.Client.Render.Item;
using NacreCraft.Client.Render.Entity;
using NacreCraft.Client.Render.Entity.State;
using NacreCraft.Client.Render.State.Gui;
using NacreCraft.Client.Gui;
using NacreCraft.Client.Gui.Render;
using NacreCraft.Client.Gui.Render.State;
using NacreCraft.Client.Gui.Render.Pip;
using NacreCraft.Client.Gui.Navigation;
using NacreCraft.Client.Gui.Layouts;
using NacreCraft.Client.Gui.Font;
using NacreCraft.Client.Gui.Font.Providers;
using NacreCraft.Client.Gui.Font.Glyphs;
using NacreCraft.Client.Model;
using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Resources.Metadata.Gui;

namespace NacreCraft.Client.Render.World;

//ChunkMeshBuilder chunk mesh generator, maps to vanilla SectionCompiler
//Iterates the LevelChunkSection's 16鲁 blocks; for non-empty blocks looks up BakedBlockModel and culls faces by cullface + neighbor BlockRenderShape
//cullface quads: if the neighbor is FullBlock, cull that direction's face; no-cull quads are always rendered
//Vertex positions come from BlockModelBaker in 0-16 range, normalized to 0-1 by PoseStack scale(1/16) and kept section-local;
//the shader adds the section origin pushed per draw, so the mesh stays valid wherever the section sits
//originX/Y/Z is the section's world base coordinate, used for light queries; the first version does no cross-section neighbor queries, so out-of-range 0-15 is treated as air and not culled
//Light goes through ChunkLightSampler to fetch the face's outer neighbor block/sky light; when null, FullBright is used for old tests
//face-based shading bakes a fixed shade factor per quad.Direction into Color RGB, aligning with vanilla face picking
//Fluid rendering is not included; FluidRenderer is a separate subsystem to be added later
public sealed class ChunkMeshBuilder
{
    private readonly Func<BlockState, BakedBlockModel?> _modelMapper;
    private readonly ChunkLightSampler? _lightSampler;
    private readonly FluidRenderer? _fluidRenderer;
    private readonly FluidBlockView? _fluidView;

    public ChunkMeshBuilder(BlockStateModelMapper modelMapper, ChunkLightSampler? lightSampler = null,
        FluidRenderer? fluidRenderer = null, FluidBlockView? fluidView = null)
        : this(modelMapper.GetModel, lightSampler, fluidRenderer, fluidView) { }

    //Func constructor for tests to inject a stub mapping, avoiding a ResourceManager dependency
    public ChunkMeshBuilder(Func<BlockState, BakedBlockModel?> modelMapper, ChunkLightSampler? lightSampler = null,
        FluidRenderer? fluidRenderer = null, FluidBlockView? fluidView = null)
    {
        _modelMapper = modelMapper;
        _lightSampler = lightSampler;
        _fluidRenderer = fluidRenderer;
        _fluidView = fluidView;
    }

    //Build iterates the section's 16鲁 blocks to generate mesh data; originX/Y/Z is the section's world base coordinate
    //sectionIndex is the section's slot inside its render region, baked into every vertex so the shader can derive the
    //section offset from the region origin instead of a per-section push constant
    //regionCache=null uses the W7 out-of-bounds-as-air logic for compatibility with old unit tests
    public ChunkBuildBuffers Build(LevelChunkSection section, int originX = 0, int originY = 0, int originZ = 0, int sectionIndex = 0)
        => BuildCore(section, null, originX, originY, originZ, sectionIndex);

    //Build overload taking a RenderRegionCache for cross-section neighbor queries, fixing boundary face culling
    //regionCache.Center must match the SectionPos of the section
    public ChunkBuildBuffers Build(LevelChunkSection section, RenderRegionCache regionCache, int originX, int originY, int originZ, int sectionIndex = 0)
        => BuildCore(section, regionCache, originX, originY, originZ, sectionIndex);

    //BuildBlock bakes a single block's model into the buffers under the given transform, for moving blocks like pistons that re-render each frame
    //The chunk mesh is baked statically; a displacement that changes every frame cannot be baked in, so it goes through a separate dynamic pass
    //A moving block's neighbor relationships change at any time, so faces in all six directions are never culled; light is fetched from the block's own cell
    public void BuildBlock(BlockState state, NacreCraft.Primitives.BlockPos pos, PoseStack pose, ChunkBuildBuffers buffers)
    {
        var model = _modelMapper(state);
        if (model is null) return;
        var instance = new QuadInstance();
        foreach (var layer in model.Layers)
        {
            EmitMovingQuads(buffers, layer, model.GetNoCullQuads(layer), pos, pose, instance);
            foreach (var dir in AllDirections)
                EmitMovingQuads(buffers, layer, model.GetCullfaceQuads(layer, dir), pos, pose, instance);
        }
    }

    //EmitMovingQuads writes a batch of moving block quads; light is fetched from the block's own cell
    private void EmitMovingQuads(ChunkBuildBuffers buffers, RenderLayer layer, IReadOnlyList<BakedQuad> quads,
        NacreCraft.Primitives.BlockPos pos, PoseStack pose, QuadInstance instance)
    {
        if (quads.Count == 0) return;
        for (var i = 0; i < quads.Count; i++)
        {
            var quad = quads[i];
            instance.Color = ApplyFaceShade(-1, quad.Direction);
            instance.LightCoords = _lightSampler is null
                ? LightTexture.FullBrightCoords
                : _lightSampler.GetLightCoords(pos.X, pos.Y, pos.Z, quad.LightEmission);
            buffers.Get(layer, ChunkBuildBuffers.FacingOf(quad.Direction))
                //Moving blocks carry slot 0: their draw pushes the block's own origin as the base
                .EncodeQuad(pose, quad, instance, 0, 0);
        }
    }

    //BuildCore shared compile logic; cross-section face culling when regionCache!=null, otherwise W7 out-of-bounds-as-air
    private ChunkBuildBuffers BuildCore(LevelChunkSection section, RenderRegionCache? regionCache, int originX, int originY, int originZ, int sectionIndex)
    {
        var buffers = new ChunkBuildBuffers();
        var pose = new PoseStack();
        for (var x = 0; x < 16; x++)
        for (var y = 0; y < 16; y++)
        for (var z = 0; z < 16; z++)
        {
            var state = section.GetBlockState(x, y, z);
            if (state.IsAir)
                continue;
            var model = _modelMapper(state);
            if (model is null)
                continue;
            pose.PushPose();
            pose.Scale(1f / 16f, 1f / 16f, 1f / 16f);
            //translate keeps the vertex section-local; the shader adds the region origin plus the section slot offset
            pose.Translate(x, y, z);
            AddBlockQuads(pose, section, regionCache, x, y, z, originX, originY, originZ, model, buffers, sectionIndex);
            //Fluid surfaces are not part of the block model, so they are emitted into the same layer buffers here
            if (_fluidRenderer is not null && _fluidView is not null && !state.FluidState.IsEmpty)
            {
                var worldPos = new BlockPos(originX + x, originY + y, originZ + z);
                _fluidRenderer.Tesselate(_fluidView, worldPos, new BufferQuadOutput(buffers, sectionIndex),
                    state, state.FluidState);
            }
            pose.PopPose();
        }
        return buffers;
    }

    //AddBlockQuads writes the block's BakedBlockModel quads into the buffers by layer + cullface
    private void AddBlockQuads(PoseStack pose, LevelChunkSection section, RenderRegionCache? regionCache,
        int x, int y, int z, int originX, int originY, int originZ, BakedBlockModel model, ChunkBuildBuffers buffers, int sectionIndex)
    {
        var instance = new QuadInstance();
        foreach (var layer in model.Layers)
        {
            //cullface quads: look up the neighbor by direction and cull if FullBlock
            AddCullfaceQuads(pose, section, regionCache, x, y, z, originX, originY, originZ, model, layer, buffers, instance, sectionIndex);
            //no-cull quads: always rendered
            AddNoCullQuads(pose, x, y, z, originX, originY, originZ, model, layer, buffers, instance, sectionIndex);
        }
    }

    //AddCullfaceQuads iterates the 6-direction cullface quads, skipping when the neighbor is FullBlock
    //regionCache!=null queries the neighbor across sections, otherwise W7 out-of-bounds-as-air
    private void AddCullfaceQuads(PoseStack pose, LevelChunkSection section, RenderRegionCache? regionCache,
        int x, int y, int z, int originX, int originY, int originZ,
        BakedBlockModel model, RenderLayer layer, ChunkBuildBuffers buffers, QuadInstance instance, int sectionIndex)
    {
        foreach (var dir in AllDirections)
        {
            var quads = model.GetCullfaceQuads(layer, dir);
            if (quads.Count == 0) continue;
            if (ShouldCullFace(section, regionCache, x, y, z, originX, originY, originZ, dir)) continue;
            var builder = buffers.Get(layer, dir);
            for (var i = 0; i < quads.Count; i++)
            {
                var quad = quads[i];
                instance.Color = ApplyFaceShade(-1, quad.Direction);
                instance.LightCoords = GetLightForFace(x, y, z, originX, originY, originZ, dir, quad.LightEmission);
                builder.EncodeQuad(pose, quad, instance, 0, sectionIndex);
            }
        }
    }

    //AddNoCullQuads writes quads without cullface; always rendered and grouped as unassigned
    private void AddNoCullQuads(PoseStack pose, int x, int y, int z, int originX, int originY, int originZ,
        BakedBlockModel model, RenderLayer layer, ChunkBuildBuffers buffers, QuadInstance instance, int sectionIndex)
    {
        var quads = model.GetNoCullQuads(layer);
        if (quads.Count == 0) return;
        var builder = buffers.Get(layer, ChunkBuildBuffers.UnassignedFacing);
        for (var i = 0; i < quads.Count; i++)
        {
            var quad = quads[i];
            instance.Color = ApplyFaceShade(-1, quad.Direction);
            instance.LightCoords = GetLightForFace(x, y, z, originX, originY, originZ, quad.Direction, quad.LightEmission);
            builder.EncodeQuad(pose, quad, instance, 0, sectionIndex);
        }
    }

    //ShouldCullFace decides whether the current block's face in a direction is occluded by a neighbor and should be culled
    //regionCache!=null queries the neighbor's world coordinates across sections, otherwise W7 out-of-bounds-as-air (not culled)
    //Cull when the neighbor's BlockRenderShape==FullBlock; Custom/Empty are not culled
    private static bool ShouldCullFace(LevelChunkSection section, RenderRegionCache? regionCache,
        int x, int y, int z, int originX, int originY, int originZ, Direction dir)
    {
        if (regionCache is not null)
            return regionCache.ShouldCullFace(originX + x, originY + y, originZ + z, dir);
        var offset = dir.UnitVector();
        var nx = x + (int)offset.X;
        var ny = y + (int)offset.Y;
        var nz = z + (int)offset.Z;
        if ((uint)nx >= 16 || (uint)ny >= 16 || (uint)nz >= 16)
            return false;
        var neighbor = section.GetBlockState(nx, ny, nz);
        return neighbor.Owner.SolidRender(neighbor);
    }

    //GetLightForFace gets the packed light coords at the face's outer neighbor position
    //When _lightSampler is null, returns FullBright for unit tests without a lighting environment
    private int GetLightForFace(int x, int y, int z, int originX, int originY, int originZ,
        Direction dir, int lightEmission)
    {
        if (_lightSampler is null) return LightTexture.FullBrightCoords;
        var offset = dir.UnitVector();
        var neighborX = originX + x + (int)offset.X;
        var neighborY = originY + y + (int)offset.Y;
        var neighborZ = originZ + z + (int)offset.Z;
        return _lightSampler.GetLightCoords(neighborX, neighborY, neighborZ, lightEmission);
    }

    //ApplyFaceShade bakes the face shade factor into Color's RGB segment, preserving Alpha
    //Vanilla tiers by axis: Y axis Up=1.0/Down=0.5, Z axis North/South=0.8, X axis East/West=0.6
    private static int ApplyFaceShade(int color, Direction dir)
    {
        var shade = FaceShade(dir);
        if (shade >= 1.0f) return color;
        var a = (color >> 24) & 0xFF;
        var r = (int)(((color >> 16) & 0xFF) * shade);
        var g = (int)(((color >> 8) & 0xFF) * shade);
        var b = (int)((color & 0xFF) * shade);
        return (a << 24) | (r << 16) | (g << 8) | b;
    }

    private static float FaceShade(Direction dir) => dir switch
    {
        Direction.Down => 0.5f,
        Direction.Up => 1.0f,
        Direction.North => 0.8f,
        Direction.South => 0.8f,
        Direction.West => 0.6f,
        Direction.East => 0.6f,
        _ => 1.0f
    };

    //BufferQuadOutput writes FluidRenderer quads into the same layer buffers as block models
    private sealed class BufferQuadOutput(ChunkBuildBuffers buffers, int sectionIndex) : BlockQuadOutput
    {
        public void Put(float x, float y, float z, BakedQuad quad, QuadInstance instance)
        {
            var pose = new PoseStack();
            pose.Scale(1f / 16f, 1f / 16f, 1f / 16f);
            pose.Translate(x, y, z);
            var layer = RenderLayerExtensions.FromSectionLayer(quad.Material.Layer);
            var builder = buffers.Get(layer, ChunkBuildBuffers.FacingOf(quad.Direction));
            builder.EncodeQuad(pose, quad, instance, 0, sectionIndex);
        }
    }

    private static readonly Direction[] AllDirections =
    {
        Direction.Down, Direction.Up, Direction.North,
        Direction.South, Direction.West, Direction.East
    };
}

