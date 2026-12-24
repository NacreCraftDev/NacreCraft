using System.Buffers.Binary;
using NacreCraft.Codec;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Loot;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using LootTableType = NacreCraft.Game.World.Loot.LootTable;
using TrialSpawnerState = NacreCraft.Registry.Enums.TrialSpawnerState;

namespace NacreCraft.Game.World.Level.Block;

//TrialSpawnerStateData mutable per-spawner runtime state, maps to vanilla net.minecraft.world.level.block.entity.trialspawner.TrialSpawnerStateData
public sealed class TrialSpawnerStateData
{
    public const string TagSpawnData = "spawn_data";
    public const string TagNextMobSpawnsAt = "next_mob_spawns_at";
    public const string TagRegisteredPlayers = "registered_players";
    public const string TagCurrentMobs = "current_mobs";
    public const string TagCooldownEndsAt = "cooldown_ends_at";
    public const string TagTotalMobsSpawned = "total_mobs_spawned";
    public const string TagEjectingLootTable = "ejecting_loot_table";

    private const int DelayBetweenPlayerScans = 20;
    private const int TrialOmenPerBadOmenLevel = 18000;

    private NacreCraft.Registry.Entity? _displayEntity;
    private WeightedList<ItemStack>? _dispensing;

    public long CooldownEndsAt { get; set; }
    public long NextMobSpawnsAt { get; set; }
    public int TotalMobsSpawned { get; set; }
    public double Spin { get; internal set; }
    public double OSpin { get; internal set; }
    public HashSet<Guid> DetectedPlayers { get; } = new();
    public HashSet<Guid> CurrentMobs { get; } = new();
    public SpawnData? NextSpawnData { get; set; }
    public ResourceKey<LootTableType>? EjectingLootTable { get; set; }

    public void Load(CompoundTag tag)
    {
        ReadUuidSet(tag.GetList(TagRegisteredPlayers), DetectedPlayers);
        ReadUuidSet(tag.GetList(TagCurrentMobs), CurrentMobs);
        CooldownEndsAt = tag.GetLongOr(TagCooldownEndsAt, 0L);
        NextMobSpawnsAt = tag.GetLongOr(TagNextMobSpawnsAt, 0L);
        TotalMobsSpawned = tag.GetIntOr(TagTotalMobsSpawned, 0);
        var spawnData = tag.Read(TagSpawnData, SpawnData.CODEC);
        NextSpawnData = spawnData.IsPresent ? spawnData.Get() : null;
        var lootTableText = tag.GetString(TagEjectingLootTable)?.Value;
        EjectingLootTable = lootTableText is not null && Identifier.TryParse(lootTableText) is { } lootTableId
            ? ResourceKey<LootTableType>.Create(LootTableType.RegistryKey, lootTableId)
            : null;
    }

    public void Save(CompoundTag tag)
    {
        tag.Put(TagRegisteredPlayers, WriteUuidSet(DetectedPlayers));
        tag.Put(TagCurrentMobs, WriteUuidSet(CurrentMobs));
        tag.PutLong(TagCooldownEndsAt, CooldownEndsAt);
        tag.PutLong(TagNextMobSpawnsAt, NextMobSpawnsAt);
        tag.PutInt(TagTotalMobsSpawned, TotalMobsSpawned);
        if (NextSpawnData is { } spawnData) tag.Store(TagSpawnData, SpawnData.CODEC, spawnData);
        if (EjectingLootTable is { } lootTable)
            tag.PutString(TagEjectingLootTable, lootTable.Identifier.ToString());
    }

    public void Reset()
    {
        CurrentMobs.Clear();
        NextSpawnData = null;
        _displayEntity = null;
        ResetStatistics();
    }

    public void ResetStatistics()
    {
        DetectedPlayers.Clear();
        TotalMobsSpawned = 0;
        NextMobSpawnsAt = 0L;
        CooldownEndsAt = 0L;
    }

    public bool HasMobToSpawn(TrialSpawner trialSpawner, RandomSource random)
    {
        var hasNextMobToSpawn = GetOrCreateNextSpawnData(trialSpawner, random).EntityToSpawn.GetString("id")?.Value is not null;
        return hasNextMobToSpawn || !trialSpawner.ActiveConfig.SpawnPotentialsDefinition.IsEmpty();
    }

    public bool HasFinishedSpawningAllMobs(TrialSpawnerConfig config, int additionalPlayers)
        => TotalMobsSpawned >= config.CalculateTargetTotalMobs(additionalPlayers);

    public bool HaveAllCurrentMobsDied() => CurrentMobs.Count == 0;

    public bool IsReadyToSpawnNextMob(ServerLevel level, TrialSpawnerConfig config, int additionalPlayers)
        => level.GameTime >= NextMobSpawnsAt
           && CurrentMobs.Count < config.CalculateTargetSimultaneousMobs(additionalPlayers);

    public int CountAdditionalPlayers(BlockPos pos) => Math.Max(0, DetectedPlayers.Count - 1);

    public void TryDetectPlayers(ServerLevel level, BlockPos pos, TrialSpawner trialSpawner)
    {
        var isThrottled = (pos.AsLong() + level.GameTime) % DelayBetweenPlayerScans != 0;
        if (isThrottled) return;
        if (trialSpawner.GetState() == TrialSpawnerState.cooldown && trialSpawner.IsOminous) return;

        var inLineOfSightPlayers = trialSpawner.PlayerDetectorValue.Detect(level, trialSpawner.EntitySelector,
            pos, trialSpawner.GetRequiredPlayerRange(), true);
        bool becameOminous;
        if (trialSpawner.IsOminous || inLineOfSightPlayers.Count == 0)
        {
            becameOminous = false;
        }
        else
        {
            var playerWithOminousEffect = FindPlayerWithOminousEffect(level, inLineOfSightPlayers);
            if (playerWithOminousEffect is { } found)
            {
                if (IsSameEffect(found.Effect, MobEffects.BAD_OMEN))
                    TransformBadOmenIntoTrialOmen(found.Player);
                level.LevelEvent(LevelEvent.ParticlesTrialSpawnerBecomeOminous,
                    PlayerDetector.BlockPosContaining(found.Player.GetEyePosition()), 0);
                trialSpawner.ApplyOminous(level, pos);
            }
            becameOminous = playerWithOminousEffect is not null;
        }

        if (trialSpawner.GetState() == TrialSpawnerState.cooldown && !becameOminous) return;
        var isSearchingForFirstPlayer = DetectedPlayers.Count == 0;
        var listDetect = isSearchingForFirstPlayer
            ? inLineOfSightPlayers
            : trialSpawner.PlayerDetectorValue.Detect(level, trialSpawner.EntitySelector, pos,
                trialSpawner.GetRequiredPlayerRange(), false);

        var added = false;
        foreach (var playerId in listDetect)
            if (DetectedPlayers.Add(playerId))
                added = true;
        if (!added) return;
        NextMobSpawnsAt = Math.Max(level.GameTime + 40L, NextMobSpawnsAt);
        if (becameOminous) return;
        var eventId = trialSpawner.IsOminous
            ? LevelEvent.ParticlesTrialSpawnerDetectPlayerOminous
            : LevelEvent.ParticlesTrialSpawnerDetectPlayer;
        level.LevelEvent(eventId, pos, DetectedPlayers.Count);
    }

    private static bool IsSameEffect(Holder<NacreCraft.Registry.MobEffect> left, Holder<NacreCraft.Registry.MobEffect> right)
        => ReferenceEquals(left, right) || left.UnwrapKey() == right.UnwrapKey();

    private static (Player Player, Holder<NacreCraft.Registry.MobEffect> Effect)? FindPlayerWithOminousEffect(
        ServerLevel level, IReadOnlyList<Guid> inLineOfSightPlayers)
    {
        Player? playerWithBadOmen = null;
        foreach (var playerUuid in inLineOfSightPlayers)
        {
            if (level.GetEntity(playerUuid) is not Player player) continue;
            if (player.HasEffect(MobEffects.TRIAL_OMEN)) return (player, MobEffects.TRIAL_OMEN);
            if (player.HasEffect(MobEffects.BAD_OMEN)) playerWithBadOmen = player;
        }
        return playerWithBadOmen is not null ? (playerWithBadOmen, MobEffects.BAD_OMEN) : null;
    }

    public void ResetAfterBecomingOminous(TrialSpawner trialSpawner, ServerLevel level)
    {
        foreach (var mobId in CurrentMobs.ToList())
        {
            if (level.GetEntity(mobId) is not { } entity) continue;
            level.LevelEvent(LevelEvent.ParticlesTrialSpawnerSpawnMobAt, entity.BlockPosition(),
                TrialSpawner.FlameParticle.Normal.Encode());
            if (entity is Mob mob) mob.DropPreservedEquipment(level);
            entity.Discard();
        }
        if (!trialSpawner.OminousConfig.SpawnPotentialsDefinition.IsEmpty()) NextSpawnData = null;
        TotalMobsSpawned = 0;
        CurrentMobs.Clear();
        NextMobSpawnsAt = level.GameTime + trialSpawner.OminousConfig.TicksBetweenSpawn;
        trialSpawner.MarkUpdated();
        CooldownEndsAt = level.GameTime + trialSpawner.OminousConfig.TicksBetweenItemSpawners();
    }

    private static void TransformBadOmenIntoTrialOmen(Player player)
    {
        var badOmen = player.GetEffect(MobEffects.BAD_OMEN);
        if (badOmen is null) return;
        var amplifier = badOmen.Amplifier + 1;
        var duration = TrialOmenPerBadOmenLevel * amplifier;
        player.RemoveEffect(MobEffects.BAD_OMEN);
        player.AddEffect(new MobEffectInstance(MobEffects.TRIAL_OMEN, duration, 0, false, true));
    }

    public bool IsReadyToOpenShutter(ServerLevel level, float delayBeforeOpen, int targetCooldownLength)
    {
        var cooldownStartedAt = CooldownEndsAt - targetCooldownLength;
        return level.GameTime >= cooldownStartedAt + delayBeforeOpen;
    }

    public bool IsReadyToEjectItems(ServerLevel level, float timeBetweenEjections, int targetCooldownLength)
    {
        var cooldownStartedAt = CooldownEndsAt - targetCooldownLength;
        return (level.GameTime - cooldownStartedAt) % timeBetweenEjections == 0.0f;
    }

    public bool IsCooldownFinished(ServerLevel level) => level.GameTime >= CooldownEndsAt;

    public SpawnData GetOrCreateNextSpawnData(TrialSpawner trialSpawner, RandomSource random)
    {
        if (NextSpawnData is not null) return NextSpawnData;
        var spawnPotentials = trialSpawner.ActiveConfig.SpawnPotentialsDefinition;
        SpawnData? selected = null;
        if (!spawnPotentials.IsEmpty())
        {
            var option = spawnPotentials.GetRandom(random);
            if (option.IsPresent) selected = option.GetOrThrow();
        }
        NextSpawnData = selected ?? new SpawnData();
        trialSpawner.MarkUpdated();
        return NextSpawnData;
    }

    public NacreCraft.Registry.Entity? GetOrCreateDisplayEntity(TrialSpawner trialSpawner, ServerLevel level, TrialSpawnerState state)
    {
        if (!state.HasSpinningMob()) return null;
        if (_displayEntity is not null) return _displayEntity;
        var entityToSpawn = GetOrCreateNextSpawnData(trialSpawner, level.Random).EntityToSpawn;
        if (entityToSpawn.GetString("id") is not null)
            _displayEntity = TrialSpawner.LoadEntity(entityToSpawn, level);
        return _displayEntity;
    }

    public CompoundTag GetUpdateTag(TrialSpawnerState state)
    {
        var tag = new CompoundTag();
        if (state == TrialSpawnerState.active) tag.PutLong(TagNextMobSpawnsAt, NextMobSpawnsAt);
        if (NextSpawnData is { } spawnData) tag.Store(TagSpawnData, SpawnData.CODEC, spawnData);
        return tag;
    }

    public WeightedList<ItemStack> GetDispensingItems(ServerLevel level, TrialSpawnerConfig config, BlockPos pos)
    {
        if (_dispensing is not null) return _dispensing;
        var lootTable = LootTables.Active.Get(config.ItemsToDropWhenOminous.Identifier);
        if (lootTable is null) return WeightedList<ItemStack>.Of();
        var parameters = new LootParams.Builder(level).Create(LootContextParamSets.Empty);
        var seed = level.GetSeed() + LowResolutionPosition(pos);
        var lootDrops = lootTable.GetRandomItems(parameters, seed);
        if (lootDrops.Count == 0) return WeightedList<ItemStack>.Of();
        var builder = WeightedList<ItemStack>.Builder();
        foreach (var drop in lootDrops)
            builder.Add(drop.CopyWithCount(1), drop.GetCount());
        _dispensing = builder.Build();
        return _dispensing;
    }

    private static long LowResolutionPosition(BlockPos pos)
    {
        var lowResolutionPosition = new BlockPos(
            Mth.Floor(pos.X / 30.0f), Mth.Floor(pos.Y / 20.0f), Mth.Floor(pos.Z / 30.0f));
        return lowResolutionPosition.AsLong();
    }

    //WriteUuidSet serializes UUIDs as a list of 4-int arrays, matching vanilla UUIDUtil.CODEC_SET in NBT
    private static ListTag WriteUuidSet(IEnumerable<Guid> uuids)
    {
        var list = new ListTag();
        foreach (var uuid in uuids)
            list.Add(new IntArrayTag(UuidToIntArray(uuid)));
        return list;
    }

    //ReadUuidSet reads the 4-int array list form, clearing the target set first
    private static void ReadUuidSet(ListTag? list, HashSet<Guid> output)
    {
        output.Clear();
        if (list is null) return;
        for (var i = 0; i < list.Count; i++)
        {
            var array = list.GetIntArray(i);
            if (array is not null && IntArrayToUuid(array.Value) is { } uuid) output.Add(uuid);
        }
    }

    private static int[] UuidToIntArray(Guid uuid)
    {
        Span<byte> bytes = stackalloc byte[16];
        uuid.TryWriteBytes(bytes, bigEndian: true, out _);
        var result = new int[4];
        for (var i = 0; i < 4; i++)
            result[i] = BinaryPrimitives.ReadInt32BigEndian(bytes.Slice(i * 4, 4));
        return result;
    }

    private static Guid? IntArrayToUuid(int[] value)
    {
        if (value.Length != 4) return null;
        Span<byte> bytes = stackalloc byte[16];
        for (var i = 0; i < 4; i++)
            BinaryPrimitives.WriteInt32BigEndian(bytes.Slice(i * 4, 4), value[i]);
        return new Guid(bytes, bigEndian: true);
    }
}
