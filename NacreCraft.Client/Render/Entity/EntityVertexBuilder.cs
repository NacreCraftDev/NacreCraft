using System.Numerics;
using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Render.Model;
using NacreCraft.Client.Render.Model.Geometry;
using NacreCraft.Client.Render.Rendertype;

namespace NacreCraft.Client.Render.Entity;

//EntityVertexBuilder writes entity quads into the active RenderType vertex consumer
//ModelPart compiles models through AddQuad; the dispatcher selects the initial consumer and a renderer may switch
//render types mid-entity (sheep wool / layered skins) through the shared MultiBufferSource
public sealed class EntityVertexBuilder
{
    private VertexConsumer? _target;
    private MultiBufferSource.BufferSource? _buffers;
    private Vector3 _min = new(float.MaxValue);
    private Vector3 _max = new(float.MinValue);
    public Vector3 Min => _min;
    public Vector3 Max => _max;

    //VertexCount vertices written since BeginEntity
    public int VertexCount { get; private set; }

    //Bind attaches the shared buffer source so renderers can switch RenderType mid-entity
    public void Bind(MultiBufferSource.BufferSource buffers) => _buffers = buffers;

    //BeginEntity starts one entity's vertex accumulation and clears the bounds
    public void BeginEntity()
    {
        _target = null;
        VertexCount = 0;
        _min = new Vector3(float.MaxValue);
        _max = new Vector3(float.MinValue);
    }

    //Begin points the builder at the consumer of one batch's render type
    public void Begin(VertexConsumer target)
    {
        _target = target;
        VertexCount = 0;
        _min = new Vector3(float.MaxValue);
        _max = new Vector3(float.MinValue);
    }

    //UseRenderType selects a render type's consumer without resetting the entity vertex count
    public void UseRenderType(RenderType renderType)
    {
        if (_buffers is null)
            throw new InvalidOperationException("EntityVertexBuilder.Bind must be called before switching render types");
        _target = _buffers.GetBuffer(renderType);
    }

    //Clear detaches the consumer so a late write fails loudly instead of going to the previous entity
    public void Clear()
    {
        _target = null;
        VertexCount = 0;
    }

    //AddVertex writes one vertex with packed color/overlay/light, returning its index within this batch
    public int AddVertex(Vector3 pos, int color, float u, float v, int overlay, int light, Vector3 normal)
    {
        var target = _target ?? throw new InvalidOperationException("EntityVertexBuilder.Begin must be called before writing vertices");
        _min = Vector3.Min(_min, pos);
        _max = Vector3.Max(_max, pos);
        target.SetColor(color);
        target.SetUv(u, v);
        target.SetOverlay(overlay);
        target.SetLight(light);
        target.SetNormal(normal.X, normal.Y, normal.Z);
        target.AddVertex(pos.X, pos.Y, pos.Z);
        return VertexCount++;
    }

    //AddQuad writes four vertices; the staged buffer generates the quad indices on upload
    public void AddQuad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3,
        int color, float u0, float v0, float u1, float v1,
        int overlay, int light, Vector3 normal)
    {
        AddVertex(p0, color, u0, v0, overlay, light, normal);
        AddVertex(p1, color, u1, v0, overlay, light, normal);
        AddVertex(p2, color, u1, v1, overlay, light, normal);
        AddVertex(p3, color, u0, v1, overlay, light, normal);
    }

    //AddLine writes one line segment for line render types such as the guardian beam
    public void AddLine(Vector3 from, Vector3 to, int color, float width)
    {
        var target = _target ?? throw new InvalidOperationException("EntityVertexBuilder.Begin must be called before writing vertices");
        var normal = to - from;
        target.SetColor(color);
        target.SetNormal(normal.X, normal.Y, normal.Z);
        target.SetLineWidth(width);
        target.AddVertex(from.X, from.Y, from.Z);
        target.SetColor(color);
        target.SetNormal(normal.X, normal.Y, normal.Z);
        target.SetLineWidth(width);
        target.AddVertex(to.X, to.Y, to.Z);
        VertexCount += 2;
    }

    //AddQuad writes a baked model quad with per-vertex UVs
    public void AddQuad(in BakedQuad quad, Matrix4x4 pose, Matrix4x4 normalMatrix,
        int color, int overlay, int light, Vector3 worldOffset = default)
    {
        var normal = Vector3.TransformNormal(quad.Direction.UnitVector(), normalMatrix);
        AddVertex(Vector3.Transform(quad.P0, pose) + worldOffset, color, quad.Uv0.X, quad.Uv0.Y, overlay, light, normal);
        AddVertex(Vector3.Transform(quad.P1, pose) + worldOffset, color, quad.Uv1.X, quad.Uv1.Y, overlay, light, normal);
        AddVertex(Vector3.Transform(quad.P2, pose) + worldOffset, color, quad.Uv2.X, quad.Uv2.Y, overlay, light, normal);
        AddVertex(Vector3.Transform(quad.P3, pose) + worldOffset, color, quad.Uv3.X, quad.Uv3.Y, overlay, light, normal);
    }
}

