using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level.Block.Dispenser;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Game.World.Loot;
using NacreCraft.Game.World.Particle;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using LootTableType = NacreCraft.Game.World.Loot.LootTable;
using RegistryTrialSpawnerConfig = NacreCraft.Registry.TrialSpawnerConfig;
using TrialSpawnerState = NacreCraft.Registry.Enums.TrialSpawnerState;

namespace NacreCraft.Game.World.Level.Block;

//TrialSpawner trial spawner runtime, maps to vanilla net.minecraft.world.level.block.entity.trialspawner.TrialSpawner
public sealed class TrialSpawner
{
    public const int DetectPlayerSpawnBuffer = 40;
    public const int DefaultTargetCooldownLength = 36000;
    public const int DefaultPlayerScanRange = 14;
    public const int MaxMobTrackingDistance = 47;
    public const float SpawningAmbientSoundChance = 0.02f;
    private const double MaxMobTrackingDistanceSqr = MaxMobTrackingDistance * MaxMobTrackingDistance;

    private readonly TrialSpawnerStateData _data = new();
    private FullConfig _config;
    private readonly StateAccessor _stateAccessor;
    private PlayerDetector _playerDetector;
    private readonly PlayerDetector.EntitySelector _entitySelector;
    private bool _overridePeacefulAndMobSpawnRule;

    public TrialSpawner(FullConfig config, StateAccessor stateAccessor, PlayerDetector playerDetector,
        PlayerDetector.EntitySelector entitySelector)
    {
        _config = config;
        _stateAccessor = stateAccessor;
        _playerDetector = playerDetector;
        _entitySelector = entitySelector;
    }

    public TrialSpawnerConfig ActiveConfig => IsOminous
        ? TrialSpawnerConfig.Resolve(_config.Ominous)
        : TrialSpawnerConfig.Resolve(_config.Normal);

    public TrialSpawnerConfig NormalConfig => TrialSpawnerConfig.Resolve(_config.Normal);
    public TrialSpawnerConfig OminousConfig => TrialSpawnerConfig.Resolve(_config.Ominous);

    public FullConfig ConfigValue => _config;

    public bool IsOminous { get; private set; }

    public PlayerDetector PlayerDetectorValue => _playerDetector;

    public PlayerDetector GetPlayerDetector() => _playerDetector;

    public PlayerDetector.EntitySelector EntitySelector => _entitySelector;

    public PlayerDetector.EntitySelector GetEntitySelector() => _entitySelector;

    public TrialSpawnerStateData GetStateData() => _data;

    public TrialSpawnerState GetState() => _stateAccessor.GetState();

    public void SetState(ServerLevel level, TrialSpawnerState state) => _stateAccessor.SetState(level, state);

    public void MarkUpdated() => _stateAccessor.MarkUpdated();

    public int GetTargetCooldownLength() => _config.TargetCooldownLength;

    public int GetRequiredPlayerRange() => _config.RequiredPlayerRange;

    public void Load(CompoundTag tag)
    {
        _data.Load(tag);
        var loadedConfig = tag.Read(FullConfig.MAP_CODEC, CreateRegistryOps());
        _config = loadedConfig.IsPresent ? loadedConfig.Get() : FullConfig.DEFAULT;
    }

    public void Store(CompoundTag tag)
    {
        _data.Save(tag);
        tag.Store(FullConfig.MAP_CODEC, CreateRegistryOps(), _config);
    }

    private static RegistryOps<Tag> CreateRegistryOps()
        => new(NbtOps.Instance, BuiltInRegistries.CreateRegistryAccess());

    public bool CanSpawnInLevel(ServerLevel level)
    {
        var rules = level.GameRules;
        if (rules is not null && !rules.GetBool(GameRules.SpawnerBlocksWork)) return false;
        if (_overridePeacefulAndMobSpawnRule) return true;
        var difficulty = Difficulty.ByName(level.DifficultyName) ?? Difficulty.Normal;
        if (ReferenceEquals(difficulty, Difficulty.Peaceful)) return false;
        return rules is null || rules.GetBool(GameRules.SpawnMobs);
    }

    public void ApplyOminous(ServerLevel level, BlockPos spawnerPos)
    {
        var state = level.GetBlockState(spawnerPos);
        if (state is null) return;
        level.SetBlock(spawnerPos, state.Value.SetValue(TrialSpawnerBlock.OminousProperty, true), 3);
        level.LevelEvent(LevelEvent.ParticlesTrialSpawnerBecomeOminous, spawnerPos, 1);
        IsOminous = true;
        _data.ResetAfterBecomingOminous(this, level);
    }

    public void RemoveOminous(ServerLevel level, BlockPos spawnerPos)
    {
        var state = level.GetBlockState(spawnerPos);
        if (state is not null)
            level.SetBlock(spawnerPos, state.Value.SetValue(TrialSpawnerBlock.OminousProperty, false), 3);
        IsOminous = false;
    }

    public Guid? SpawnMob(ServerLevel level, BlockPos spawnerPos)
    {
        var random = level.Random;
        var nextSpawnData = _data.GetOrCreateNextSpawnData(this, random);
        var entityType = ResolveEntityType(nextSpawnData.EntityToSpawn);
        if (entityType is null) return null;
        var config = ActiveConfig;
        var spawnPos = ReadVec3(nextSpawnData.EntityToSpawn, "Pos") ?? new Vec3(
            spawnerPos.X + (random.NextDouble() - random.NextDouble()) * config.SpawnRange + 0.5,
            spawnerPos.Y + random.NextInt(3) - 1,
            spawnerPos.Z + (random.NextDouble() - random.NextDouble()) * config.SpawnRange + 0.5);

        var collision = new LevelCollisionGetter(level, level.MinBuildHeight >> 4,
            (level.MaxBuildHeight - level.MinBuildHeight) >> 4);
        CollisionGetter collisionGetter = collision;
        if (!collisionGetter.NoCollision(entityType.GetSpawnAABB(spawnPos.X, spawnPos.Y, spawnPos.Z))) return null;
        if (!PlayerDetector.InLineOfSight(level, Vec3.AtCenterOf(spawnerPos), spawnPos)) return null;

        var spawnBlockPos = PlayerDetector.BlockPosContaining(spawnPos);
        if (!SpawnPlacements.CheckSpawnRules(entityType, level, EntitySpawnReason.TRIAL_SPAWNER, spawnBlockPos,
                level.Random)) return null;
        if (nextSpawnData.SpawnRules is { } rules && !rules.IsValidPosition(spawnBlockPos, level)) return null;

        var entity = entityType.Create(level);
        if (entity is null) return null;
        entity.Level = level;
        entity.Load(nextSpawnData.EntityToSpawn);
        entity.SetPos(spawnPos, random.NextFloat() * 360.0f, 0.0f);

        if (entity is Mob mob)
        {
            if (!mob.CheckSpawnObstruction(level)) return null;
            var hasNoConfiguration = nextSpawnData.EntityToSpawn.Count == 1
                                     && nextSpawnData.EntityToSpawn.GetString("id") is not null;
            if (hasNoConfiguration) mob.FinalizeSpawn(level, EntitySpawnReason.TRIAL_SPAWNER, null);
            mob.SetPersistenceRequired();
            if (nextSpawnData.Equipment is { } equipment) mob.Equip(equipment);
        }

        if (!level.AddEntity(entity)) return null;
        var flame = IsOminous ? FlameParticle.Ominous : FlameParticle.Normal;
        level.LevelEvent(LevelEvent.ParticlesTrialSpawnerSpawn, spawnerPos, flame.Encode());
        level.LevelEvent(LevelEvent.ParticlesTrialSpawnerSpawnMobAt, spawnBlockPos, flame.Encode());
        level.GameEvent(entity, GameEvent.EntityPlace, spawnBlockPos);
        return entity.Uuid;
    }

    private static EntityType<object>? ResolveEntityType(CompoundTag entityToSpawn)
    {
        var idText = entityToSpawn.GetString("id")?.Value;
        if (string.IsNullOrEmpty(idText)) return null;
        var entityId = Identifier.TryParse(idText);
        if (entityId is null || !BuiltInRegistries.ENTITY_TYPE.ContainsKey(entityId.Value)) return null;
        return BuiltInRegistries.ENTITY_TYPE.GetValue(entityId.Value);
    }

    //LoadEntity creates a display entity from a spawn data payload without adding it to the world
    internal static NacreCraft.Registry.Entity? LoadEntity(CompoundTag tag, ServerLevel level)
    {
        var type = ResolveEntityType(tag);
        if (type is null) return null;
        var entity = type.Create(level);
        if (entity is null) return null;
        entity.Level = level;
        entity.Load(tag);
        return entity;
    }

    private static Vec3? ReadVec3(CompoundTag tag, string key)
    {
        var list = tag.GetList(key);
        if (list is not { Count: 3 }) return null;
        var x = ReadNumber(list, 0);
        var y = ReadNumber(list, 1);
        var z = ReadNumber(list, 2);
        return x is null || y is null || z is null ? null : new Vec3(x.Value, y.Value, z.Value);
    }

    private static double? ReadNumber(ListTag list, int index)
        => list.GetDouble(index)?.Value
           ?? list.GetFloat(index)?.Value
           ?? list.GetInt(index)?.Value
           ?? list.GetLong(index)?.Value;

    public void EjectReward(ServerLevel level, BlockPos pos, ResourceKey<LootTableType> ejectingLootTable)
    {
        var table = LootTables.Active.Get(ejectingLootTable.Identifier);
        if (table is null) return;
        var parameters = new LootParams.Builder(level).Create(LootContextParamSets.Empty);
        var lootDrops = table.GetRandomItems(parameters);
        if (lootDrops.Count == 0) return;
        foreach (var item in lootDrops)
            DefaultDispenseItemBehavior.SpawnItem(level, item, 2, Direction.Up,
                Vec3.AtBottomCenterOf(pos).Add(0.0, 1.2, 0.0));
        level.LevelEvent(LevelEvent.AnimationTrialSpawnerEjectItem, pos, 0);
    }

    public void TickServer(ServerLevel level, BlockPos spawnerPos, bool isOminous)
    {
        IsOminous = isOminous;
        var currentState = GetState();
        var removedAny = false;
        foreach (var mobId in _data.CurrentMobs.ToList())
        {
            if (!ShouldMobBeUntracked(level, spawnerPos, mobId)) continue;
            _data.CurrentMobs.Remove(mobId);
            removedAny = true;
        }
        if (removedAny) _data.NextMobSpawnsAt = level.GameTime + ActiveConfig.TicksBetweenSpawn;
        var nextState = currentState.TickAndGetNext(spawnerPos, this, level);
        if (nextState != currentState) SetState(level, nextState);
    }

    private static bool ShouldMobBeUntracked(ServerLevel level, BlockPos spawnerPos, Guid id)
    {
        if (level.GetEntity(id) is not { } entity) return true;
        if (!entity.IsAlive()) return true;
        if (entity.Level is not ServerLevel entityLevel || !Equals(entityLevel.Dimension, level.Dimension)) return true;
        var distanceSqr = Vec3.AtCenterOf(entity.BlockPosition())
            .DistanceToSqr(Vec3.AtCenterOf(spawnerPos));
        return distanceSqr > MaxMobTrackingDistanceSqr;
    }

    //TickClient advances display spin, ambient sounds and state particles, used by render/client tick and verification harnesses
    public void TickClient(ServerLevel level, BlockPos spawnerPos, bool isOminous)
    {
        var currentState = GetState();
        currentState.EmitParticles(level, spawnerPos, isOminous);
        if (currentState.HasSpinningMob())
        {
            var spawnDelay = Math.Max(0L, _data.NextMobSpawnsAt - level.GameTime);
            _data.OSpin = _data.Spin;
            _data.Spin = (_data.Spin + currentState.SpinningMobSpeed() / (spawnDelay + 200.0)) % 360.0;
        }
        if (!currentState.IsCapableOfSpawning()) return;
        var random = level.Random;
        if (random.NextFloat() <= SpawningAmbientSoundChance)
        {
            var ambientSound = isOminous ? SoundEvents.TrialSpawnerAmbientOminous : SoundEvents.TrialSpawnerAmbient;
            level.PlaySound(ambientSound, SoundSource.Blocks, spawnerPos,
                random.NextFloat() * 0.25f + 0.75f, random.NextFloat() + 0.5f);
        }
    }

    public static void AddSpawnParticles(ServerLevel level, BlockPos pos, RandomSource random,
        SimpleParticleType particleType)
    {
        var center = Vec3.AtCenterOf(pos);
        var spread = new Vec3(1.0, 1.0, 1.0);
        level.SendParticles(ParticleTypes.Smoke.Options, center, spread, 0.0f, 20);
        level.SendParticles(particleType.Options, center, spread, 0.0f, 20);
    }

    public static void AddBecomeOminousParticles(ServerLevel level, BlockPos pos, RandomSource random)
    {
        var center = Vec3.AtCenterOf(pos);
        level.SendParticles(ParticleTypes.TrialOmen.Options, center, new Vec3(1.0, 1.0, 1.0), 0.02f, 20);
        level.SendParticles(ParticleTypes.SoulFireFlame.Options, center, new Vec3(1.0, 1.0, 1.0), 0.02f, 20);
    }

    public static void AddDetectPlayerParticles(ServerLevel level, BlockPos pos, RandomSource random, int data,
        ParticleOptions type)
    {
        var count = 30 + Math.Min(data, 10) * 5;
        var center = new Vec3(pos.X + 0.5, pos.Y + 0.1, pos.Z + 0.5);
        level.SendParticles(type, center, new Vec3(0.65, 0.8, 0.65), 0.0f, count);
    }

    public static void AddEjectItemParticles(ServerLevel level, BlockPos pos, RandomSource random)
    {
        var center = new Vec3(pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5);
        level.SendParticles(ParticleTypes.SmallFlame.Options, center, new Vec3(0.1, 0.1, 0.1), 0.02f, 20);
        level.SendParticles(ParticleTypes.Smoke.Options, center, new Vec3(0.1, 0.1, 0.1), 0.02f, 20);
    }

    public void OverrideEntityToSpawn(EntityType<object> type, ServerLevel level)
    {
        _data.Reset();
        _config = _config.OverrideEntity(type);
        SetState(level, TrialSpawnerState.inactive);
    }

    public void SetPlayerDetector(PlayerDetector playerDetector) => _playerDetector = playerDetector;

    public void OverridePeacefulAndMobSpawnRule() => _overridePeacefulAndMobSpawnRule = true;

    public enum FlameParticle
    {
        Normal = 0,
        Ominous = 1,
    }

    public static class FlameParticles
    {
        public static SimpleParticleType ParticleType(FlameParticle particle)
            => particle == FlameParticle.Ominous ? ParticleTypes.SoulFireFlame : ParticleTypes.Flame;

        public static FlameParticle Decode(int data)
        {
            var values = Enum.GetValues<FlameParticle>();
            return data >= 0 && data < values.Length ? values[data] : FlameParticle.Normal;
        }
    }

    public interface StateAccessor
    {
        void SetState(ServerLevel level, TrialSpawnerState state);
        TrialSpawnerState GetState();
        void MarkUpdated();
    }

    //FullConfig the normal and ominous configs plus cooldown/range fields, maps to vanilla TrialSpawner.FullConfig
    public sealed record FullConfig(
        Holder<RegistryTrialSpawnerConfig> Normal,
        Holder<RegistryTrialSpawnerConfig> Ominous,
        int TargetCooldownLength,
        int RequiredPlayerRange)
    {
        public static readonly Holder<RegistryTrialSpawnerConfig> DefaultConfigHolder =
            Holder<RegistryTrialSpawnerConfig>.Direct(TrialSpawnerConfig.DEFAULT);

        public static readonly FullConfig DEFAULT = new(DefaultConfigHolder, DefaultConfigHolder,
            TrialSpawner.DefaultTargetCooldownLength, TrialSpawner.DefaultPlayerScanRange);

        public static readonly MapCodec<FullConfig> MAP_CODEC =
            RecordCodecBuilder.Of4<FullConfig, Holder<RegistryTrialSpawnerConfig>,
                Holder<RegistryTrialSpawnerConfig>, int, int>(
                TrialSpawnerConfig.CODEC.OptionalFieldOf("normal_config", DefaultConfigHolder)
                    .ForGetter<FullConfig, Holder<RegistryTrialSpawnerConfig>>(config => config.Normal),
                TrialSpawnerConfig.CODEC.OptionalFieldOf("ominous_config", DefaultConfigHolder)
                    .ForGetter<FullConfig, Holder<RegistryTrialSpawnerConfig>>(config => config.Ominous),
                ExtraCodecs.NonNegativeInt.OptionalFieldOf("target_cooldown_length", TrialSpawner.DefaultTargetCooldownLength)
                    .ForGetter<FullConfig, int>(config => config.TargetCooldownLength),
                ExtraCodecs.IntRange(1, 128).OptionalFieldOf("required_player_range", TrialSpawner.DefaultPlayerScanRange)
                    .ForGetter<FullConfig, int>(config => config.RequiredPlayerRange),
                (normal, ominous, targetCooldownLength, requiredPlayerRange) =>
                    new FullConfig(normal, ominous, targetCooldownLength, requiredPlayerRange));

        public FullConfig OverrideEntity(EntityType<object> type)
            => new(
                Holder<RegistryTrialSpawnerConfig>.Direct(TrialSpawnerConfig.Resolve(Normal).WithSpawning(type)),
                Holder<RegistryTrialSpawnerConfig>.Direct(TrialSpawnerConfig.Resolve(Ominous).WithSpawning(type)),
                TargetCooldownLength, RequiredPlayerRange);
    }
}

//TrialSpawnerFlameParticleExtensions encodes the flame particle variant sent as level event data
public static class TrialSpawnerFlameParticleExtensions
{
    public static int Encode(this TrialSpawner.FlameParticle particle) => (int)particle;
}
