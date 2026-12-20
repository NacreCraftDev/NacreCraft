namespace NacreCraft.Registry;

//VillagerType villager biome type, maps to vanilla net.minecraft.world.entity.npc.villager.VillagerType
public sealed class VillagerType
{
    public static readonly ResourceKey<VillagerType> DESERT = CreateKey("desert");
    public static readonly ResourceKey<VillagerType> JUNGLE = CreateKey("jungle");
    public static readonly ResourceKey<VillagerType> PLAINS = CreateKey("plains");
    public static readonly ResourceKey<VillagerType> SAVANNA = CreateKey("savanna");
    public static readonly ResourceKey<VillagerType> SNOW = CreateKey("snow");
    public static readonly ResourceKey<VillagerType> SWAMP = CreateKey("swamp");
    public static readonly ResourceKey<VillagerType> TAIGA = CreateKey("taiga");

    private static readonly Dictionary<ResourceKey<Biome>, ResourceKey<VillagerType>> ByBiomeMap = new()
    {
        [Biomes.BADLANDS] = DESERT,
        [Biomes.DESERT] = DESERT,
        [Biomes.ERODED_BADLANDS] = DESERT,
        [Biomes.WOODED_BADLANDS] = DESERT,
        [Biomes.BAMBOO_JUNGLE] = JUNGLE,
        [Biomes.JUNGLE] = JUNGLE,
        [Biomes.SPARSE_JUNGLE] = JUNGLE,
        [Biomes.SAVANNA_PLATEAU] = SAVANNA,
        [Biomes.SAVANNA] = SAVANNA,
        [Biomes.WINDSWEPT_SAVANNA] = SAVANNA,
        [Biomes.DEEP_FROZEN_OCEAN] = SNOW,
        [Biomes.FROZEN_OCEAN] = SNOW,
        [Biomes.FROZEN_RIVER] = SNOW,
        [Biomes.ICE_SPIKES] = SNOW,
        [Biomes.SNOWY_BEACH] = SNOW,
        [Biomes.SNOWY_TAIGA] = SNOW,
        [Biomes.SNOWY_PLAINS] = SNOW,
        [Biomes.GROVE] = SNOW,
        [Biomes.SNOWY_SLOPES] = SNOW,
        [Biomes.FROZEN_PEAKS] = SNOW,
        [Biomes.JAGGED_PEAKS] = SNOW,
        [Biomes.SWAMP] = SWAMP,
        [Biomes.MANGROVE_SWAMP] = SWAMP,
        [Biomes.OLD_GROWTH_SPRUCE_TAIGA] = TAIGA,
        [Biomes.OLD_GROWTH_PINE_TAIGA] = TAIGA,
        [Biomes.WINDSWEPT_GRAVELLY_HILLS] = TAIGA,
        [Biomes.WINDSWEPT_HILLS] = TAIGA,
        [Biomes.TAIGA] = TAIGA,
        [Biomes.WINDSWEPT_FOREST] = TAIGA,
    };

    private static bool _bootstrapped;

    private VillagerType()
    {
    }

    private static ResourceKey<VillagerType> CreateKey(string name)
        => ResourceKey<VillagerType>.Create(Registries.VILLAGER_TYPE, Identifier.WithDefaultNamespace(name));

    public static ResourceKey<VillagerType> ByBiome(Holder<Biome> biome)
    {
        var key = biome.UnwrapKey();
        return key is not null && ByBiomeMap.TryGetValue(key, out var type) ? type : PLAINS;
    }

    public static void Bootstrap()
    {
        if (_bootstrapped) return;
        _bootstrapped = true;
        Register(DESERT);
        Register(JUNGLE);
        Register(PLAINS);
        Register(SAVANNA);
        Register(SNOW);
        Register(SWAMP);
        Register(TAIGA);
    }

    private static void Register(ResourceKey<VillagerType> key)
        => Registry<VillagerType>.Register(BuiltInRegistries.VILLAGER_TYPE, key, new VillagerType());
}
