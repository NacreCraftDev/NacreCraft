using NacreCraft.Client.Render.Model;

namespace NacreCraft.Client.Model.Geom;

//ModelPartBuilder accumulates boxes for one model part, maps to vanilla geom.builders.CubeListBuilder
//Texture offsets and mirror apply to every following AddBox; Build converts pixel UVs with the layer's texture size
public sealed class ModelPartBuilder
{
    private static readonly Direction[] AllFaces =
        { Direction.Down, Direction.Up, Direction.West, Direction.North, Direction.East, Direction.South };

    private readonly record struct Box(int U, int V, float X, float Y, float Z, float Width, float Height,
        float Depth, float GrowX, float GrowY, float GrowZ, float UvScaleU, float UvScaleV, bool Mirror,
        IReadOnlyCollection<Direction> Faces);

    private readonly List<Box> _boxes = new();
    private readonly float _textureWidth;
    private readonly float _textureHeight;
    private int _u, _v;
    private bool _mirror;
    private float _growX, _growY, _growZ;
    private float _uvScaleU = 1f, _uvScaleV = 1f;

    public ModelPartBuilder(float textureWidth = 64f, float textureHeight = 64f)
    {
        _textureWidth = textureWidth;
        _textureHeight = textureHeight;
    }

    public ModelPartBuilder TexOffs(int u, int v)
    {
        _u = u;
        _v = v;
        return this;
    }

    public ModelPartBuilder Mirror(bool mirror = true)
    {
        _mirror = mirror;
        return this;
    }

    //Grow expands the box on every side, maps to CubeDeformation.NONE/grow
    public ModelPartBuilder Grow(float grow) => Grow(grow, grow, grow);

    //Grow expands per axis, maps to CubeDeformation(growX, growY, growZ) used by baby armor layers
    public ModelPartBuilder Grow(float growX, float growY, float growZ)
    {
        _growX = growX;
        _growY = growY;
        _growZ = growZ;
        return this;
    }

    //UvScale scales the UV spans of following boxes, maps to CubeListBuilder.addBox(..., uScale, vScale)
    public ModelPartBuilder UvScale(float u, float v)
    {
        _uvScaleU = u;
        _uvScaleV = v;
        return this;
    }

    public ModelPartBuilder AddBox(float x, float y, float z, float width, float height, float depth)
        => AddBox(x, y, z, width, height, depth, AllFaces);

    public ModelPartBuilder AddBox(float x, float y, float z, float width, float height, float depth,
        IReadOnlyCollection<Direction> visibleFaces)
    {
        _boxes.Add(new Box(_u, _v, x, y, z, width, height, depth, _growX, _growY, _growZ,
            _uvScaleU, _uvScaleV, _mirror, visibleFaces));
        return this;
    }

    //Build bakes the accumulated boxes into a part with the given rest pose
    public ModelPart Build(PartPose pose) => Build(pose, _textureWidth, _textureHeight);

    public ModelPart Build(PartPose pose, float textureWidth, float textureHeight)
    {
        var cubes = new List<ModelPart.Cube>(_boxes.Count);
        foreach (var box in _boxes)
            cubes.Add(new ModelPart.Cube(box.U, box.V, box.X, box.Y, box.Z, box.Width, box.Height, box.Depth,
                box.GrowX, box.GrowY, box.GrowZ, box.Mirror, textureWidth, textureHeight, box.Faces,
                box.UvScaleU, box.UvScaleV));
        return new ModelPart(pose, cubes, new Dictionary<string, ModelPart>());
    }

    public ModelPart Build() => Build(PartPose.Zero, _textureWidth, _textureHeight);

    public ModelPart Build(float textureWidth, float textureHeight)
        => Build(PartPose.Zero, textureWidth, textureHeight);
}
