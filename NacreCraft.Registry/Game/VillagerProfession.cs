namespace NacreCraft.Registry;

//VillagerProfession villager profession, maps to vanilla net.minecraft.world.entity.npc.villager.VillagerProfession
public sealed class VillagerProfession
{
    public static readonly Predicate<Holder<PoiType>> AllAcquirableJobs
        = static holder => holder.Is(PoiTypeTags.ACQUIRABLE_JOB_SITE);

    public static readonly ResourceKey<VillagerProfession> NONE = CreateKey("none");
    public static readonly ResourceKey<VillagerProfession> ARMORER = CreateKey("armorer");
    public static readonly ResourceKey<VillagerProfession> BUTCHER = CreateKey("butcher");
    public static readonly ResourceKey<VillagerProfession> CARTOGRAPHER = CreateKey("cartographer");
    public static readonly ResourceKey<VillagerProfession> CLERIC = CreateKey("cleric");
    public static readonly ResourceKey<VillagerProfession> FARMER = CreateKey("farmer");
    public static readonly ResourceKey<VillagerProfession> FISHERMAN = CreateKey("fisherman");
    public static readonly ResourceKey<VillagerProfession> FLETCHER = CreateKey("fletcher");
    public static readonly ResourceKey<VillagerProfession> LEATHERWORKER = CreateKey("leatherworker");
    public static readonly ResourceKey<VillagerProfession> LIBRARIAN = CreateKey("librarian");
    public static readonly ResourceKey<VillagerProfession> MASON = CreateKey("mason");
    public static readonly ResourceKey<VillagerProfession> NITWIT = CreateKey("nitwit");
    public static readonly ResourceKey<VillagerProfession> SHEPHERD = CreateKey("shepherd");
    public static readonly ResourceKey<VillagerProfession> TOOLSMITH = CreateKey("toolsmith");
    public static readonly ResourceKey<VillagerProfession> WEAPONSMITH = CreateKey("weaponsmith");

    private static bool _bootstrapped;

    public string NameKey { get; }
    public Predicate<Holder<PoiType>> HeldJobSite { get; }
    public Predicate<Holder<PoiType>> AcquirableJobSite { get; }
    public IReadOnlySet<Item> RequestedItems { get; }
    public IReadOnlySet<Block> SecondaryPoi { get; }
    public SoundEvent? WorkSound { get; }
    public IReadOnlyDictionary<int, ResourceKey<TradeSet>> TradeSetsByLevel { get; }

    public VillagerProfession(string nameKey, Predicate<Holder<PoiType>> heldJobSite,
        Predicate<Holder<PoiType>> acquirableJobSite, IEnumerable<Item> requestedItems,
        IEnumerable<Block> secondaryPoi, SoundEvent? workSound, IReadOnlyDictionary<int, ResourceKey<TradeSet>> tradeSetsByLevel)
    {
        NameKey = nameKey;
        HeldJobSite = heldJobSite;
        AcquirableJobSite = acquirableJobSite;
        RequestedItems = new HashSet<Item>(requestedItems);
        SecondaryPoi = new HashSet<Block>(secondaryPoi);
        WorkSound = workSound;
        TradeSetsByLevel = tradeSetsByLevel;
    }

    public ResourceKey<TradeSet>? GetTrades(int level)
        => TradeSetsByLevel.TryGetValue(level, out var key) ? key : null;

    private static ResourceKey<VillagerProfession> CreateKey(string name)
        => ResourceKey<VillagerProfession>.Create(Registries.VILLAGER_PROFESSION, Identifier.WithDefaultNamespace(name));

    private static ResourceKey<TradeSet> TradeKey(string profession, int level)
        => ResourceKey<TradeSet>.Create(Registries.TRADE_SET,
            Identifier.WithDefaultNamespace($"{profession}/level_{level}"));

    private static void Register(ResourceKey<VillagerProfession> key, Predicate<Holder<PoiType>> heldJobSite,
        Predicate<Holder<PoiType>> acquirableJobSite, SoundEvent? workSound,
        IReadOnlyDictionary<int, ResourceKey<TradeSet>>? trades = null,
        IEnumerable<Item>? requestedItems = null, IEnumerable<Block>? secondaryPoi = null)
    {
        var value = new VillagerProfession($"entity.minecraft.villager.{key.Identifier.Path}", heldJobSite,
            acquirableJobSite, requestedItems ?? Array.Empty<Item>(), secondaryPoi ?? Array.Empty<Block>(), workSound,
            trades ?? new Dictionary<int, ResourceKey<TradeSet>>());
        Registry<VillagerProfession>.Register(BuiltInRegistries.VILLAGER_PROFESSION, key, value);
    }

    private static IReadOnlyDictionary<int, ResourceKey<TradeSet>> LevelTrades(string profession)
    {
        var result = new Dictionary<int, ResourceKey<TradeSet>>();
        for (var level = 1; level <= 5; level++) result[level] = TradeKey(profession, level);
        return result;
    }

    private static Predicate<Holder<PoiType>> MatchJobSite(ResourceKey<PoiType> jobSite)
        => holder => holder.Is(jobSite);

    private static void RegisterJob(ResourceKey<VillagerProfession> key, ResourceKey<PoiType> jobSite,
        SoundEvent workSound, IEnumerable<Item>? requestedItems = null, IEnumerable<Block>? secondaryPoi = null)
    {
        var predicate = MatchJobSite(jobSite);
        Register(key, predicate, predicate, workSound, LevelTrades(key.Identifier.Path), requestedItems, secondaryPoi);
    }

    private static IEnumerable<Item> ItemsById(params string[] paths)
    {
        foreach (var path in paths)
            if (BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace(path)) is { } item)
                yield return item;
    }

    private static IEnumerable<Block> BlocksById(params string[] paths)
    {
        foreach (var path in paths)
            if (BuiltInRegistries.BLOCK.GetValue(Identifier.WithDefaultNamespace(path)) is { } block)
                yield return block;
    }

    public static void Bootstrap()
    {
        if (_bootstrapped) return;
        _bootstrapped = true;

        Register(NONE, PoiType.None, AllAcquirableJobs, null);
        RegisterJob(ARMORER, PoiTypes.ARMORER, SoundEvents.VillagerWorkArmorer);
        RegisterJob(BUTCHER, PoiTypes.BUTCHER, SoundEvents.VillagerWorkButcher);
        RegisterJob(CARTOGRAPHER, PoiTypes.CARTOGRAPHER, SoundEvents.VillagerWorkCartographer);
        RegisterJob(CLERIC, PoiTypes.CLERIC, SoundEvents.VillagerWorkCleric);
        RegisterJob(FARMER, PoiTypes.FARMER, SoundEvents.VillagerWorkFarmer,
            ItemsById("wheat", "wheat_seeds", "beetroot_seeds", "bone_meal"), BlocksById("farmland"));
        RegisterJob(FISHERMAN, PoiTypes.FISHERMAN, SoundEvents.VillagerWorkFisherman);
        RegisterJob(FLETCHER, PoiTypes.FLETCHER, SoundEvents.VillagerWorkFletcher);
        RegisterJob(LEATHERWORKER, PoiTypes.LEATHERWORKER, SoundEvents.VillagerWorkLeatherworker);
        RegisterJob(LIBRARIAN, PoiTypes.LIBRARIAN, SoundEvents.VillagerWorkLibrarian);
        RegisterJob(MASON, PoiTypes.MASON, SoundEvents.VillagerWorkMason);
        Register(NITWIT, PoiType.None, PoiType.None, null);
        RegisterJob(SHEPHERD, PoiTypes.SHEPHERD, SoundEvents.VillagerWorkShepherd);
        RegisterJob(TOOLSMITH, PoiTypes.TOOLSMITH, SoundEvents.VillagerWorkToolsmith);
        RegisterJob(WEAPONSMITH, PoiTypes.WEAPONSMITH, SoundEvents.VillagerWorkWeaponsmith);
    }
}
