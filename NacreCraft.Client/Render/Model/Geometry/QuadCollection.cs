namespace NacreCraft.Client.Render.Model.Geometry;

//QuadCollection the baked quads of one model part indexed by face, maps to vanilla net.minecraft.client.resources.model.geometry.QuadCollection
public sealed class QuadCollection
{
    public static readonly QuadCollection Empty = new(new List<BakedQuad>(), new List<BakedQuad>(), EmptyFaces());

    private readonly List<BakedQuad> _all;
    private readonly List<BakedQuad> _unculled;
    private readonly Dictionary<Direction, List<BakedQuad>> _culled;

    private QuadCollection(List<BakedQuad> all, List<BakedQuad> unculled, Dictionary<Direction, List<BakedQuad>> culled)
    {
        _all = all;
        _unculled = unculled;
        _culled = culled;
    }

    public List<BakedQuad> GetAll() => _all;

    public List<BakedQuad> GetQuads(Direction? direction)
        => direction is { } d && _culled.TryGetValue(d, out var quads) ? quads : _unculled;

    public int MaterialFlags()
    {
        var flags = 0;
        foreach (var quad in _all) flags |= quad.Material.Flags();
        return flags;
    }

    private static Dictionary<Direction, List<BakedQuad>> EmptyFaces()
    {
        var result = new Dictionary<Direction, List<BakedQuad>>();
        foreach (var direction in Enum.GetValues<Direction>()) result[direction] = new List<BakedQuad>();
        return result;
    }

    public sealed class Builder
    {
        private readonly List<BakedQuad> _unculled = new();
        private readonly Dictionary<Direction, List<BakedQuad>> _culled = EmptyFaces();

        public Builder AddCulledFace(Direction direction, BakedQuad quad)
        {
            _culled[direction].Add(quad);
            return this;
        }

        public Builder AddUnculledFace(BakedQuad quad)
        {
            _unculled.Add(quad);
            return this;
        }

        public QuadCollection Build()
        {
            var all = new List<BakedQuad>(_unculled);
            foreach (var quads in _culled.Values) all.AddRange(quads);
            return all.Count == 0 ? Empty : new QuadCollection(all, _unculled, _culled);
        }
    }
}
