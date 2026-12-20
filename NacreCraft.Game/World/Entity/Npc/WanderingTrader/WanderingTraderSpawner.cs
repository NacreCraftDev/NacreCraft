using NacreCraft.Game.World.Entity.Animal.Equine;
using NacreCraft.Game.World.Entity.Npc.Villager;
using NacreCraft.Game.World.Level;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Entity.Npc.WanderingTrader;

//WanderingTraderSpawner periodic wandering trader spawn attempt, maps to vanilla net.minecraft.world.entity.npc.wanderingtrader.WanderingTraderSpawner
public sealed class WanderingTraderSpawner : CustomSpawner
{
    public const int DefaultTickDelay = 1200;
    public const int DefaultSpawnDelay = 24000;
    public const int MinSpawnChance = 25;
    private const int MaxSpawnChance = 75;
    private const int SpawnChanceIncrease = 25;
    private const int SpawnOneInXChance = 10;
    private const int NumberOfSpawnAttempts = 10;

    private readonly SavedDataStorage _savedDataStorage;
    private readonly Func<ServerLevel, Player?>? _randomPlayerProvider;
    private readonly RandomSource _random = RandomSource.Create();
    private int _tickDelay = DefaultTickDelay;
    private WanderingTraderData? _traderData;

    public WanderingTraderSpawner(SavedDataStorage savedDataStorage, Func<ServerLevel, Player?>? randomPlayerProvider = null)
    {
        _savedDataStorage = savedDataStorage;
        _randomPlayerProvider = randomPlayerProvider;
    }

    public int TickDelay => _tickDelay;

    public void SetTickDelay(int tickDelay) => _tickDelay = tickDelay;

    //BootstrapSpawnPlacements registers the placement rules used by the spawner and natural spawning, maps to vanilla SpawnPlacements.register
    public static void BootstrapSpawnPlacements()
    {
        SpawnPlacements.Register(EntityTypes.WANDERING_TRADER, SpawnPlacementTypes.OnGround,
            Heightmap.Types.MotionBlockingNoLeaves, CheckTraderSpawnRules);
        SpawnPlacements.Register(EntityTypes.TRADER_LLAMA, SpawnPlacementTypes.NoRestrictions,
            Heightmap.Types.MotionBlockingNoLeaves, CheckTraderLlamaSpawnRules);
    }

    private static bool CheckTraderSpawnRules(EntityType<object> type, ServerLevel level, EntitySpawnReason spawnReason,
        BlockPos pos, RandomSource random)
        => level.GetBlockState(pos) is { IsAir: true } && level.GetBlockState(pos.Offset(0, -1, 0)) is { IsAir: false };

    private static bool CheckTraderLlamaSpawnRules(EntityType<object> type, ServerLevel level,
        EntitySpawnReason spawnReason, BlockPos pos, RandomSource random)
        => level.GetBlockState(pos) is { IsAir: true } && level.GetBlockState(pos.Offset(0, -1, 0)) is { IsAir: false };

    public WanderingTraderData GetTraderData()
        => _traderData ??= _savedDataStorage.ComputeIfAbsent(WanderingTraderData.Type);

    public void Tick(ServerLevel level, bool spawnEnemies)
    {
        if (level.GameRules is { } rules && !rules.GetBool(GameRules.SpawnWanderingTraders)) return;
        if (--_tickDelay > 0) return;
        _tickDelay = DefaultTickDelay;
        var data = GetTraderData();
        var spawnDelay = data.SpawnDelay - DefaultTickDelay;
        data.SetSpawnDelay(spawnDelay);
        if (spawnDelay > 0) return;
        data.SetSpawnDelay(DefaultSpawnDelay);
        var chance = data.SpawnChance;
        data.SetSpawnChance(Math.Clamp(chance + SpawnChanceIncrease, MinSpawnChance, MaxSpawnChance));
        if (_random.NextInt(100) <= chance && Spawn(level))
            data.SetSpawnChance(MinSpawnChance);
    }

    //Spawn attempts one wandering trader near a meeting point or the random player
    public bool Spawn(ServerLevel level)
    {
        var player = _randomPlayerProvider?.Invoke(level);
        if (player is null) return true;
        if (_random.NextInt(SpawnOneInXChance) != 0) return false;
        var playerPos = player.BlockPosition();
        var referencePos = FindMeetingPoint(level, playerPos) ?? playerPos;
        var spawnPosition = FindSpawnPositionNear(level, referencePos, 48);
        if (spawnPosition is not { } spawnPos || !HasEnoughSpace(level, spawnPos)) return false;
        if (level.GetBiome(spawnPos) is { } biome && biome.Is(BiomeTags.WithoutWanderingTraderSpawns)) return false;
        if (EntityTypes.WANDERING_TRADER.Create(level) is not WanderingTrader trader) return false;
        trader.Pos = Vec3.AtBottomCenterOf(spawnPos);
        trader.FinalizeSpawn(level, EntitySpawnReason.EVENT, null);
        trader.SetDespawnDelay(48000);
        trader.SetWanderTarget(referencePos);
        if (!level.AddEntity(trader)) return false;
        for (var i = 0; i < 2; i++) TrySpawnLlamaFor(level, trader, 4);
        return true;
    }

    private void TrySpawnLlamaFor(ServerLevel level, WanderingTrader trader, int radius)
    {
        var spawnPosition = FindSpawnPositionNear(level, trader.BlockPosition(), radius);
        if (spawnPosition is not { } spawnPos) return;
        if (EntityTypes.TRADER_LLAMA.Create(level) is not TraderLlama llama) return;
        llama.Pos = Vec3.AtBottomCenterOf(spawnPos);
        llama.FinalizeSpawn(level, EntitySpawnReason.EVENT, null);
        if (!level.AddEntity(llama)) return;
        llama.SetLeashedTo(trader, true);
    }

    private static BlockPos? FindMeetingPoint(ServerLevel level, BlockPos center)
    {
        var manager = level.PoiManagerOrNull;
        if (manager is null) return null;
        return manager.FindClosest(type => type.Id == PoiTypes.MEETING.Identifier, center, 48)?.Pos;
    }

    private BlockPos? FindSpawnPositionNear(ServerLevel level, BlockPos referencePosition, int radius)
    {
        for (var attempt = 0; attempt < NumberOfSpawnAttempts; attempt++)
        {
            var x = referencePosition.X + _random.NextInt(radius * 2) - radius;
            var z = referencePosition.Z + _random.NextInt(radius * 2) - radius;
            var heightType = SpawnPlacements.GetHeightmap(EntityTypes.WANDERING_TRADER) ?? Heightmap.Types.MotionBlockingNoLeaves;
            var heightY = level.GetHeight(heightType, x, z);
            var y = heightY > level.MinBuildHeight ? heightY : FindSurfaceY(level, x, z, referencePosition.Y);
            var pos = new BlockPos(x, y, z);
            var placementOk = SpawnPlacements.GetPlacementType(EntityTypes.WANDERING_TRADER) is { } placement
                ? placement.IsSpawnPositionOk(level, pos, EntityTypes.WANDERING_TRADER)
                : IsSpawnPositionOk(level, pos);
            if (!placementOk) continue;
            return pos;
        }
        return null;
    }

    private static int FindSurfaceY(ServerLevel level, int x, int z, int referenceY)
    {
        var start = Math.Min(level.MaxBuildHeight - 1, referenceY + 16);
        //An unloaded column has no surfaces; fall back to the reference height so a test level can still spawn
        var foundBlock = false;
        for (var y = start; y >= level.MinBuildHeight; y--)
        {
            var state = level.GetBlockState(new BlockPos(x, y, z));
            if (state is not { } blockState) continue;
            foundBlock = true;
            if (blockState.IsAir) continue;
            return y + 1;
        }
        return foundBlock ? level.MinBuildHeight : referenceY;
    }

    private static bool IsSpawnPositionOk(ServerLevel level, BlockPos pos)
    {
        var below = level.GetBlockState(pos.Offset(0, -1, 0));
        var at = level.GetBlockState(pos);
        var above = level.GetBlockState(pos.Offset(0, 1, 0));
        return below is { IsAir: false } && at is not { IsAir: false } && above is not { IsAir: false };
    }

    private static bool HasEnoughSpace(ServerLevel level, BlockPos spawnPos)
    {
        for (var dx = 0; dx <= 1; dx++)
        for (var dy = 0; dy <= 2; dy++)
        for (var dz = 0; dz <= 1; dz++)
        {
            var state = level.GetBlockState(spawnPos.Offset(dx, dy, dz));
            if (state is { IsAir: false }) return false;
        }
        return true;
    }
}
