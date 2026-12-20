using NacreCraft.Game.Advancements.Triggers;
using NacreCraft.Game.Server;
using NacreCraft.Game.Stats;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity.Monster;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Network.Chat;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.World.Entity.Raid;

//Raid a village raid event with waves, boss bar and victory/hero rewards, maps to vanilla net.minecraft.world.entity.raid.Raid
//Spawn-position ticking checks, banner pattern layers and the full raid/boss music client effects are not wired yet
public class Raid
{
    private const int AllowSpawningWithinVillageSecondsThreshold = 7;
    private const int VillageSearchRadius = 32;
    private const int RaidTimeoutTicks = 48000;
    private const int NumSpawnAttempts = 5;
    private const int PostRaidTickLimit = 40;
    private const int DefaultPreRaidTicks = 300;
    public const int MaxNoActionTime = 2400;
    public const int MaxCelebrationTicks = 600;
    private const int OutsideRaidBoundsTimeout = 30;
    public const int DefaultMaxRaidOmenLevel = 5;
    private const int LowMobThreshold = 2;
    private const int HeroOfTheVillageDuration = 48000;
    public const int ValidRaidRadius = 96;
    public const int ValidRaidRadiusSqr = 9216;
    public const int RaidRemovalThresholdSqr = 12544;
    private const int VillageRadiusBuffer = 16;

    private static readonly Component OminousBannerPatternName = Component.Translatable("block.minecraft.ominous_banner");
    private static readonly Component RaidNameComponent = Component.Translatable("event.minecraft.raid");
    private static readonly Component RaidBarVictoryComponent = Component.Translatable("event.minecraft.raid.victory.full");
    private static readonly Component RaidBarDefeatComponent = Component.Translatable("event.minecraft.raid.defeat.full");

    private readonly Dictionary<int, Raider> _groupToLeaderMap = new();
    private readonly Dictionary<int, HashSet<Raider>> _groupRaiderMap = new();
    private readonly HashSet<Guid> _heroesOfTheVillage = new();
    private readonly RandomSource _random = RandomSource.Create();
    private readonly ServerBossEvent _raidEvent;
    private long _ticksActive;
    private BlockPos _center;
    private bool _started;
    private float _totalHealth;
    private int _raidOmenLevel;
    private bool _active;
    private int _groupsSpawned;
    private int _postRaidTicks;
    private int _raidCooldownTicks;
    private readonly int _numGroups;
    private RaidStatus _status;
    private int _celebrationTicks;
    private BlockPos? _waveSpawnPos;

    private enum RaidStatus
    {
        Ongoing,
        Victory,
        Loss,
        Stopped,
    }

    private sealed class RaiderType
    {
        public static readonly RaiderType Vindicator = new(EntityTypes.VINDICATOR, new[] { 0, 0, 2, 0, 1, 4, 2, 5 });
        public static readonly RaiderType Evoker = new(EntityTypes.EVOKER, new[] { 0, 0, 0, 0, 0, 1, 1, 2 });
        public static readonly RaiderType Pillager = new(EntityTypes.PILLAGER, new[] { 0, 4, 3, 3, 4, 4, 4, 2 });
        public static readonly RaiderType Witch = new(EntityTypes.WITCH, new[] { 0, 0, 0, 0, 3, 0, 0, 1 });
        public static readonly RaiderType Ravager = new(EntityTypes.RAVAGER, new[] { 0, 0, 0, 1, 0, 1, 0, 2 });

        public static readonly RaiderType[] All = { Vindicator, Evoker, Pillager, Witch, Ravager };

        public EntityType<object>? EntityType { get; }
        public int[] SpawnsPerWaveBeforeBonus { get; }

        private RaiderType(EntityType<object>? entityType, int[] spawnsPerWaveBeforeBonus)
        {
            EntityType = entityType;
            SpawnsPerWaveBeforeBonus = spawnsPerWaveBeforeBonus;
        }
    }

    public Raid(BlockPos center, Difficulty difficulty)
    {
        _center = center;
        _numGroups = GetNumGroups(difficulty);
        _raidEvent = new ServerBossEvent(RaidNameComponent)
        {
            Color = ServerBossEvent.BossBarColor.Red,
            Overlay = ServerBossEvent.BossBarOverlay.Notched10,
        };
        _active = true;
        _raidCooldownTicks = DefaultPreRaidTicks;
        _raidEvent.Progress = 0f;
        _status = RaidStatus.Ongoing;
    }

    private Raid(BlockPos center, Difficulty difficulty, bool started, bool active, long ticksActive,
        int raidOmenLevel, int groupsSpawned, int raidCooldownTicks, int postRaidTicks, float totalHealth,
        int numGroups, RaidStatus status, IEnumerable<Guid> heroes)
    {
        _center = center;
        _started = started;
        _active = active;
        _ticksActive = ticksActive;
        _raidOmenLevel = raidOmenLevel;
        _groupsSpawned = groupsSpawned;
        _raidCooldownTicks = raidCooldownTicks;
        _postRaidTicks = postRaidTicks;
        _totalHealth = totalHealth;
        _numGroups = numGroups;
        _status = status;
        foreach (var hero in heroes) _heroesOfTheVillage.Add(hero);
        _raidEvent = new ServerBossEvent(RaidNameComponent)
        {
            Color = ServerBossEvent.BossBarColor.Red,
            Overlay = ServerBossEvent.BossBarOverlay.Notched10,
        };
        //difficulty is retained in the signature for parity with the vanilla codec constructor
        _ = difficulty;
    }

    public ServerBossEvent RaidEvent => _raidEvent;

    public bool IsOver() => IsVictory() || IsLoss();

    public bool IsBetweenWaves() => HasFirstWaveSpawned() && GetTotalRaidersAlive() == 0 && _raidCooldownTicks > 0;

    public bool HasFirstWaveSpawned() => _groupsSpawned > 0;

    public bool IsStopped() => _status == RaidStatus.Stopped;

    public bool IsVictory() => _status == RaidStatus.Victory;

    public bool IsLoss() => _status == RaidStatus.Loss;

    public float GetTotalHealth() => _totalHealth;

    public HashSet<Raider> GetAllRaiders()
    {
        var raiders = new HashSet<Raider>();
        foreach (var set in _groupRaiderMap.Values) raiders.UnionWith(set);
        return raiders;
    }

    public bool IsStarted() => _started;

    public int GetGroupsSpawned() => _groupsSpawned;

    public int GetMaxRaidOmenLevel() => DefaultMaxRaidOmenLevel;

    public int GetRaidOmenLevel() => _raidOmenLevel;

    public void SetRaidOmenLevel(int raidOmenLevel) => _raidOmenLevel = raidOmenLevel;

    public bool AbsorbRaidOmen(ServerPlayer player)
    {
        var effect = player.GetEffect(MobEffects.RAID_OMEN);
        if (effect is null) return false;
        _raidOmenLevel += effect.Amplifier + 1;
        _raidOmenLevel = Math.Clamp(_raidOmenLevel, 0, GetMaxRaidOmenLevel());
        if (!HasFirstWaveSpawned())
        {
            player.AwardStat(GameStats.Custom.Get(GameStats.RaidTrigger));
            CriteriaTriggers.RaidOmen.Trigger(player);
        }
        return true;
    }

    public void Stop()
    {
        _active = false;
        _raidEvent.RemoveAllPlayers();
        _status = RaidStatus.Stopped;
    }

    public void Tick(ServerLevel level)
    {
        if (IsStopped()) return;
        if (_status != RaidStatus.Ongoing)
        {
            if (!IsOver()) return;
            _celebrationTicks++;
            if (_celebrationTicks >= MaxCelebrationTicks)
            {
                Stop();
                return;
            }
            if (_celebrationTicks % 20 == 0)
            {
                UpdatePlayers(level);
                _raidEvent.Visible = true;
                if (IsVictory())
                {
                    _raidEvent.Progress = 0f;
                    _raidEvent.Name = RaidBarVictoryComponent;
                    return;
                }
                _raidEvent.Name = RaidBarDefeatComponent;
            }
            return;
        }

        var oldActive = _active;
        _active = level.IsLoaded(_center);
        var difficulty = Difficulty.ByName(level.DifficultyName) ?? Difficulty.Normal;
        if (ReferenceEquals(difficulty, Difficulty.Peaceful))
        {
            Stop();
            return;
        }
        if (oldActive != _active) _raidEvent.Visible = _active;
        if (!_active) return;

        if (!Raids.IsVillage(level, _center)) MoveRaidCenterToNearbyVillageSection(level);
        if (!Raids.IsVillage(level, _center))
        {
            if (_groupsSpawned > 0) _status = RaidStatus.Loss;
            else
            {
                Stop();
                return;
            }
        }

        _ticksActive++;
        if (_ticksActive >= RaidTimeoutTicks)
        {
            Stop();
            return;
        }

        var raidersAlive = GetTotalRaidersAlive();
        if (raidersAlive == 0 && HasMoreWaves())
        {
            if (_raidCooldownTicks > 0)
            {
                var shouldTryToFindSpawnPos = _waveSpawnPos is null && _raidCooldownTicks % 5 == 0;
                if (shouldTryToFindSpawnPos) _waveSpawnPos = GetValidSpawnPos(level);
                if (_raidCooldownTicks == DefaultPreRaidTicks || _raidCooldownTicks % 20 == 0) UpdatePlayers(level);
                _raidCooldownTicks--;
                _raidEvent.Progress = Math.Clamp((DefaultPreRaidTicks - _raidCooldownTicks) / 300f, 0f, 1f);
            }
            else if (_raidCooldownTicks == 0 && _groupsSpawned > 0)
            {
                _raidCooldownTicks = DefaultPreRaidTicks;
                _raidEvent.Name = RaidNameComponent;
                return;
            }
        }

        if (_ticksActive % 20 == 0)
        {
            UpdatePlayers(level);
            UpdateRaiders(level);
            if (raidersAlive > 0 && raidersAlive <= LowMobThreshold)
                _raidEvent.Name = Component.Literal("event.minecraft.raid" + " - " + raidersAlive);
            else
                _raidEvent.Name = RaidNameComponent;
        }

        var soundPlayed = false;
        var attempt = 0;
        while (ShouldSpawnGroup())
        {
            var spawnPos = _waveSpawnPos ?? FindRandomSpawnPos(level, 20);
            if (spawnPos is not null)
            {
                _started = true;
                SpawnGroup(level, spawnPos.Value);
                if (!soundPlayed)
                {
                    PlaySound(level, spawnPos.Value);
                    soundPlayed = true;
                }
            }
            else
            {
                attempt++;
            }
            if (attempt > NumSpawnAttempts)
            {
                Stop();
                break;
            }
        }

        if (IsStarted() && !HasMoreWaves() && raidersAlive == 0)
        {
            if (_postRaidTicks < PostRaidTickLimit)
            {
                _postRaidTicks++;
            }
            else
            {
                _status = RaidStatus.Victory;
                foreach (var heroUuid in _heroesOfTheVillage)
                {
                    if (level.GetEntity(heroUuid) is not LivingEntity hero || hero.IsSpectator()) continue;
                    hero.AddEffect(new MobEffectInstance(MobEffects.HERO_OF_THE_VILLAGE, HeroOfTheVillageDuration,
                        _raidOmenLevel - 1, false, false));
                    if (hero is ServerPlayer playerHero)
                    {
                        playerHero.AwardStat(GameStats.Custom.Get(GameStats.RaidWin));
                        CriteriaTriggers.RaidWin.Trigger(playerHero);
                    }
                }
            }
        }
        SetDirty(level);
    }

    private void UpdatePlayers(ServerLevel level)
    {
        if (Raids.PlayerProvider is null) return;
        var current = new HashSet<Guid>(_raidEvent.Players);
        var newPlayers = Raids.PlayerProvider(level)
            .Where(player => player.IsAlive() && ReferenceEquals(player.Level, level)
                             && ReferenceEquals(Raids.GetRaidAt(level, player.BlockPosition()), this))
            .ToList();
        foreach (var player in newPlayers)
            if (!current.Contains(player.Uuid))
                _raidEvent.AddPlayer(player.Uuid);
        var newIds = newPlayers.Select(player => player.Uuid).ToHashSet();
        foreach (var id in current)
            if (!newIds.Contains(id))
                _raidEvent.RemovePlayer(id);
    }

    private void MoveRaidCenterToNearbyVillageSection(ServerLevel level)
    {
        if (level.PoiManagerOrNull is not { } manager) return;
        var record = manager.FindClosest(Raids.IsVillagePoi, _center, VillageSearchRadius);
        if (record is not null) _center = record.Pos;
    }

    private BlockPos? GetValidSpawnPos(ServerLevel level) => FindRandomSpawnPos(level, 8);

    private bool HasMoreWaves() => HasBonusWave() ? !HasSpawnedBonusWave() : !IsFinalWave();

    private bool IsFinalWave() => GetGroupsSpawned() == _numGroups;

    private bool HasBonusWave() => _raidOmenLevel > 1;

    private bool HasSpawnedBonusWave() => GetGroupsSpawned() > _numGroups;

    private bool ShouldSpawnBonusGroup() => IsFinalWave() && GetTotalRaidersAlive() == 0 && HasBonusWave();

    private void UpdateRaiders(ServerLevel level)
    {
        var toRemove = new HashSet<Raider>();
        foreach (var raiderSet in _groupRaiderMap.Values)
        {
            foreach (var raider in raiderSet)
            {
                var raiderPos = raider.BlockPosition();
                var dx = raiderPos.X - _center.X;
                var dy = raiderPos.Y - _center.Y;
                var dz = raiderPos.Z - _center.Z;
                var distanceSqr = (long)dx * dx + (long)dy * dy + (long)dz * dz;
                if (raider.IsRemoved || !ReferenceEquals(raider.Level, level) || distanceSqr >= RaidRemovalThresholdSqr)
                {
                    toRemove.Add(raider);
                }
                else if (raider.TickCount > 600)
                {
                    if (level.GetEntity(raider.Uuid) is null) toRemove.Add(raider);
                    if (!Raids.IsVillage(level, raiderPos) && raider.GetNoActionTime() > MaxNoActionTime)
                        raider.SetTicksOutsideRaid(raider.GetTicksOutsideRaid() + 1);
                    if (raider.GetTicksOutsideRaid() >= OutsideRaidBoundsTimeout) toRemove.Add(raider);
                }
            }
        }
        foreach (var raider in toRemove)
        {
            RemoveFromRaid(level, raider, true);
            if (raider.IsPatrolLeader()) RemoveLeader(raider.GetWave());
        }
    }

    private void PlaySound(ServerLevel level, BlockPos soundOrigin)
        => level.PlaySound(SoundEvents.RaidHorn, SoundSource.Neutral, soundOrigin, 64f, 1f);

    private void SpawnGroup(ServerLevel level, BlockPos pos)
    {
        var leaderSet = false;
        var groupNumber = _groupsSpawned + 1;
        _totalHealth = 0f;
        var difficulty = Difficulty.ByName(level.DifficultyName) ?? Difficulty.Normal;
        var isBonusGroup = ShouldSpawnBonusGroup();
        foreach (var raiderType in RaiderType.All)
        {
            if (raiderType.EntityType is not { } entityType) continue;
            var numSpawns = GetDefaultNumSpawns(raiderType, groupNumber, isBonusGroup)
                           + GetPotentialBonusSpawns(raiderType, _random, groupNumber, difficulty, isBonusGroup);
            var ravagersSpawned = 0;
            for (var i = 0; i < numSpawns; i++)
            {
                if (entityType.Create(level) is not Raider raider) continue;
                if (!leaderSet && raider.CanBeLeader())
                {
                    raider.SetPatrolLeader(true);
                    SetLeader(groupNumber, raider);
                    leaderSet = true;
                }
                JoinRaid(level, groupNumber, raider, pos, false);
                if (ReferenceEquals(raiderType, RaiderType.Ravager))
                {
                    Raider? ridingRaider = null;
                    if (groupNumber == GetNumGroups(Difficulty.Normal))
                        ridingRaider = EntityTypes.PILLAGER.Create(level) as Raider;
                    else if (groupNumber >= GetNumGroups(Difficulty.Hard))
                        ridingRaider = (ravagersSpawned == 0 ? EntityTypes.EVOKER : EntityTypes.VINDICATOR)
                            .Create(level) as Raider;
                    ravagersSpawned++;
                    if (ridingRaider is not null)
                    {
                        JoinRaid(level, groupNumber, ridingRaider, pos, false);
                        ridingRaider.SetPos(pos.X + 0.5, pos.Y + 1.0, pos.Z + 0.5);
                        ridingRaider.StartRiding(raider, false, false);
                    }
                }
            }
        }
        _waveSpawnPos = null;
        _groupsSpawned++;
        UpdateBossbar();
        SetDirty(level);
    }

    public void JoinRaid(ServerLevel level, int groupNumber, Raider raider, BlockPos? pos, bool exists)
    {
        var added = AddWaveMob(level, groupNumber, raider);
        if (!added) return;
        raider.SetCurrentRaid(this);
        raider.SetWave(groupNumber);
        raider.SetCanJoinRaid(true);
        raider.SetTicksOutsideRaid(0);
        if (!exists && pos is { } spawnPos)
        {
            raider.SetPos(spawnPos.X + 0.5, spawnPos.Y + 1.0, spawnPos.Z + 0.5);
            raider.FinalizeSpawn(level, EntitySpawnReason.EVENT, null);
            raider.ApplyRaidBuffs(level, groupNumber, false);
            raider.OnGround = true;
            level.AddEntity(raider);
        }
    }

    public void UpdateBossbar()
    {
        _raidEvent.Progress = _totalHealth <= 0f ? 0f : Math.Clamp(GetHealthOfLivingRaiders() / _totalHealth, 0f, 1f);
    }

    public float GetHealthOfLivingRaiders()
    {
        var health = 0f;
        foreach (var raiders in _groupRaiderMap.Values)
        foreach (var raider in raiders)
            health += raider.Health;
        return health;
    }

    private bool ShouldSpawnGroup()
        => _raidCooldownTicks == 0 && (_groupsSpawned < _numGroups || ShouldSpawnBonusGroup())
           && GetTotalRaidersAlive() == 0;

    public int GetTotalRaidersAlive()
    {
        var total = 0;
        foreach (var raiders in _groupRaiderMap.Values) total += raiders.Count;
        return total;
    }

    public void RemoveFromRaid(ServerLevel level, Raider raider, bool removeFromTotalHealth)
    {
        if (!_groupRaiderMap.TryGetValue(raider.GetWave(), out var raiders)) return;
        if (!raiders.Remove(raider)) return;
        if (removeFromTotalHealth) _totalHealth -= raider.Health;
        raider.SetCurrentRaid(null);
        UpdateBossbar();
        SetDirty(level);
    }

    private void SetDirty(ServerLevel level) => Raids.Get(level).SetDirty();

    public static ItemStack GetOminousBannerInstance()
    {
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("white_banner"));
        return item is null ? ItemStack.Empty : new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
    }

    public static bool IsOminousBanner(ItemStack stack)
        => !stack.IsEmpty() && stack.GetItem().Id == Identifier.WithDefaultNamespace("white_banner");

    public static ItemStack CreateOminousBottle(int amplifier)
    {
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("ominous_bottle"));
        if (item is null) return ItemStack.Empty;
        var stack = new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
        stack.Set(DataComponents.OMINOUS_BOTTLE_AMPLIFIER,
            new OminousBottleAmplifier(Math.Clamp(amplifier, OminousBottleAmplifier.MinAmplifier,
                OminousBottleAmplifier.MaxAmplifier)));
        return stack;
    }

    public Raider? GetLeader(int wave) => _groupToLeaderMap.TryGetValue(wave, out var leader) ? leader : null;

    private BlockPos? FindRandomSpawnPos(ServerLevel level, int maxTries)
    {
        var secondsRemaining = _raidCooldownTicks / 20;
        var howFar = 0.22f * secondsRemaining - 0.24f;
        var startAngle = _random.NextFloat() * MathF.PI * 2f;
        for (var i = 0; i < maxTries; i++)
        {
            var angle = startAngle + MathF.PI * i / 8f;
            var spawnX = _center.X + Mth.Floor(Mth.Cos(angle) * 32f * howFar) + _random.NextInt(3) * Mth.Floor(howFar);
            var spawnZ = _center.Z + Mth.Floor(Mth.Sin(angle) * 32f * howFar) + _random.NextInt(3) * Mth.Floor(howFar);
            var spawnY = level.GetHeight(Heightmap.Types.WorldSurface, spawnX, spawnZ);
            if (Math.Abs(spawnY - _center.Y) > 96) continue;
            var spawnPos = new BlockPos(spawnX, spawnY, spawnZ);
            if ((Raids.IsVillage(level, spawnPos) && secondsRemaining > AllowSpawningWithinVillageSecondsThreshold)
                || !level.IsLoaded(spawnPos)) continue;
            var state = level.GetBlockState(spawnPos);
            if (state is { IsAir: false }) continue;
            return spawnPos;
        }
        return null;
    }

    private bool AddWaveMob(ServerLevel level, int wave, Raider raider) => AddWaveMob(level, wave, raider, true);

    public bool AddWaveMob(ServerLevel level, int wave, Raider raider, bool updateHealth)
    {
        if (!_groupRaiderMap.TryGetValue(wave, out var raiders))
        {
            raiders = new HashSet<Raider>();
            _groupRaiderMap[wave] = raiders;
        }
        var existingCopy = raiders.FirstOrDefault(r => r.Uuid == raider.Uuid);
        if (existingCopy is not null) raiders.Remove(existingCopy);
        raiders.Add(raider);
        if (updateHealth) _totalHealth += raider.Health;
        UpdateBossbar();
        SetDirty(level);
        return true;
    }

    public void SetLeader(int wave, Raider raider)
    {
        _groupToLeaderMap[wave] = raider;
        var banner = GetOminousBannerInstance();
        if (!banner.IsEmpty()) raider.SetItemSlot(EquipmentSlot.HEAD, banner);
    }

    public void RemoveLeader(int wave) => _groupToLeaderMap.Remove(wave);

    public BlockPos GetCenter() => _center;

    private int GetDefaultNumSpawns(RaiderType type, int wave, bool isBonusWave)
    {
        var index = isBonusWave ? _numGroups : wave;
        if (index < 0 || index >= type.SpawnsPerWaveBeforeBonus.Length) return 0;
        return type.SpawnsPerWaveBeforeBonus[index];
    }

    private int GetPotentialBonusSpawns(RaiderType type, RandomSource random, int wave, Difficulty difficulty,
        bool isBonusWave)
    {
        int bonusSpawns;
        var isEasy = ReferenceEquals(difficulty, Difficulty.Easy);
        var isNormal = ReferenceEquals(difficulty, Difficulty.Normal);
        if (ReferenceEquals(type, RaiderType.Vindicator) || ReferenceEquals(type, RaiderType.Pillager))
            bonusSpawns = isEasy ? random.NextInt(2) : isNormal ? 1 : 2;
        else if (ReferenceEquals(type, RaiderType.Witch))
        {
            if (isEasy || wave <= 2 || wave == 4) return 0;
            bonusSpawns = 1;
        }
        else if (ReferenceEquals(type, RaiderType.Ravager))
        {
            bonusSpawns = isEasy || !isBonusWave ? 0 : 1;
        }
        else
        {
            return 0;
        }
        return bonusSpawns > 0 ? random.NextInt(bonusSpawns + 1) : 0;
    }

    public bool IsActive() => _active;

    public int GetNumGroups(Difficulty difficulty)
    {
        if (ReferenceEquals(difficulty, Difficulty.Peaceful)) return 0;
        if (ReferenceEquals(difficulty, Difficulty.Easy)) return 3;
        if (ReferenceEquals(difficulty, Difficulty.Normal)) return 5;
        if (ReferenceEquals(difficulty, Difficulty.Hard)) return 7;
        return 0;
    }

    public float GetEnchantOdds()
    {
        var level = GetRaidOmenLevel();
        return level switch
        {
            2 => 0.1f,
            3 => 0.25f,
            4 => 0.5f,
            5 => 0.75f,
            _ => 0f,
        };
    }

    public void AddHeroOfTheVillage(NacreCraft.Registry.Entity killer) => _heroesOfTheVillage.Add(killer.Uuid);

    public void SaveTo(CompoundTag tag)
    {
        tag.PutBoolean("started", _started);
        tag.PutBoolean("active", _active);
        tag.PutLong("ticks_active", _ticksActive);
        tag.PutInt("raid_omen_level", _raidOmenLevel);
        tag.PutInt("groups_spawned", _groupsSpawned);
        tag.PutInt("cooldown_ticks", _raidCooldownTicks);
        tag.PutInt("post_raid_ticks", _postRaidTicks);
        tag.PutFloat("total_health", _totalHealth);
        tag.PutInt("group_count", _numGroups);
        tag.PutInt("status", (int)_status);
        tag.PutInt("center_x", _center.X);
        tag.PutInt("center_y", _center.Y);
        tag.PutInt("center_z", _center.Z);
        tag.PutString("heroes", string.Join(";", _heroesOfTheVillage));
    }

    public static Raid Load(CompoundTag tag)
    {
        var center = new BlockPos(tag.GetIntOr("center_x", 0), tag.GetIntOr("center_y", 0),
            tag.GetIntOr("center_z", 0));
        var heroes = tag.GetStringValue("heroes").Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(text => Guid.TryParse(text, out var id) ? id : Guid.Empty)
            .Where(id => id != Guid.Empty);
        var status = Enum.IsDefined(typeof(RaidStatus), tag.GetIntOr("status", 0))
            ? (RaidStatus)tag.GetIntOr("status", 0)
            : RaidStatus.Ongoing;
        return new Raid(center, Difficulty.Normal, tag.GetBooleanOr("started", false),
            tag.GetBooleanOr("active", false), tag.GetLongOr("ticks_active", 0L),
            tag.GetIntOr("raid_omen_level", 0), tag.GetIntOr("groups_spawned", 0),
            tag.GetIntOr("cooldown_ticks", DefaultPreRaidTicks), tag.GetIntOr("post_raid_ticks", 0),
            tag.GetFloatValue("total_health"), tag.GetIntOr("group_count", 5), status, heroes);
    }
}
