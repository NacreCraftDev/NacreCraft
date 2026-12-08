using System.Numerics;
using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Render.Model;
using NacreCraft.Client.Render.Model.Geometry;

namespace NacreCraft.Client.Render.Block;

//BlockQuadOutput receives a model quad placed at a block-local position, maps to vanilla net.minecraft.client.renderer.block.BlockQuadOutput
public interface BlockQuadOutput
{
    void Put(float x, float y, float z, BakedQuad quad, QuadInstance instance);
}

