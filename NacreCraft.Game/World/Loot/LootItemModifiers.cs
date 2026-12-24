using NacreCraft.Logging;
using NacreCraft.Registry;
using NacreCraft.Resources;
using NacreCraft.Codec;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Loot;

//LootItemModifiers the loaded item_modifier set, maps to the item modifier half of vanilla ReloadableRegistries
public sealed class LootItemModifiers
{
    //Active the set the running server reads, swapped wholesale on every reload
    public static LootItemModifiers Active { get; set; } =
        new(new Dictionary<Identifier, LootItemFunction>(), 0);

    private readonly Dictionary<Identifier, LootItemFunction> _modifiers;

    private LootItemModifiers(Dictionary<Identifier, LootItemFunction> modifiers, int failed)
    {
        _modifiers = modifiers;
        Failed = failed;
    }

    public int Count => _modifiers.Count;

    //Failed number of malformed modifiers skipped during the last Load call
    public int Failed { get; }

    public LootItemFunction? Get(Identifier id) => _modifiers.GetValueOrDefault(id);

    //Resolve looks up a modifier in the active data set first, then the loaded registry
    public static LootItemFunction? Resolve(Identifier id)
    {
        if (Active.Get(id) is { } active) return active;
        var holder = BuiltInRegistries.ITEM_MODIFIER.GetHolder(id);
        return holder?.Value as LootItemFunction;
    }

    //Load reads every data/<namespace>/item_modifier/**.json into a modifier set, maps to vanilla ReloadableRegistries item modifiers
    public static LootItemModifiers Load(ResourceManager resources)
    {
        const string folder = "item_modifier";
        var modifiers = new Dictionary<Identifier, LootItemFunction>();
        var failed = 0;
        foreach (var ns in resources.GetNamespaces(PackType.ServerData))
        {
            foreach (var resource in resources.ListResources(PackType.ServerData, ns, folder))
            {
                var path = resource.Location.Path;
                if (!path.EndsWith(".json", StringComparison.Ordinal)) continue;
                var id = resource.Location.WithPath(path[(folder.Length + 1)..^".json".Length]);
                try
                {
                    using var stream = resource.Open();
                    var node = JsonOps.Parse(stream).GetOrThrow();
                    modifiers[id] = LootItemFunctions.ROOT_CODEC.Parse(JsonOps.Instance, node).GetOrThrow();
                }
                catch (Exception e)
                {
                    failed++;
                    Log.Warning($"Item modifier {id} failed to load: {e.Message}");
                }
            }
        }
        Log.Info($"Loaded {modifiers.Count} item modifier(s), {failed} failed");
        return new LootItemModifiers(modifiers, failed);
    }
}
