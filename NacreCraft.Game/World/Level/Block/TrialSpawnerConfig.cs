using NacreCraft.Codec;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Game.World.Loot;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using RegistryTrialSpawnerConfig = NacreCraft.Registry.TrialSpawnerConfig;
using LootTableType = NacreCraft.Game.World.Loot.LootTable;

namespace NacreCraft.Game.World.Level.Block;

//TrialSpawnerConfig data driven configuration of a trial spawner, maps to vanilla net.minecraft.world.level.block.entity.trialspawner.TrialSpawnerConfig
public sealed record TrialSpawnerConfig(
    int SpawnRange,
    float TotalMobs,
    float SimultaneousMobs,
    float TotalMobsAddedPerPlayer,
    float SimultaneousMobsAddedPerPlayer,
    int TicksBetweenSpawn,
    WeightedList<SpawnData> SpawnPotentialsDefinition,
    WeightedList<ResourceKey<LootTableType>> LootTablesToEject,
    ResourceKey<LootTableType> ItemsToDropWhenOminous) : RegistryTrialSpawnerConfig
{
    private static readonly Codec<float> NonNegativeFloat = Codecs.Float.ComapFlatMap(
        value => value >= 0.0f && !float.IsNaN(value) && !float.IsInfinity(value)
            ? DataResult<float>.Success(value)
            : DataResult<float>.Error(() => $"Value {value} must be a finite non-negative number"),
        value => value);

    //DEFAULT fallback config with no spawn potentials, maps to vanilla TrialSpawnerConfig.DEFAULT
    public static readonly TrialSpawnerConfig DEFAULT = Builder().Build();

    //DIRECT_CODEC inline json element codec, maps to vanilla TrialSpawnerConfig.DIRECT_CODEC
    public static readonly Codec<TrialSpawnerConfig> DIRECT_CODEC = Codecs.AsCodec(
        RecordCodecBuilder.Of9<TrialSpawnerConfig, int, float, float, float, float, int,
            WeightedList<SpawnData>, WeightedList<ResourceKey<LootTableType>>, ResourceKey<LootTableType>>(
            ExtraCodecs.IntRange(1, 128).OptionalFieldOf("spawn_range", DEFAULT.SpawnRange)
                .ForGetter<TrialSpawnerConfig, int>(config => config.SpawnRange),
            NonNegativeFloat.OptionalFieldOf("total_mobs", DEFAULT.TotalMobs)
                .ForGetter<TrialSpawnerConfig, float>(config => config.TotalMobs),
            NonNegativeFloat.OptionalFieldOf("simultaneous_mobs", DEFAULT.SimultaneousMobs)
                .ForGetter<TrialSpawnerConfig, float>(config => config.SimultaneousMobs),
            NonNegativeFloat.OptionalFieldOf("total_mobs_added_per_player", DEFAULT.TotalMobsAddedPerPlayer)
                .ForGetter<TrialSpawnerConfig, float>(config => config.TotalMobsAddedPerPlayer),
            NonNegativeFloat.OptionalFieldOf("simultaneous_mobs_added_per_player", DEFAULT.SimultaneousMobsAddedPerPlayer)
                .ForGetter<TrialSpawnerConfig, float>(config => config.SimultaneousMobsAddedPerPlayer),
            ExtraCodecs.IntRange(0, int.MaxValue).OptionalFieldOf("ticks_between_spawn", DEFAULT.TicksBetweenSpawn)
                .ForGetter<TrialSpawnerConfig, int>(config => config.TicksBetweenSpawn),
            new WeightedListCodec<SpawnData>(SpawnData.CODEC, false)
                .OptionalFieldOf("spawn_potentials", WeightedList<SpawnData>.Of())
                .ForGetter<TrialSpawnerConfig, WeightedList<SpawnData>>(config => config.SpawnPotentialsDefinition),
            new WeightedListCodec<ResourceKey<LootTableType>>(LootTableType.KEY_CODEC, false)
                .OptionalFieldOf("loot_tables_to_eject", DEFAULT.LootTablesToEject)
                .ForGetter<TrialSpawnerConfig, WeightedList<ResourceKey<LootTableType>>>(config => config.LootTablesToEject),
            LootTableType.KEY_CODEC.OptionalFieldOf("items_to_drop_when_ominous", DEFAULT.ItemsToDropWhenOminous)
                .ForGetter<TrialSpawnerConfig, ResourceKey<LootTableType>>(config => config.ItemsToDropWhenOminous),
            (spawnRange, totalMobs, simultaneousMobs, totalMobsAddedPerPlayer, simultaneousMobsAddedPerPlayer,
                ticksBetweenSpawn, spawnPotentials, lootTablesToEject, itemsToDropWhenOminous) =>
                new TrialSpawnerConfig(spawnRange, totalMobs, simultaneousMobs, totalMobsAddedPerPlayer,
                    simultaneousMobsAddedPerPlayer, ticksBetweenSpawn, spawnPotentials, lootTablesToEject,
                    itemsToDropWhenOminous)));

    //ELEMENT_CODEC registry element codec typed by the registry marker interface
    public static readonly Codec<RegistryTrialSpawnerConfig> ELEMENT_CODEC = DIRECT_CODEC.ComapFlatMap(
        config => DataResult<RegistryTrialSpawnerConfig>.Success(config),
        config => (TrialSpawnerConfig)config);

    //CODEC registry holder codec reading either a config id or an inline config, maps to vanilla TrialSpawnerConfig.CODEC
    public static readonly Codec<Holder<RegistryTrialSpawnerConfig>> CODEC =
        RegistryFileCodec<RegistryTrialSpawnerConfig>.Create(Registries.TRIAL_SPAWNER_CONFIG, ELEMENT_CODEC);

    //Resolve casts a holder's value back to the game config, failing loudly when a foreign implementation is registered
    public static TrialSpawnerConfig Resolve(Holder<RegistryTrialSpawnerConfig> holder)
        => holder.Value as TrialSpawnerConfig
           ?? throw new InvalidOperationException($"Trial spawner config holder {holder} is not a game TrialSpawnerConfig");

    public int CalculateTargetTotalMobs(int additionalPlayers)
        => (int)Math.Floor(TotalMobs + TotalMobsAddedPerPlayer * additionalPlayers);

    public int CalculateTargetSimultaneousMobs(int additionalPlayers)
        => (int)Math.Floor(SimultaneousMobs + SimultaneousMobsAddedPerPlayer * additionalPlayers);

    public long TicksBetweenItemSpawners() => 160L;

    //WithSpawning returns a copy whose spawn potentials contain only the given entity, maps to vanilla withSpawning
    public TrialSpawnerConfig WithSpawning(EntityType<object> type)
    {
        var tag = new CompoundTag();
        tag.PutString("id", type.Id.ToString());
        var spawnData = new SpawnData(tag, null, null);
        return new TrialSpawnerConfig(SpawnRange, TotalMobs, SimultaneousMobs, TotalMobsAddedPerPlayer,
            SimultaneousMobsAddedPerPlayer, TicksBetweenSpawn, WeightedList<SpawnData>.Of(spawnData),
            LootTablesToEject, ItemsToDropWhenOminous);
    }

    public static BuilderImpl Builder() => new();

    //BuilderImpl accumulates trial spawner config fields, maps to vanilla TrialSpawnerConfig.Builder
    public sealed class BuilderImpl
    {
        private int _spawnRange = 4;
        private float _totalMobs = 6.0f;
        private float _simultaneousMobs = 2.0f;
        private float _totalMobsAddedPerPlayer = 2.0f;
        private float _simultaneousMobsAddedPerPlayer = 1.0f;
        private int _ticksBetweenSpawn = 40;
        private WeightedList<SpawnData> _spawnPotentialsDefinition = WeightedList<SpawnData>.Of();
        private WeightedList<ResourceKey<LootTableType>> _lootTablesToEject =
            WeightedList<ResourceKey<LootTableType>>.Builder()
                .Add(LootTableKeys.SpawnerTrialChamberConsumables)
                .Add(LootTableKeys.SpawnerTrialChamberKey)
                .Build();
        private ResourceKey<LootTableType> _itemsToDropWhenOminous = LootTableKeys.SpawnerTrialItemsToDropWhenOminous;

        public BuilderImpl SpawnRange(int spawnRange)
        {
            _spawnRange = spawnRange;
            return this;
        }

        public BuilderImpl TotalMobs(float totalMobs)
        {
            _totalMobs = totalMobs;
            return this;
        }

        public BuilderImpl SimultaneousMobs(float simultaneousMobs)
        {
            _simultaneousMobs = simultaneousMobs;
            return this;
        }

        public BuilderImpl TotalMobsAddedPerPlayer(float totalMobsAddedPerPlayer)
        {
            _totalMobsAddedPerPlayer = totalMobsAddedPerPlayer;
            return this;
        }

        public BuilderImpl SimultaneousMobsAddedPerPlayer(float simultaneousMobsAddedPerPlayer)
        {
            _simultaneousMobsAddedPerPlayer = simultaneousMobsAddedPerPlayer;
            return this;
        }

        public BuilderImpl TicksBetweenSpawn(int ticksBetweenSpawn)
        {
            _ticksBetweenSpawn = ticksBetweenSpawn;
            return this;
        }

        public BuilderImpl SpawnPotentialsDefinition(WeightedList<SpawnData> spawnPotentialsDefinition)
        {
            _spawnPotentialsDefinition = spawnPotentialsDefinition;
            return this;
        }

        public BuilderImpl LootTablesToEject(WeightedList<ResourceKey<LootTableType>> lootTablesToEject)
        {
            _lootTablesToEject = lootTablesToEject;
            return this;
        }

        public BuilderImpl ItemsToDropWhenOminous(ResourceKey<LootTableType> itemsToDropWhenOminous)
        {
            _itemsToDropWhenOminous = itemsToDropWhenOminous;
            return this;
        }

        public TrialSpawnerConfig Build()
            => new(_spawnRange, _totalMobs, _simultaneousMobs, _totalMobsAddedPerPlayer,
                _simultaneousMobsAddedPerPlayer, _ticksBetweenSpawn, _spawnPotentialsDefinition,
                _lootTablesToEject, _itemsToDropWhenOminous);
    }
}

