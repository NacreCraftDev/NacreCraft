using System.Numerics;
using System.Text.Json;
using NacreCraft.Client.Render.Block;
using NacreCraft.Client.Render.Model.Cuboid;
using NacreCraft.Client.Render.Model.Geometry;
using NacreCraft.Client.Render.Model.Sprite;
using NacreCraft.Client.Render.Texture;
using NacreCraft.Client.Render.Texture.Atlas;
using NacreCraft.Client.Render.World;
using NacreCraft.Logging;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Resources;

namespace NacreCraft.Client.Render.Model;

//BakedBlockModel a block state's baked quads grouped by terrain layer, replacing the PoC BakedModel container
public sealed class BakedBlockModel : BlockStateModelPart
{
    private static readonly TextureAtlasSprite MissingParticle =
        new("minecraft:missingno", 0, 0, 1, 1, 1, 1, null);

    private readonly QuadCollection _quads;
    private readonly Dictionary<RenderLayer, List<BakedQuad>> _byLayer = new();

    public BakedBlockModel(QuadCollection quads, TextureAtlasSprite? particle)
    {
        _quads = quads;
        Particle = particle;
        foreach (var quad in quads.GetAll())
        {
            var layer = RenderLayerExtensions.FromSectionLayer(quad.Material.Layer);
            if (!_byLayer.TryGetValue(layer, out var list)) _byLayer[layer] = list = new();
            list.Add(quad);
        }
    }

    //Particle is null for models without geometry or particle texture, like fluids rendered by a separate path
    public TextureAtlasSprite? Particle { get; }

    public IReadOnlyCollection<RenderLayer> Layers => _byLayer.Keys;

    public IReadOnlyList<BakedQuad> GetCullfaceQuads(RenderLayer layer, Direction direction)
        => Filter(_quads.GetQuads(direction), layer);

    //Overloads without a layer return every layer, used by the item entity path
    public IReadOnlyList<BakedQuad> GetCullfaceQuads(Direction direction) => _quads.GetQuads(direction);

    public IReadOnlyList<BakedQuad> GetNoCullQuads() => _quads.GetQuads(null);

    public IReadOnlyList<BakedQuad> GetNoCullQuads(RenderLayer layer)
        => Filter(_quads.GetQuads(null), layer);

    //BlockStateModelPart the flat model-part view used by ModelBlockRenderer and future submit collectors
    public List<BakedQuad> GetQuads(Direction? direction) => _quads.GetQuads(direction);

    public bool UseAmbientOcclusion() => true;

    public Material.Baked ParticleMaterial() => new(Particle ?? MissingParticle, false);

    public int MaterialFlags() => _quads.MaterialFlags();

    private IReadOnlyList<BakedQuad> Filter(List<BakedQuad> quads, RenderLayer layer)
    {
        if (quads.Count == 0) return quads;
        var result = new List<BakedQuad>();
        foreach (var quad in quads)
            if (RenderLayerExtensions.FromSectionLayer(quad.Material.Layer) == layer) result.Add(quad);
        return result;
    }
}

//BlockModelLoader loads blockstate and model JSON, maps to the loading part of vanilla ModelBakery
public sealed class BlockModelLoader
{
    private readonly ResourceManager _resources;
    private readonly Dictionary<string, BlockModelDefinition> _cache = new();

    public BlockModelLoader(ResourceManager resources) => _resources = resources;

    public string LoadBlockStateModel(Identifier blockId)
    {
        var path = blockId.WithPrefix("blockstates/").WithSuffix(".json");
        var resource = _resources.GetResource(PackType.ClientResources, path);
        if (resource is null) return $"{blockId.Namespace}:block/{blockId.Path}";
        using var stream = resource.Open();
        using var document = JsonDocument.Parse(stream);
        var root = document.RootElement;
        if (root.TryGetProperty("variants", out var variants) && variants.ValueKind == JsonValueKind.Object)
        {
            JsonElement chosen = default;
            if (variants.TryGetProperty("normal", out var normal)) chosen = normal;
            else if (variants.TryGetProperty("", out var empty)) chosen = empty;
            else foreach (var property in variants.EnumerateObject()) { chosen = property.Value; break; }
            if (chosen.ValueKind == JsonValueKind.Array) chosen = chosen[0];
            if (chosen.ValueKind == JsonValueKind.Object && chosen.TryGetProperty("model", out var model))
                return model.GetString() ?? $"{blockId.Namespace}:block/{blockId.Path}";
        }

        if (root.TryGetProperty("multipart", out var multipart) && multipart.GetArrayLength() > 0)
        {
            var part = multipart[0];
            if (part.TryGetProperty("apply", out var apply))
            {
                if (apply.ValueKind == JsonValueKind.Array) apply = apply[0];
                if (apply.TryGetProperty("model", out var model)) return model.GetString() ?? $"{blockId.Namespace}:block/{blockId.Path}";
            }
        }

        return $"{blockId.Namespace}:block/{blockId.Path}";
    }

    public BlockModelDefinition Load(string modelId)
    {
        //Chunk meshing runs on worker threads, so the parse cache needs exclusive access
        lock (_cache)
        {
            if (_cache.TryGetValue(modelId, out var cached)) return cached;
        }

        var definition = LoadRaw(modelId, new HashSet<string>());
        lock (_cache)
        {
            _cache[modelId] = definition;
        }
        return definition;
    }

    private BlockModelDefinition LoadRaw(string modelId, HashSet<string> visited)
    {
        var definition = new BlockModelDefinition(modelId);
        if (!visited.Add(modelId)) return definition;
        var id = Identifier.Parse(modelId);
        var path = id.WithPrefix("models/").WithSuffix(".json");
        var resource = _resources.GetResource(PackType.ClientResources, path);
        if (resource is null) return definition;
        using var stream = resource.Open();
        using var document = JsonDocument.Parse(stream);
        var root = document.RootElement;

        if (root.TryGetProperty("parent", out var parentNode) && parentNode.GetString() is { } parent)
        {
            var parentDefinition = LoadRaw(parent.Contains(':') ? parent : $"minecraft:{parent}", visited);
            definition.Elements.AddRange(parentDefinition.Elements);
            foreach (var pair in parentDefinition.Textures) definition.Textures[pair.Key] = pair.Value;
        }

        if (root.TryGetProperty("textures", out var textures) && textures.ValueKind == JsonValueKind.Object)
            foreach (var texture in textures.EnumerateObject())
                definition.Textures[texture.Name] = texture.Value.GetString() ?? string.Empty;

        if (root.TryGetProperty("elements", out var elements) && elements.ValueKind == JsonValueKind.Array)
        {
            definition.Elements.Clear();
            foreach (var element in elements.EnumerateArray()) definition.Elements.Add(ParseElement(element));
        }

        return definition;
    }

    private static ModelElementDefinition ParseElement(JsonElement element)
    {
        var from = element.GetProperty("from");
        var to = element.GetProperty("to");
        var result = new ModelElementDefinition(
            new Vector3(from[0].GetSingle(), from[1].GetSingle(), from[2].GetSingle()),
            new Vector3(to[0].GetSingle(), to[1].GetSingle(), to[2].GetSingle()));
        if (element.TryGetProperty("shade", out var shade))
            result.Shade = shade.GetBoolean();
        if (element.TryGetProperty("light_emission", out var lightEmission))
            result.LightEmission = Math.Clamp(lightEmission.GetInt32(), 0, 15);
        if (element.TryGetProperty("rotation", out var rotation))
            result.Rotation = CuboidRotation.Parse(rotation);
        if (element.TryGetProperty("faces", out var faces))
        {
            foreach (var face in faces.EnumerateObject())
            {
                if (!TryDirection(face.Name, out var direction)) continue;
                var value = face.Value;
                var faceDefinition = new ModelFaceDefinition(direction)
                {
                    Texture = value.TryGetProperty("texture", out var t) ? t.GetString() ?? string.Empty : string.Empty,
                    CullFace = value.TryGetProperty("cullface", out var c) && TryDirection(c.GetString(), out var cd) ? cd : null,
                    TintIndex = value.TryGetProperty("tintindex", out var ti) ? ti.GetInt32() : -1
                };
                if (value.TryGetProperty("uv", out var uv) && uv.GetArrayLength() == 4)
                    faceDefinition.Uv = new Vector4(uv[0].GetSingle(), uv[1].GetSingle(), uv[2].GetSingle(), uv[3].GetSingle());
                if (value.TryGetProperty("rotation", out var faceRotation) && faceRotation.TryGetInt32(out var degrees))
                    faceDefinition.Rotation = QuadrantExtensions.ParseJson(degrees);
                result.Faces.Add(faceDefinition);
            }
        }

        return result;
    }

    private static bool TryDirection(string? name, out Direction direction)
    {
        direction = name switch
        {
            "down" => Direction.Down,
            "up" => Direction.Up,
            "north" => Direction.North,
            "south" => Direction.South,
            "west" => Direction.West,
            "east" => Direction.East,
            _ => Direction.Down
        };
        return name is "down" or "up" or "north" or "south" or "west" or "east";
    }

    public static string ResolveTexture(BlockModelDefinition model, string reference)
    {
        var visited = new HashSet<string>();
        while (reference.StartsWith('#'))
        {
            var key = reference[1..];
            if (!visited.Add(key)) return "minecraft:missingno";
            if (!model.Textures.TryGetValue(key, out var next)) return "minecraft:missingno";
            reference = next;
        }

        //Model texture values usually omit the namespace, while atlas sprite ids always carry one
        return reference.Contains(':') ? reference : $"minecraft:{reference}";
    }
}

//BlockModelBaker turns a parsed model into BakedQuad geometry through the vanilla cuboid baking path
public sealed class BlockModelBaker
{
    private static readonly TextureAtlasSprite MissingSprite =
        new("minecraft:missingno", 0, 0, 1, 1, 1, 1, null);

    private readonly SimpleModelBaker _baker;

    public BlockModelBaker(ITextureAtlas atlas)
        => _baker = new SimpleModelBaker(atlas, atlas.GetSprite("minecraft:missingno") ?? MissingSprite);

    //Materials the shared material baker, used by the fluid model set
    public MaterialBaker Materials => _baker.Materials;

    public BakedBlockModel Bake(BlockModelDefinition model)
    {
        var name = new ModelName(model.ModelId);
        var textureSlots = BuildTextureSlots(model, name);
        var elements = BuildElements(model);
        var quads = UnbakedCuboidGeometry.Bake(elements, textureSlots, _baker, IdentityState.Instance, name);
        var particle = _baker.Materials.ResolveSlot(textureSlots, UnbakedModel.ParticleTextureReference, name).Sprite;
        return new BakedBlockModel(quads, particle);
    }

    //BakeMissing builds the builtin checkerboard cube used when a blockstate model cannot be loaded
    public BakedBlockModel BakeMissing()
    {
        var unbaked = (CuboidModel)MissingCuboidModel.MissingModel();
        var name = new ModelName(MissingCuboidModel.Location.ToString());
        var textureSlots = new TextureSlots.Resolver().AddLast(unbaked.TextureSlotsData).Resolve(name);
        var quads = unbaked.Geometry!.Bake(textureSlots, _baker, IdentityState.Instance, name);
        var particle = _baker.Materials.ResolveSlot(textureSlots, UnbakedModel.ParticleTextureReference, name).Sprite;
        return new BakedBlockModel(quads, particle);
    }

    //BuildTextureSlots resolves every model texture value to a namespaced Material and keeps #slot references
    private static TextureSlots BuildTextureSlots(BlockModelDefinition model, ModelDebugName name)
    {
        var builder = new TextureSlots.Data.Builder();
        foreach (var (slot, value) in model.Textures)
        {
            if (value.StartsWith('#')) builder.AddReference(slot, value[1..]);
            else builder.AddTexture(slot, new Material(Identifier.Parse(BlockModelLoader.ResolveTexture(model, value))));
        }

        //Every face is stored under its fully resolved sprite id, because BuildElements hands that id to FaceBakery
        //Registering the #slot alone would make ResolveSlot miss every face and fall back to the missing sprite
        foreach (var element in model.Elements)
        foreach (var face in element.Faces)
        {
            var resolved = BlockModelLoader.ResolveTexture(model, face.Texture);
            builder.AddTexture(resolved, new Material(Identifier.Parse(resolved)));
        }

        return new TextureSlots.Resolver().AddLast(builder.Build()).Resolve(name);
    }

    //BuildElements maps the parsed model elements onto the cuboid records used by FaceBakery
    private static List<CuboidModelElement> BuildElements(BlockModelDefinition model)
    {
        var elements = new List<CuboidModelElement>(model.Elements.Count);
        foreach (var definition in model.Elements)
        {
            var faces = new Dictionary<Direction, CuboidFace>();
            foreach (var face in definition.Faces)
            {
                var texture = BlockModelLoader.ResolveTexture(model, face.Texture);
                var uvs = face.Uv is { } uv ? new CuboidFace.UvRect(uv.X, uv.Y, uv.Z, uv.W) : null;
                faces[face.Direction] = new CuboidFace(face.CullFace, face.TintIndex, texture, uvs, face.Rotation);
            }
            elements.Add(new CuboidModelElement(definition.From, definition.To, faces,
                definition.Rotation, definition.Shade, definition.LightEmission));
        }
        return elements;
    }

    private sealed record ModelName(string Value) : ModelDebugName
    {
        public string DebugName() => Value;
    }

    private sealed class IdentityState : ModelState
    {
        public static readonly IdentityState Instance = new();
    }
}

public sealed class BlockStateModelMapper
{
    private readonly BlockModelLoader _loader;
    private readonly BlockModelBaker _baker;
    private readonly Dictionary<int, BakedBlockModel?> _cache = new();

    public BlockStateModelMapper(ResourceManager resources, BlockModelLoader loader, BlockModelBaker baker)
    {
        _loader = loader;
        _baker = baker;
    }

    public BakedBlockModel? GetModel(BlockState state)
    {
        //The cache is shared by all chunk meshing workers; the bake itself may run twice but stays race-free
        lock (_cache)
        {
            if (_cache.TryGetValue(state.Id, out var cached)) return cached;
        }

        BakedBlockModel? model = null;
        try
        {
            var modelId = _loader.LoadBlockStateModel(state.Owner.Id);
            model = _baker.Bake(_loader.Load(modelId));
        }
        catch (Exception ex)
        {
            Log.Warning($"block model bake failed {state.Owner.Id}: {ex.Message}");
            model = _baker.BakeMissing();
        }

        lock (_cache)
        {
            _cache[state.Id] = model;
        }
        return model;
    }
}

public sealed class BlockModelDefinition
{
    public BlockModelDefinition(string modelId) => ModelId = modelId;
    public string ModelId { get; }
    public Dictionary<string, string> Textures { get; } = new();
    public List<ModelElementDefinition> Elements { get; } = new();
}

public sealed class ModelElementDefinition(Vector3 from, Vector3 to)
{
    public Vector3 From { get; } = from;
    public Vector3 To { get; } = to;
    public List<ModelFaceDefinition> Faces { get; } = new();
    public CuboidRotation? Rotation { get; set; }
    public bool Shade { get; set; } = true;
    public int LightEmission { get; set; }
}

public sealed class ModelFaceDefinition(Direction direction)
{
    public Direction Direction { get; } = direction;
    public string Texture { get; set; } = string.Empty;
    public Direction? CullFace { get; set; }
    public int TintIndex { get; set; } = -1;
    public Vector4? Uv { get; set; }
    public Quadrant Rotation { get; set; } = Quadrant.R0;
}
