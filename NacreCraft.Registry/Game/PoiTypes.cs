using NacreCraft.Codec;
using NacreCraft.Registry.State;

namespace NacreCraft.Registry;

//PoiTypes built-in point of interest types and state lookup, maps to vanilla net.minecraft.world.entity.ai.village.poi.PoiTypes
public static class PoiTypes
{
    public static readonly ResourceKey<PoiType> ARMORER = CreateKey("armorer");
    public static readonly ResourceKey<PoiType> BUTCHER = CreateKey("butcher");
    public static readonly ResourceKey<PoiType> CARTOGRAPHER = CreateKey("cartographer");
    public static readonly ResourceKey<PoiType> CLERIC = CreateKey("cleric");
    public static readonly ResourceKey<PoiType> FARMER = CreateKey("farmer");
    public static readonly ResourceKey<PoiType> FISHERMAN = CreateKey("fisherman");
    public static readonly ResourceKey<PoiType> FLETCHER = CreateKey("fletcher");
    public static readonly ResourceKey<PoiType> LEATHERWORKER = CreateKey("leatherworker");
    public static readonly ResourceKey<PoiType> LIBRARIAN = CreateKey("librarian");
    public static readonly ResourceKey<PoiType> MASON = CreateKey("mason");
    public static readonly ResourceKey<PoiType> SHEPHERD = CreateKey("shepherd");
    public static readonly ResourceKey<PoiType> TOOLSMITH = CreateKey("toolsmith");
    public static readonly ResourceKey<PoiType> WEAPONSMITH = CreateKey("weaponsmith");
    public static readonly ResourceKey<PoiType> HOME = CreateKey("home");
    public static readonly ResourceKey<PoiType> MEETING = CreateKey("meeting");
    public static readonly ResourceKey<PoiType> BEEHIVE = CreateKey("beehive");
    public static readonly ResourceKey<PoiType> BEE_NEST = CreateKey("bee_nest");
    public static readonly ResourceKey<PoiType> NETHER_PORTAL = CreateKey("nether_portal");
    public static readonly ResourceKey<PoiType> LODESTONE = CreateKey("lodestone");
    public static readonly ResourceKey<PoiType> LIGHTNING_ROD = CreateKey("lightning_rod");
    public static readonly ResourceKey<PoiType> TEST_INSTANCE = CreateKey("test_instance");

    private static readonly Dictionary<BlockState, Holder<PoiType>> TypeByState = new();
    private static bool _bootstrapped;

    private static ResourceKey<PoiType> CreateKey(string name)
        => ResourceKey<PoiType>.Create(Registries.POINT_OF_INTEREST_TYPE, Identifier.WithDefaultNamespace(name));

    public static Optional<Holder<PoiType>> ForState(BlockState state)
        => Optional<Holder<PoiType>>.OfNullable(TypeByState.GetValueOrDefault(state));

    public static bool HasPoi(BlockState state) => TypeByState.ContainsKey(state);

    public static void Bootstrap()
    {
        if (_bootstrapped) return;
        _bootstrapped = true;
        RegisterNew(ARMORER, BlockStatesOf("blast_furnace"), 1, 1);
        RegisterNew(BUTCHER, BlockStatesOf("smoker"), 1, 1);
        RegisterNew(CARTOGRAPHER, BlockStatesOf("cartography_table"), 1, 1);
        RegisterNew(CLERIC, BlockStatesOf("brewing_stand"), 1, 1);
        RegisterNew(FARMER, BlockStatesOf("composter"), 1, 1);
        RegisterNew(FISHERMAN, BlockStatesOf("barrel"), 1, 1);
        RegisterNew(FLETCHER, BlockStatesOf("fletching_table"), 1, 1);
        RegisterNew(LEATHERWORKER, BlockStatesOf("cauldron", "water_cauldron", "lava_cauldron", "powder_snow_cauldron"), 1, 1);
        RegisterNew(LIBRARIAN, BlockStatesOf("lectern"), 1, 1);
        RegisterNew(MASON, BlockStatesOf("stonecutter"), 1, 1);
        RegisterNew(SHEPHERD, BlockStatesOf("loom"), 1, 1);
        RegisterNew(TOOLSMITH, BlockStatesOf("smithing_table"), 1, 1);
        RegisterNew(WEAPONSMITH, BlockStatesOf("grindstone"), 1, 1);
        RegisterNew(HOME, BedStates(), 1, 1);
        RegisterNew(MEETING, BlockStatesOf("bell"), 32, 6);
        RegisterNew(BEEHIVE, BlockStatesOf("beehive"), 0, 1);
        RegisterNew(BEE_NEST, BlockStatesOf("bee_nest"), 0, 1);
        RegisterNew(NETHER_PORTAL, BlockStatesOf("nether_portal"), 0, 1);
        RegisterNew(LODESTONE, BlockStatesOf("lodestone"), 0, 1);
        RegisterNew(TEST_INSTANCE, BlockStatesOf("test_instance_block"), 0, 1);
        RegisterNew(LIGHTNING_ROD, BlockStatesOf("lightning_rod"), 0, 1);
    }

    private static PoiType RegisterNew(ResourceKey<PoiType> id, IEnumerable<BlockState> states, int maxTickets, int validRange)
    {
        var value = new PoiType(id.Identifier, states, maxTickets, validRange);
        var holder = Registry<PoiType>.RegisterForHolder(BuiltInRegistries.POINT_OF_INTEREST_TYPE, id, value);
        foreach (var state in value.MatchingStates)
        {
            if (TypeByState.TryGetValue(state, out var previous) && !ReferenceEquals(previous.Value, value))
                throw new InvalidOperationException($"{state} is defined in more than one PoI type");
            TypeByState[state] = holder;
        }
        return value;
    }

    private static IReadOnlyCollection<BlockState> BlockStatesOf(params string[] paths)
    {
        var states = new List<BlockState>();
        foreach (var path in paths)
        {
            var block = BuiltInRegistries.BLOCK.GetValue(Identifier.WithDefaultNamespace(path));
            if (block is not null) states.AddRange(block.AllStates);
        }
        return states;
    }

    private static IReadOnlyCollection<BlockState> BedStates()
    {
        var states = new List<BlockState>();
        foreach (var (key, block) in BuiltInRegistries.BLOCK.EntrySet)
            if (key.Identifier.Path.EndsWith("_bed", StringComparison.Ordinal))
                states.AddRange(block.AllStates);
        return states;
    }
}
