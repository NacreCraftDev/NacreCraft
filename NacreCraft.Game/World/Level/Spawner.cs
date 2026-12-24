using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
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
using Player = NacreCraft.Game.World.Entity.Player;
using RegEntity = NacreCraft.Registry.Entity;

namespace NacreCraft.Game.World.Level;

//SpawnData the NBT payload of one spawner spawn, maps to vanilla net.minecraft.world.level.SpawnData
public sealed record SpawnData
{
    public const string EntityTag = "entity";
    private const string CustomSpawnRulesTag = "custom_spawn_rules";
    private const string EquipmentTag = "equipment";

    public static readonly Codec<SpawnData> CODEC =
        Codecs.AsCodec(RecordCodecBuilder.Of3<SpawnData, CompoundTag, Optional<CustomSpawnRules>, Optional<EquipmentTable>>(
            CompoundTag.Codec.FieldOf(EntityTag)
                .ForGetter<SpawnData, CompoundTag>(data => data.EntityToSpawn),
            CustomSpawnRules.CODEC.OptionalFieldOf(CustomSpawnRulesTag)
                .ForGetter<SpawnData, Optional<CustomSpawnRules>>(data => data.SpawnRules is { } rules
                    ? Optional<CustomSpawnRules>.Of(rules)
                    : Optional<CustomSpawnRules>.Empty()),
            EquipmentTable.CODEC.OptionalFieldOf(EquipmentTag)
                .ForGetter<SpawnData, Optional<EquipmentTable>>(data => data.Equipment is { } equipment
                    ? Optional<EquipmentTable>.Of(equipment)
                    : Optional<EquipmentTable>.Empty()),
            (entity, rules, equipment) => new SpawnData(entity,
                rules.IsPresent ? rules.Get() : null,
                equipment.IsPresent ? equipment.Get() : null)));

    //LIST_CODEC weighted spawn potentials list used by TrialSpawnerConfig
    public static readonly Codec<WeightedList<SpawnData>> LIST_CODEC = new WeightedListCodec<SpawnData>(CODEC, false);

    public CompoundTag EntityToSpawn { get; }

    //SpawnRules optional light limits, the member is not named CustomSpawnRules because the nested type owns that name
    public CustomSpawnRules? SpawnRules { get; }

    //Equipment optional equipment table rolled when the mob spawns
    public EquipmentTable? Equipment { get; }

    public SpawnData() : this(new CompoundTag(), null, null)
    {
    }

    public SpawnData(CompoundTag entityToSpawn, CustomSpawnRules? customSpawnRules)
        : this(entityToSpawn, customSpawnRules, null)
    {
    }

    public SpawnData(CompoundTag entityToSpawn, CustomSpawnRules? customSpawnRules, EquipmentTable? equipment)
    {
        //Canonicalize the id field the way vanilla SpawnData does: a parseable id is rewritten canonically, otherwise removed
        if (entityToSpawn.GetString("id") is { } idTag)
        {
            var id = Identifier.TryParse(idTag.Value);
            if (id is not null) entityToSpawn.PutString("id", id.Value.ToString());
            else entityToSpawn.Remove("id");
        }
        EntityToSpawn = entityToSpawn;
        SpawnRules = customSpawnRules;
        Equipment = equipment;
    }

    //CustomSpawnRules light limits a spawned mob must satisfy, maps to vanilla SpawnData.CustomSpawnRules
    public sealed record CustomSpawnRules(InclusiveRange<int> BlockLightLimit, InclusiveRange<int> SkyLightLimit)
    {
        public static readonly InclusiveRange<int> LightRange = new(0, 15);

        //CODEC decodes both limits as inclusive ranges restricted to 0..15, maps to vanilla SpawnData.CustomSpawnRules.CODEC
        public static readonly Codec<CustomSpawnRules> CODEC =
            Codecs.AsCodec(RecordCodecBuilder.Of2<CustomSpawnRules, InclusiveRange<int>, InclusiveRange<int>>(
                InclusiveRange<int>.Codec(Codecs.Int, 0, 15)
                    .OptionalFieldOf("block_light_limit", LightRange)
                    .ForGetter<CustomSpawnRules, InclusiveRange<int>>(rules => rules.BlockLightLimit),
                InclusiveRange<int>.Codec(Codecs.Int, 0, 15)
                    .OptionalFieldOf("sky_light_limit", LightRange)
                    .ForGetter<CustomSpawnRules, InclusiveRange<int>>(rules => rules.SkyLightLimit),
                (blockLight, skyLight) => new CustomSpawnRules(blockLight, skyLight)));

        //IsValidPosition checks both light limits at the spawn position, maps to vanilla isValidPosition
        //Sky light uses the raw local brightness because ServerLevel has no effective sky brightness query yet
        public bool IsValidPosition(BlockPos blockSpawnPos, ServerLevel level)
            => BlockLightLimit.IsValueInRange(level.GetLightValue(LightLayer.Block, blockSpawnPos))
                && SkyLightLimit.IsValueInRange(level.GetMaxLocalRawBrightness(blockSpawnPos));
    }
}

//Spawner mob spawner contract, maps to vanilla net.minecraft.world.level.Spawner
//The hover text helpers are omitted because they need the typed entity data component pipeline
public interface Spawner
{
    void SetEntityId(EntityType<object>? type, RandomSource random);
}

//CustomSpawner per-level custom spawner tick, maps to vanilla net.minecraft.world.level.CustomSpawner
public interface CustomSpawner
{
    void Tick(ServerLevel level, bool spawnEnemies);
}

//BaseSpawner shared spawner state and delay logic, maps to vanilla net.minecraft.world.level.BaseSpawner
public abstract class BaseSpawner
{
    public const string SpawnDataTag = "SpawnData";
    private const int SpawnEvent = 1;
    private const int DefaultSpawnDelay = 20;
    private const int DefaultMinSpawnDelay = 200;
    private const int DefaultMaxSpawnDelay = 800;
    private const int DefaultSpawnCount = 4;
    private const int DefaultMaxNearbyEntities = 6;
    private const int DefaultRequiredPlayerRange = 16;
    private const int DefaultSpawnRange = 4;

    private SpawnData? _nextSpawnData;
    private RegEntity? _displayEntity;
    private double _spin;
    private double _oSpin;

    public SpawnData? NextSpawnData => _nextSpawnData;

    public WeightedList<SpawnData> SpawnPotentials { get; private set; } = WeightedList<SpawnData>.Of();

    public int SpawnDelay { get; private set; } = DefaultSpawnDelay;

    public int MinSpawnDelay { get; private set; } = DefaultMinSpawnDelay;

    public int MaxSpawnDelay { get; private set; } = DefaultMaxSpawnDelay;

    public int SpawnCount { get; private set; } = DefaultSpawnCount;

    public int MaxNearbyEntities { get; private set; } = DefaultMaxNearbyEntities;

    public int RequiredPlayerRange { get; private set; } = DefaultRequiredPlayerRange;

    public int SpawnRange { get; private set; } = DefaultSpawnRange;

    public double Spin => _spin;

    public double OSpin => _oSpin;

    //DisplayEntity the client display entity created from the next spawn data, maps to vanilla displayEntity
    public RegEntity? DisplayEntity => _displayEntity;

    //BroadcastEvent tells the clients this spawner changed, maps to vanilla broadcastEvent
    public abstract void BroadcastEvent(ServerLevel level, BlockPos pos, int id);

    //SetEntityId stores the entity id of the next spawn data, maps to vanilla setEntityId
    public void SetEntityId(EntityType<object>? type, ServerLevel? level, RandomSource random, BlockPos pos)
    {
        if (type is null) return;
        GetOrCreateNextSpawnData(level, random, pos).EntityToSpawn.PutString("id", type.Id.ToString());
    }

    //IsNearPlayer whether a non-spectator player is within the required player range, maps to vanilla isNearPlayer
    public bool IsNearPlayer(ServerLevel level, BlockPos pos)
    {
        var range = RequiredPlayerRange;
        if (range < 0) return true;
        var center = new Vec3(pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5);
        var rangeSqr = (double)range * range;
        foreach (var player in level.GetEntitiesOfClass<Player>(new AABB(
                     center.X - range, center.Y - range, center.Z - range,
                     center.X + range, center.Y + range, center.Z + range)))
        {
            if (player.IsSpectator() || player.IsRemoved) continue;
            if (player.Pos.DistanceToSqr(center) < rangeSqr) return true;
        }
        return false;
    }

    //ServerTick runs one server spawner tick, maps to vanilla BaseSpawner.serverTick
    public void ServerTick(ServerLevel level, BlockPos pos)
    {
        if (!IsNearPlayer(level, pos) || !IsSpawnerBlockEnabled(level)) return;
        if (SpawnDelay == -1) Delay(level, pos);
        if (SpawnDelay > 0)
        {
            SpawnDelay--;
            return;
        }

        var random = level.Random;
        var nextSpawnData = GetOrCreateNextSpawnData(level, random, pos);
        var collision = new LevelCollisionGetter(level, level.MinBuildHeight >> 4,
            (level.MaxBuildHeight - level.MinBuildHeight) >> 4);
        CollisionGetter collisionGetter = collision;
        var spawnedAny = false;
        for (var count = 0; count < SpawnCount; count++)
        {
            var entityType = ResolveEntityType(nextSpawnData.EntityToSpawn);
            if (entityType is null)
            {
                Delay(level, pos);
                return;
            }
            var spawnPos = ReadVec3(nextSpawnData.EntityToSpawn, "Pos") ?? new Vec3(
                pos.X + (random.NextDouble() - random.NextDouble()) * SpawnRange + 0.5,
                pos.Y + random.NextInt(3) - 1,
                pos.Z + (random.NextDouble() - random.NextDouble()) * SpawnRange + 0.5);
            if (!collisionGetter.NoCollision(entityType.GetSpawnAABB(spawnPos.X, spawnPos.Y, spawnPos.Z)))
                continue;
            var spawnBlockPos = new BlockPos(Mth.Floor(spawnPos.X), Mth.Floor(spawnPos.Y), Mth.Floor(spawnPos.Z));
            var difficulty = Difficulty.ByName(level.DifficultyName) ?? Difficulty.Normal;
            if (nextSpawnData.SpawnRules is { } spawnRules)
            {
                if ((!entityType.MobCategory.IsFriendly() && ReferenceEquals(difficulty, Difficulty.Peaceful))
                    || !spawnRules.IsValidPosition(spawnBlockPos, level)) continue;
            }
            else if (!SpawnPlacements.CheckSpawnRules(entityType, level, EntitySpawnReason.SPAWNER, spawnBlockPos,
                         random)) continue;

            var entity = entityType.Create(level);
            if (entity is null)
            {
                Delay(level, pos);
                return;
            }
            entity.Level = level;
            entity.Load(nextSpawnData.EntityToSpawn);
            if (CountNearby(level, pos, entity) >= MaxNearbyEntities)
            {
                Delay(level, pos);
                return;
            }
            entity.SetPos(spawnPos, random.NextFloat() * 360.0f, 0.0f);
            if (entity is Mob mob)
            {
                if ((nextSpawnData.SpawnRules is null
                     && !mob.CheckSpawnRules(level, EntitySpawnReason.SPAWNER))
                    || !mob.CheckSpawnObstruction(level)) continue;
                var hasNoConfiguration = nextSpawnData.EntityToSpawn.Count == 1
                                         && nextSpawnData.EntityToSpawn.GetString("id") is not null;
                if (hasNoConfiguration) mob.FinalizeSpawn(level, EntitySpawnReason.SPAWNER, null);
                if (nextSpawnData.Equipment is { } equipment) mob.Equip(equipment);
            }
            if (!level.AddEntity(entity))
            {
                Delay(level, pos);
                return;
            }
            level.LevelEvent(2004, pos, 0);
            level.GameEvent(entity, GameEvent.EntityPlace, spawnBlockPos);
            if (entity is Mob spawnedMob) spawnedMob.SpawnAnim();
            spawnedAny = true;
        }
        if (spawnedAny) Delay(level, pos);
    }

    //Delay resets the spawn delay and picks the next spawn data, maps to vanilla delay
    protected void Delay(ServerLevel level, BlockPos pos)
    {
        var random = level.Random;
        SpawnDelay = MaxSpawnDelay <= MinSpawnDelay
            ? MinSpawnDelay
            : MinSpawnDelay + random.NextInt(MaxSpawnDelay - MinSpawnDelay);
        var option = SpawnPotentials.GetRandom(random);
        if (option.IsPresent) SetNextSpawnData(level, pos, option.GetOrThrow());
        BroadcastEvent(level, pos, SpawnEvent);
    }

    //ClientTick advances the display rotation and emits smoke/flame particles, maps to vanilla BaseSpawner.clientTick
    public void ClientTick(ServerLevel level, BlockPos pos)
    {
        if (!IsNearPlayer(level, pos))
        {
            _oSpin = _spin;
            return;
        }
        if (_displayEntity is null) return;
        var random = level.Random;
        var x = pos.X + random.NextDouble();
        var y = pos.Y + random.NextDouble();
        var z = pos.Z + random.NextDouble();
        level.SendParticles(ParticleTypes.Smoke.Options, new Vec3(x, y, z), 1);
        level.SendParticles(ParticleTypes.Flame.Options, new Vec3(x, y, z), 1);
        if (SpawnDelay > 0) SpawnDelay--;
        _oSpin = _spin;
        _spin = (_spin + 1000.0 / (SpawnDelay + 200.0)) % 360.0;
    }

    //Load restores spawner fields and codec-backed spawn data, maps to vanilla BaseSpawner.load
    public void Load(ServerLevel? level, BlockPos pos, CompoundTag tag)
    {
        SpawnDelay = tag.Contains("Delay") ? tag.GetShortValue("Delay") : DefaultSpawnDelay;
        if (tag.Contains("SpawnData"))
        {
            var spawnData = tag.Read("SpawnData", SpawnData.CODEC);
            if (spawnData.IsPresent) SetNextSpawnData(level, pos, spawnData.Get());
        }
        if (tag.Contains("SpawnPotentials"))
        {
            var potentials = tag.Read("SpawnPotentials", SpawnData.LIST_CODEC);
            SpawnPotentials = potentials.IsPresent
                ? potentials.Get()
                : WeightedList<SpawnData>.Of(_nextSpawnData ?? new SpawnData());
        }
        else
        {
            SpawnPotentials = WeightedList<SpawnData>.Of(_nextSpawnData ?? new SpawnData());
        }
        MinSpawnDelay = tag.Contains("MinSpawnDelay") ? tag.GetIntValue("MinSpawnDelay") : DefaultMinSpawnDelay;
        MaxSpawnDelay = tag.Contains("MaxSpawnDelay") ? tag.GetIntValue("MaxSpawnDelay") : DefaultMaxSpawnDelay;
        SpawnCount = tag.Contains("SpawnCount") ? tag.GetIntValue("SpawnCount") : DefaultSpawnCount;
        MaxNearbyEntities = tag.Contains("MaxNearbyEntities")
            ? tag.GetIntValue("MaxNearbyEntities")
            : DefaultMaxNearbyEntities;
        RequiredPlayerRange = tag.Contains("RequiredPlayerRange")
            ? tag.GetIntValue("RequiredPlayerRange")
            : DefaultRequiredPlayerRange;
        SpawnRange = tag.Contains("SpawnRange") ? tag.GetIntValue("SpawnRange") : DefaultSpawnRange;
        _displayEntity = null;
    }

    //Save writes every persisted spawner field and the spawn data payloads, maps to vanilla BaseSpawner.save
    public void Save(CompoundTag tag)
    {
        tag.PutShort("Delay", (short)SpawnDelay);
        tag.PutShort("MinSpawnDelay", (short)MinSpawnDelay);
        tag.PutShort("MaxSpawnDelay", (short)MaxSpawnDelay);
        tag.PutShort("SpawnCount", (short)SpawnCount);
        tag.PutShort("MaxNearbyEntities", (short)MaxNearbyEntities);
        tag.PutShort("RequiredPlayerRange", (short)RequiredPlayerRange);
        tag.PutShort("SpawnRange", (short)SpawnRange);
        tag.StoreNullable("SpawnData", SpawnData.CODEC, _nextSpawnData);
        tag.Store("SpawnPotentials", SpawnData.LIST_CODEC, SpawnPotentials);
    }

    //GetOrCreateDisplayEntity builds the client display entity from the next spawn data once, maps to vanilla getOrCreateDisplayEntity
    public RegEntity? GetOrCreateDisplayEntity(ServerLevel level, BlockPos pos)
    {
        if (_displayEntity is not null) return _displayEntity;
        var tag = GetOrCreateNextSpawnData(level, level.Random, pos).EntityToSpawn;
        if (tag.GetString("id") is null) return null;
        var type = ResolveEntityType(tag);
        if (type is null) return null;
        var entity = type.Create(level);
        if (entity is null) return null;
        entity.Level = level;
        entity.Load(tag);
        entity.SetId(-1);
        _displayEntity = entity;
        return entity;
    }

    //OnEventTriggered handles the spawner block event, maps to vanilla onEventTriggered
    public bool OnEventTriggered(int id) => id == SpawnEvent;

    protected virtual void SetNextSpawnData(ServerLevel? level, BlockPos pos, SpawnData nextSpawnData)
        => _nextSpawnData = nextSpawnData;

    private SpawnData GetOrCreateNextSpawnData(ServerLevel? level, RandomSource random, BlockPos pos)
    {
        if (_nextSpawnData is not null) return _nextSpawnData;
        var option = SpawnPotentials.GetRandom(random);
        SetNextSpawnData(level, pos, option.IsPresent ? option.GetOrThrow() : new SpawnData());
        return _nextSpawnData!;
    }

    private static bool IsSpawnerBlockEnabled(ServerLevel level)
    {
        var rules = level.GameRules;
        return rules is null || rules.GetBool(GameRules.SpawnerBlocksWork);
    }

    private int CountNearby(ServerLevel level, BlockPos pos, RegEntity entity)
    {
        var box = new AABB(pos.X, pos.Y, pos.Z, pos.X + 1.0, pos.Y + 1.0, pos.Z + 1.0).Inflate(SpawnRange, SpawnRange, SpawnRange);
        var count = 0;
        foreach (var other in level.GetEntitiesOfClass<RegEntity>(box))
        {
            if (other.IsSpectator() || other.IsRemoved) continue;
            if (!ReferenceEquals(other.Type, entity.Type)) continue;
            count++;
        }
        return count;
    }

    private static EntityType<object>? ResolveEntityType(CompoundTag entityToSpawn)
    {
        var idText = entityToSpawn.GetString("id")?.Value;
        if (string.IsNullOrEmpty(idText)) return null;
        var entityId = Identifier.TryParse(idText);
        if (entityId is null || !BuiltInRegistries.ENTITY_TYPE.ContainsKey(entityId.Value)) return null;
        return BuiltInRegistries.ENTITY_TYPE.GetValue(entityId.Value);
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
}
