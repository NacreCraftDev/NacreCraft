using System.Numerics;
using NacreCraft.Client.Blaze3d.Systems;
using NacreCraft.Client.Blaze3d.Buffers;
using NacreCraft.Client.Blaze3d.Textures;
using NacreCraft.Client.Blaze3d.Shaders;
using NacreCraft.Client.Blaze3d.Pipeline;
using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Blaze3d.Vulkan;
using NacreCraft.Client.Blaze3d.Platform;
using NacreCraft.Client.Blaze3d.Font;
using NacreCraft.Client.Blaze3d.Resource;
using NacreCraft.Client.Blaze3d.Audio;
using NacreCraft.Client.Blaze3d.Framegraph;
using NacreCraft.Client.Blaze3d.Preprocessor;
using NacreCraft.Client.Blaze3d.Util;
using NacreCraft.Client.Render;
using NacreCraft.Client.Render.Model;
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

namespace NacreCraft.Client.Model.Geom;

//ModelPart model part, maps to vanilla net.minecraft.client.model.geom.ModelPart
//The entity model is a tree of ModelParts; each node holds a Cube list + a child Map
//render walks the tree: pushPose→translateAndRotate→compile cubes→recurse children→popPose
//Coordinate unit 1/16 block, cube side 16, matching the vanilla model space
public sealed class ModelPart
{
    //x/y/z part position in model space 1/16 units; translateAndRotate divides by 16
    public float X;
    public float Y;
    public float Z;
    //xRot/yRot/zRot part rotation in radians, ZYX order, maps to vanilla rotationZYX
    public float XRot;
    public float YRot;
    public float ZRot;
    //skipDraw when true skips compiling its own cubes but children still render, maps to vanilla
    public bool SkipDraw;
    //xScale/yScale/zScale part scale, maps to vanilla
    public float XScale = 1f;
    public float YScale = 1f;
    public float ZScale = 1f;
    //visible when false skips the whole subtree, maps to vanilla
    public bool Visible = true;

    private readonly List<Cube> _cubes;
    private readonly Dictionary<string, ModelPart> _children;

    //Cubes read-only cube list; used by model data dumps and diagnostics
    public IReadOnlyList<Cube> Cubes => _cubes;
    //Children read-only child map; used by model data dumps and diagnostics
    public IReadOnlyDictionary<string, ModelPart> Children => _children;

    public ModelPart(List<Cube> cubes, Dictionary<string, ModelPart> children)
        : this(PartPose.Zero, cubes, children)
    {
    }

    //ModelPart from a rest pose bakes the pose into the mutable fields setAnim writes
    public ModelPart(PartPose pose, List<Cube> cubes, Dictionary<string, ModelPart> children)
    {
        X = pose.Translation.X;
        Y = pose.Translation.Y;
        Z = pose.Translation.Z;
        XRot = pose.Rotation.X;
        YRot = pose.Rotation.Y;
        ZRot = pose.Rotation.Z;
        XScale = pose.Scale.X;
        YScale = pose.Scale.Y;
        ZScale = pose.Scale.Z;
        _cubes = cubes;
        _children = children;
    }

    //HasChild whether a child with the given name exists
    public bool HasChild(string name) => _children.ContainsKey(name);
    //GetChild gets the child with the given name and throws if absent, maps to vanilla
    public ModelPart GetChild(string name) => _children.TryGetValue(name, out var c)
        ? c : throw new KeyNotFoundException($"ModelPart child node not found {name}");

    //AddChild attaches a named child; builders compose the tree bottom-up with this
    public ModelPart AddChild(string name, ModelPart child)
    {
        _children[name] = child;
        return this;
    }

    //OffsetPos adds an animated position offset, maps to vanilla offsetPos
    public void OffsetPos(Vector3 offset)
    {
        X += offset.X;
        Y += offset.Y;
        Z += offset.Z;
    }

    //OffsetRotation adds an animated rotation offset, maps to vanilla offsetRotation
    public void OffsetRotation(Vector3 offset)
    {
        XRot += offset.X;
        YRot += offset.Y;
        ZRot += offset.Z;
    }

    //OffsetScale adds an animated scale offset, maps to vanilla offsetScale
    public void OffsetScale(Vector3 offset)
    {
        XScale += offset.X;
        YScale += offset.Y;
        ZScale += offset.Z;
    }

    //CreatePartLookup maps bone names to parts so an animation can be baked, maps to vanilla createPartLookup
    public Func<string, ModelPart?> CreatePartLookup()
    {
        var parts = new Dictionary<string, ModelPart> { ["root"] = this };
        AddAllChildren(parts);
        return name => parts.GetValueOrDefault(name);
    }

    //AddAllChildren registers direct children first and then recurses, first name wins like vanilla putIfAbsent
    private void AddAllChildren(Dictionary<string, ModelPart> output)
    {
        foreach (var (name, part) in _children) output.TryAdd(name, part);
        foreach (var part in _children.Values) part.AddAllChildren(output);
    }

    //Render renders this part and its subtree
    //poseStack transform stack builder vertex output lightCoords light coordinates overlayCoords overlay coordinates color color multiplier
    public void Render(PoseStack poseStack, EntityVertexBuilder builder, int lightCoords, int overlayCoords,
        int color, Vector3 worldOffset, Matrix4x4 worldTransform)
    {
        if (!Visible) return;
        if (_cubes.Count == 0 && _children.Count == 0) return;
        poseStack.PushPose();
        TranslateAndRotate(poseStack);
        if (!SkipDraw) Compile(poseStack.Copy(), builder, lightCoords, overlayCoords, color, worldOffset, worldTransform);
        foreach (var child in _children.Values)
            child.Render(poseStack, builder, lightCoords, overlayCoords, color, worldOffset, worldTransform);
        poseStack.PopPose();
    }

    //TranslateAndRotate translates+rotates+scales the top of the stack
    //Position divided by 16 to block units, rotation in ZYX order, maps to vanilla rotationZYX
    public void TranslateAndRotate(PoseStack poseStack)
    {
        //Row-vector order: a part rotates/scales around its pivot first and translates to the pivot last,
        //otherwise the translation would be rotated by the part's own rotation (the quadruped body would fly off)
        if (XScale != 1f || YScale != 1f || ZScale != 1f)
            poseStack.Scale(XScale, YScale, ZScale);
        if (XRot != 0f || YRot != 0f || ZRot != 0f)
        {
            //Vanilla mulPose right-multiplies Rz*Ry*Rx, applying X then Y then Z
            //CreateFromYawPitchRoll composes as Ry*Rx*Rz, whose order does not match, so Rz*Ry*Rx is built manually
            var rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, ZRot)
                * Quaternion.CreateFromAxisAngle(Vector3.UnitY, YRot)
                * Quaternion.CreateFromAxisAngle(Vector3.UnitX, XRot);
            poseStack.Rotate(rotation);
        }
        poseStack.Translate(X / 16f, Y / 16f, Z / 16f);
    }

    //Compile compiles this part's Cube list, generating vertices into the builder
    //pose the model matrix transforms vertex positions normalMatrix the normal matrix transforms normals
    private void Compile(Matrix4x4 pose, EntityVertexBuilder builder, int lightCoords,
        int overlayCoords, int color, Vector3 worldOffset, Matrix4x4 worldTransform)
    {
        //The model part tree composes in model space; the living/entity transform is applied afterwards,
        //otherwise part pivots appended after it would be rotated/scaled in world space
        var fullPose = pose * worldTransform;
        var fullNormal = Matrix4x4.Invert(fullPose, out var inverse)
            ? Matrix4x4.Transpose(inverse)
            : Matrix4x4.Identity;
        foreach (var cube in _cubes)
            cube.Compile(fullPose, fullNormal, builder, lightCoords, overlayCoords, color, worldOffset);
    }

    //Cube model cube, maps to vanilla ModelPart.Cube
    public sealed class Cube
    {
        private readonly Polygon[] _polygons;

        //Raw bounds before grow/mirror, matching vanilla ModelPart.Cube diagnostic fields
        public float MinX { get; }
        public float MinY { get; }
        public float MinZ { get; }
        public float MaxX { get; }
        public float MaxY { get; }
        public float MaxZ { get; }
        public Polygon[] Polygons => _polygons;

        public Cube(Polygon[] polygons) => _polygons = polygons;

        //Cube builds the six (or visible) box faces with vanilla box-UV unwrapping
        //xTexOffs/yTexOffs are pixel offsets into a textureWidth x textureHeight skin; grow expands every side
        public Cube(int xTexOffs, int yTexOffs, float minX, float minY, float minZ,
            float width, float height, float depth, float growX, float growY, float growZ,
            bool mirror, float textureWidth, float textureHeight,
            IReadOnlyCollection<Direction> visibleFaces, float uvScaleU = 1f, float uvScaleV = 1f)
        {
            MinX = minX;
            MinY = minY;
            MinZ = minZ;
            MaxX = minX + width;
            MaxY = minY + height;
            MaxZ = minZ + depth;
            var maxX = minX + width;
            var maxY = minY + height;
            var maxZ = minZ + depth;
            minX -= growX;
            minY -= growY;
            minZ -= growZ;
            maxX += growX;
            maxY += growY;
            maxZ += growZ;
            if (mirror)
            {
                (minX, maxX) = (maxX, minX);
            }

            var t0 = new Vertex(minX, minY, minZ, 0f, 0f);
            var t1 = new Vertex(maxX, minY, minZ, 0f, 8f);
            var t2 = new Vertex(maxX, maxY, minZ, 8f, 8f);
            var t3 = new Vertex(minX, maxY, minZ, 8f, 0f);
            var l0 = new Vertex(minX, minY, maxZ, 0f, 0f);
            var l1 = new Vertex(maxX, minY, maxZ, 0f, 8f);
            var l2 = new Vertex(maxX, maxY, maxZ, 8f, 8f);
            var l3 = new Vertex(minX, maxY, maxZ, 8f, 0f);

            var u0 = xTexOffs;
            var u1 = xTexOffs + depth / uvScaleU;
            var u2 = u1 + width / uvScaleU;
            var u22 = u2 + width / uvScaleU;
            var u3 = u2 + depth / uvScaleU;
            var u4 = u3 + width / uvScaleU;
            var v0 = yTexOffs;
            var v1 = yTexOffs + depth / uvScaleV;
            var v2 = v1 + height / uvScaleV;

            var polygons = new List<Polygon>(6);
            if (visibleFaces.Contains(Direction.Down))
                polygons.Add(new Polygon(new[] { l1, l0, t0, t1 }, u1, v0, u2, v1,
                    textureWidth, textureHeight, mirror, Direction.Down));
            if (visibleFaces.Contains(Direction.Up))
                polygons.Add(new Polygon(new[] { t2, t3, l3, l2 }, u2, v1, u22, v0,
                    textureWidth, textureHeight, mirror, Direction.Up));
            if (visibleFaces.Contains(Direction.West))
                polygons.Add(new Polygon(new[] { t0, l0, l3, t3 }, u0, v1, u1, v2,
                    textureWidth, textureHeight, mirror, Direction.West));
            if (visibleFaces.Contains(Direction.North))
                polygons.Add(new Polygon(new[] { t1, t0, t3, t2 }, u1, v1, u2, v2,
                    textureWidth, textureHeight, mirror, Direction.North));
            if (visibleFaces.Contains(Direction.East))
                polygons.Add(new Polygon(new[] { l1, t1, t2, l2 }, u2, v1, u3, v2,
                    textureWidth, textureHeight, mirror, Direction.East));
            if (visibleFaces.Contains(Direction.South))
                polygons.Add(new Polygon(new[] { l0, l1, l2, l3 }, u3, v1, u4, v2,
                    textureWidth, textureHeight, mirror, Direction.South));
            _polygons = polygons.ToArray();
        }

        //Compile compiles all the cube's face vertices into the builder
        public void Compile(Matrix4x4 pose, Matrix4x4 normalMatrix, EntityVertexBuilder builder,
            int lightCoords, int overlayCoords, int color, Vector3 worldOffset = default)
        {
            foreach (var polygon in _polygons)
            {
                var v = polygon.Vertices;
                var p0 = Vector3.Transform(v[0].Position, pose) + worldOffset;
                var p1 = Vector3.Transform(v[1].Position, pose) + worldOffset;
                var p2 = Vector3.Transform(v[2].Position, pose) + worldOffset;
                var p3 = Vector3.Transform(v[3].Position, pose) + worldOffset;
                var normal = Vector3.TransformNormal(polygon.Normal, normalMatrix);
                //p0 and p2 are the diagonal corners of the unwrapped rectangle, which is what AddQuad expects
                builder.AddQuad(p0, p1, p2, p3, color,
                    v[0].U, v[0].V, v[2].U, v[2].V,
                    overlayCoords, lightCoords, normal);
            }
        }
    }

    //Polygon model face 4 vertices plus its outward normal, maps to vanilla ModelPart.Polygon
    public sealed class Polygon
    {
        public Polygon(Vertex[] vertices, float u0, float v0, float u1, float v1,
            float textureWidth, float textureHeight, bool mirror, Direction facing)
        {
            Normal = (mirror && facing.Axis() == DirectionAxis.X ? MirrorFacing(facing) : facing).UnitVector();
            var us = 0f / textureWidth;
            var vs = 0f / textureHeight;
            vertices[0] = vertices[0].Remap(u1 / textureWidth - us, v0 / textureHeight + vs);
            vertices[1] = vertices[1].Remap(u0 / textureWidth + us, v0 / textureHeight + vs);
            vertices[2] = vertices[2].Remap(u0 / textureWidth + us, v1 / textureHeight - vs);
            vertices[3] = vertices[3].Remap(u1 / textureWidth - us, v1 / textureHeight - vs);
            if (mirror)
            {
                for (var i = 0; i < vertices.Length / 2; i++)
                    (vertices[i], vertices[vertices.Length - 1 - i]) = (vertices[vertices.Length - 1 - i], vertices[i]);
            }
            Vertices = vertices;
        }

        public Polygon(Vertex[] vertices, Vector3 normal)
        {
            Vertices = vertices;
            Normal = normal;
        }

        public Vertex[] Vertices { get; }
        public Vector3 Normal { get; }

        private static Direction MirrorFacing(Direction facing)
            => facing is Direction.West ? Direction.East : facing is Direction.East ? Direction.West : facing;
    }

    //Vertex model vertex; coordinates stay in 1/16 model units and are converted when compiled
    public readonly record struct Vertex(float X, float Y, float Z, float U, float V)
    {
        public Vector3 Position => new(X / 16f, Y / 16f, Z / 16f);

        public Vertex Remap(float u, float v) => this with { U = u, V = v };
    }
}
