using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Particle;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using TrialSpawnerState = NacreCraft.Registry.Enums.TrialSpawnerState;

namespace NacreCraft.Game.World.Level.Block;

//TrialSpawnerStateExtensions state machine and particle behavior for the existing registry enum, maps to vanilla TrialSpawnerState
public static class TrialSpawnerStateExtensions
{
    public const float DelayBeforeEjectAfterKillingLastMob = 40.0f;
    public const float TimeBetweenEachEjection = 30.0f;

    public static int LightLevel(this TrialSpawnerState state) => state switch
    {
        TrialSpawnerState.inactive => 0,
        TrialSpawnerState.waiting_for_players => 4,
        TrialSpawnerState.active or TrialSpawnerState.waiting_for_reward_ejection
            or TrialSpawnerState.ejecting_reward => 8,
        TrialSpawnerState.cooldown => 0,
        _ => 0,
    };

    public static double SpinningMobSpeed(this TrialSpawnerState state) => state switch
    {
        TrialSpawnerState.waiting_for_players => 200.0,
        TrialSpawnerState.active => 1000.0,
        _ => -1.0,
    };

    public static bool HasSpinningMob(this TrialSpawnerState state) => state.SpinningMobSpeed() >= 0.0;

    public static bool IsCapableOfSpawning(this TrialSpawnerState state)
        => state is TrialSpawnerState.waiting_for_players or TrialSpawnerState.active;

    public static TrialSpawnerState TickAndGetNext(this TrialSpawnerState state, BlockPos spawnerPos,
        TrialSpawner trialSpawner, ServerLevel serverLevel)
    {
        var data = trialSpawner.GetStateData();
        var config = trialSpawner.ActiveConfig;
        var random = serverLevel.Random;
        switch (state)
        {
            case TrialSpawnerState.inactive:
                return data.GetOrCreateDisplayEntity(trialSpawner, serverLevel, TrialSpawnerState.waiting_for_players)
                       is null
                    ? state
                    : TrialSpawnerState.waiting_for_players;

            case TrialSpawnerState.waiting_for_players:
                if (!trialSpawner.CanSpawnInLevel(serverLevel))
                {
                    data.ResetStatistics();
                    return state;
                }
                if (!data.HasMobToSpawn(trialSpawner, random)) return TrialSpawnerState.inactive;
                data.TryDetectPlayers(serverLevel, spawnerPos, trialSpawner);
                return data.DetectedPlayers.Count == 0 ? state : TrialSpawnerState.active;

            case TrialSpawnerState.active:
                if (!trialSpawner.CanSpawnInLevel(serverLevel))
                {
                    data.ResetStatistics();
                    return TrialSpawnerState.waiting_for_players;
                }
                if (!data.HasMobToSpawn(trialSpawner, random)) return TrialSpawnerState.inactive;
                var additionalPlayers = data.CountAdditionalPlayers(spawnerPos);
                data.TryDetectPlayers(serverLevel, spawnerPos, trialSpawner);
                if (trialSpawner.IsOminous)
                    SpawnOminousItemSpawner(serverLevel, spawnerPos, trialSpawner);
                if (data.HasFinishedSpawningAllMobs(config, additionalPlayers))
                {
                    if (data.HaveAllCurrentMobsDied())
                    {
                        data.CooldownEndsAt = serverLevel.GameTime + trialSpawner.GetTargetCooldownLength();
                        data.TotalMobsSpawned = 0;
                        data.NextMobSpawnsAt = 0L;
                        return TrialSpawnerState.waiting_for_reward_ejection;
                    }
                }
                else if (data.IsReadyToSpawnNextMob(serverLevel, config, additionalPlayers))
                {
                    var entityId = trialSpawner.SpawnMob(serverLevel, spawnerPos);
                    if (entityId is { } spawnedId)
                    {
                        data.CurrentMobs.Add(spawnedId);
                        data.TotalMobsSpawned++;
                        data.NextMobSpawnsAt = serverLevel.GameTime + config.TicksBetweenSpawn;
                        var selected = config.SpawnPotentialsDefinition.GetRandom(random);
                        if (selected.IsPresent)
                        {
                            data.NextSpawnData = selected.GetOrThrow();
                            trialSpawner.MarkUpdated();
                        }
                    }
                }
                return state;

            case TrialSpawnerState.waiting_for_reward_ejection:
                if (data.IsReadyToOpenShutter(serverLevel, DelayBeforeEjectAfterKillingLastMob,
                        trialSpawner.GetTargetCooldownLength()))
                {
                    serverLevel.PlaySound(SoundEvents.TrialSpawnerOpenShutter, SoundSource.Blocks, spawnerPos, 1f, 1f);
                    return TrialSpawnerState.ejecting_reward;
                }
                return state;

            case TrialSpawnerState.ejecting_reward:
                if (!data.IsReadyToEjectItems(serverLevel, TimeBetweenEachEjection,
                        trialSpawner.GetTargetCooldownLength()))
                    return state;
                if (data.DetectedPlayers.Count == 0)
                {
                    serverLevel.PlaySound(SoundEvents.TrialSpawnerCloseShutter, SoundSource.Blocks, spawnerPos, 1f, 1f);
                    data.EjectingLootTable = null;
                    return TrialSpawnerState.cooldown;
                }
                if (data.EjectingLootTable is null)
                {
                    var selectedTable = config.LootTablesToEject.GetRandom(random);
                    if (selectedTable.IsPresent) data.EjectingLootTable = selectedTable.GetOrThrow();
                }
                if (data.EjectingLootTable is { } lootTable)
                    trialSpawner.EjectReward(serverLevel, spawnerPos, lootTable);
                if (data.DetectedPlayers.Count > 0)
                    data.DetectedPlayers.Remove(data.DetectedPlayers.First());
                return state;

            case TrialSpawnerState.cooldown:
                data.TryDetectPlayers(serverLevel, spawnerPos, trialSpawner);
                if (data.DetectedPlayers.Count > 0)
                {
                    data.TotalMobsSpawned = 0;
                    data.NextMobSpawnsAt = 0L;
                    return TrialSpawnerState.active;
                }
                if (data.IsCooldownFinished(serverLevel))
                {
                    trialSpawner.RemoveOminous(serverLevel, spawnerPos);
                    data.Reset();
                    return TrialSpawnerState.waiting_for_players;
                }
                return state;

            default:
                throw new ArgumentOutOfRangeException(nameof(state), state, null);
        }
    }

    //EmitParticles emits the state's ambient particles through the server level particle hook, maps to vanilla TrialSpawnerState.ParticleEmission
    public static void EmitParticles(this TrialSpawnerState state, ServerLevel level, BlockPos blockPos, bool isOminous)
    {
        var random = level.Random;
        var center = Vec3.AtCenterOf(blockPos);
        switch (state)
        {
            case TrialSpawnerState.inactive:
                return;

            case TrialSpawnerState.waiting_for_players:
            case TrialSpawnerState.waiting_for_reward_ejection:
            case TrialSpawnerState.ejecting_reward:
                if (random.NextInt(2) == 0)
                {
                    var pos = OffsetRandom(center, random, 0.9f);
                    level.SendParticles((isOminous ? ParticleTypes.SoulFireFlame : ParticleTypes.SmallFlame).Options,
                        pos, Vec3.Zero, 0f, 1);
                }
                return;

            case TrialSpawnerState.active:
            {
                var pos = OffsetRandom(center, random, 1.0f);
                level.SendParticles(ParticleTypes.Smoke.Options, pos, Vec3.Zero, 0f, 1);
                level.SendParticles((isOminous ? ParticleTypes.SoulFireFlame : ParticleTypes.Flame).Options,
                    pos, Vec3.Zero, 0f, 1);
                return;
            }

            case TrialSpawnerState.cooldown:
            {
                var pos = OffsetRandom(center, random, 0.9f);
                if (random.NextInt(3) == 0)
                    level.SendParticles(ParticleTypes.Smoke.Options, pos, Vec3.Zero, 0f, 1);
                if (level.GameTime % 20 == 0)
                {
                    var topFace = center.Add(0.0, 0.5, 0.0);
                    var smokeCount = random.NextInt(4) + 20;
                    for (var i = 0; i < smokeCount; i++)
                        level.SendParticles(ParticleTypes.Smoke.Options, topFace, Vec3.Zero, 0f, 1);
                }
                return;
            }
        }
    }

    private static Vec3 OffsetRandom(Vec3 center, RandomSource random, float radius)
        => new(
            center.X + (random.NextFloat() * 2.0f - 1.0f) * radius,
            center.Y + (random.NextFloat() * 2.0f - 1.0f) * radius,
            center.Z + (random.NextFloat() * 2.0f - 1.0f) * radius);

    private static void SpawnOminousItemSpawner(ServerLevel level, BlockPos trialSpawnerPos,
        TrialSpawner trialSpawner)
    {
        var data = trialSpawner.GetStateData();
        var config = trialSpawner.ActiveConfig;
        var selected = data.GetDispensingItems(level, config, trialSpawnerPos).GetRandom(level.Random);
        var itemToDispense = selected.IsPresent ? selected.GetOrThrow() : ItemStack.Empty;
        if (itemToDispense.IsEmpty() || !TimeToSpawnItemSpawner(level, data)) return;
        var spawnPos = CalculatePositionToSpawnSpawner(level, trialSpawnerPos, trialSpawner, data);
        if (spawnPos is not { } position) return;
        var itemSpawner = OminousItemSpawner.Create(level, itemToDispense);
        itemSpawner.SnapTo(position.X, position.Y, position.Z, itemSpawner.YRot, itemSpawner.XRot);
        level.AddEntity(itemSpawner);
        var pitch = (level.Random.NextFloat() - level.Random.NextFloat()) * 0.2f + 1.0f;
        level.PlaySound(SoundEvents.TrialSpawnerSpawnItemBegin, SoundSource.Blocks,
            PlayerDetector.BlockPosContaining(position), 1.0f, pitch);
        data.CooldownEndsAt = level.GameTime + trialSpawner.OminousConfig.TicksBetweenItemSpawners();
    }

    private static bool TimeToSpawnItemSpawner(ServerLevel level, TrialSpawnerStateData data)
        => level.GameTime >= data.CooldownEndsAt;

    private static Vec3? CalculatePositionToSpawnSpawner(ServerLevel level, BlockPos trialSpawnerPos,
        TrialSpawner trialSpawner, TrialSpawnerStateData data)
    {
        var center = Vec3.AtCenterOf(trialSpawnerPos);
        var rangeSqr = Mth.Square((double)trialSpawner.GetRequiredPlayerRange());
        var nearbyPlayers = new List<Player>();
        foreach (var playerId in data.DetectedPlayers)
        {
            if (level.GetEntity(playerId) is not Player player) continue;
            if (player.IsCreative() || player.IsSpectator() || !player.IsAlive()) continue;
            if (player.Pos.DistanceToSqr(center) > rangeSqr) continue;
            nearbyPlayers.Add(player);
        }
        if (nearbyPlayers.Count == 0) return null;
        var entity = SelectEntityToSpawnItemAbove(nearbyPlayers, data.CurrentMobs, trialSpawner, trialSpawnerPos, level);
        return entity is null ? null : CalculatePositionAbove(entity, level);
    }

    private static NacreCraft.Registry.Entity? SelectEntityToSpawnItemAbove(IReadOnlyList<Player> nearbyPlayers,
        IReadOnlySet<Guid> mobIds, TrialSpawner trialSpawner, BlockPos spawnerPos, ServerLevel level)
    {
        var center = Vec3.AtCenterOf(spawnerPos);
        var rangeSqr = Mth.Square((double)trialSpawner.GetRequiredPlayerRange());
        var nearbyMobs = new List<NacreCraft.Registry.Entity>();
        foreach (var mobId in mobIds)
        {
            if (level.GetEntity(mobId) is not { } mob) continue;
            if (!mob.IsAlive() || mob.Pos.DistanceToSqr(center) > rangeSqr) continue;
            nearbyMobs.Add(mob);
        }
        var random = level.Random;
        var eligibleEntities = random.NextBoolean()
            ? nearbyMobs.Cast<NacreCraft.Registry.Entity>().ToList()
            : nearbyPlayers.Cast<NacreCraft.Registry.Entity>().ToList();
        if (eligibleEntities.Count == 0) return null;
        return eligibleEntities.Count == 1
            ? eligibleEntities[0]
            : eligibleEntities[random.NextInt(eligibleEntities.Count)];
    }

    private static Vec3? CalculatePositionAbove(NacreCraft.Registry.Entity entityToSpawnItemAbove, ServerLevel level)
    {
        var entityPos = entityToSpawnItemAbove.Pos;
        var trySpawnPos = entityPos.Add(0.0, entityToSpawnItemAbove.Height + 2.0 + level.Random.NextInt(4), 0.0);
        var hit = ServerBlockRaycast.ClipVisual(level, entityPos, trySpawnPos);
        var hitBlockPos = hit?.BlockPos ?? PlayerDetector.BlockPosContaining(trySpawnPos);
        var down = Vec3.AtCenterOf(hitBlockPos).Add(0.0, -1.0, 0.0);
        var downBlockPos = PlayerDetector.BlockPosContaining(down);
        var state = level.GetBlockState(downBlockPos);
        if (state is { } downState && !downState.GetCollisionShape(
                NacreCraft.Game.World.Phys.Collision.EmptyBlockGetter.Instance, downBlockPos,
                NacreCraft.Game.World.Phys.Collision.CollisionContext.Empty).IsEmpty)
            return null;
        return down;
    }
}
