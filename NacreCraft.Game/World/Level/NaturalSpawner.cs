using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using System.Runtime.CompilerServices;
using RegEntity = NacreCraft.Registry.Entity;
using Mob = NacreCraft.Game.World.Entity.Mob;

namespace NacreCraft.Game.World.Level;

//NaturalSpawner natural mob spawning pipeline, maps to vanilla net.minecraft.world.level.NaturalSpawner
//Ported: SpawnState costs/caps, category filtering, chunk/position spawning, placement and spawn rule checks,
//mob creation/finalizeSpawn, spawn potential and local player cap bookkeeping.
//Degraded: structure-specific fortress spawns, respawn-point exclusion and reduced water ambient biome tag are not wired yet.
public static class NaturalSpawner
{
    private const int MinSpawnDistance = 24;
    public const int SpawnDistanceChunk = 8;
    public const int SpawnDistanceBlock = 128;
    public const int InscribedSquareSpawnDistanceChunk = 5;
    private const int MagicNumber = 289;

    private static readonly MobCategory[] SpawningCategories = Enum.GetValues<MobCategory>()
        .Where(category => category != MobCategory.Misc)
        .ToArray();

    //PlayerProvider lets the server supply the online players of a level, maps to vanilla level.getNearestPlayer
    public static Func<ServerLevel, IReadOnlyList<Player>>? PlayerProvider { get; set; }

    //StructureManagers keeps the generation structure starts per level for fortress spawn lookup, maps to level.structureManager()
    private static readonly ConditionalWeakTable<ServerLevel, StructureFeatureManager> StructureManagers = new();

    //NetherFortressEnemies fortress-specific monster spawn list, maps to vanilla NetherFortressStructure.FORTRESS_ENEMIES
    private static readonly SpawnerData[] NetherFortressEnemies =
    {
        new(Identifier.WithDefaultNamespace("blaze"), 2, 3, 10),
        new(Identifier.WithDefaultNamespace("zombified_piglin"), 4, 4, 5),
        new(Identifier.WithDefaultNamespace("wither_skeleton"), 5, 5, 8),
        new(Identifier.WithDefaultNamespace("skeleton"), 5, 5, 2),
        new(Identifier.WithDefaultNamespace("magma_cube"), 4, 4, 3),
    };

    //RegisterStructureManager attaches the level's structure start table for structure-specific natural spawns
    public static void RegisterStructureManager(ServerLevel level, StructureFeatureManager manager)
    {
        StructureManagers.Remove(level);
        StructureManagers.Add(level, manager);
    }

    //AfterSpawnCallback runs after one mob was placed, maps to vanilla NaturalSpawner.AfterSpawnCallback
    public interface AfterSpawnCallback
    {
        void Run(Mob mob, ChunkAccess chunk);
    }

    //SpawnPredicate extra check invoked before spawning each entry, maps to vanilla NaturalSpawner.SpawnPredicate
    public interface SpawnPredicate
    {
        bool Test(EntityType<object> type, BlockPos pos, ChunkAccess chunk);
    }

    //ChunkGetter resolves the level chunk of a packed chunk position, maps to vanilla NaturalSpawner.ChunkGetter
    public interface ChunkGetter
    {
        void Query(long chunkKey, Action<ChunkAccess> output);
    }

    //SpawnState per-tick spawn bookkeeping, maps to vanilla NaturalSpawner.SpawnState
    public sealed class SpawnState
    {
        private readonly int _spawnableChunkCount;
        private readonly Dictionary<MobCategory, int> _mobCategoryCounts;
        private readonly PotentialCalculator _spawnPotential;
        private readonly LocalMobCapCalculator _localMobCapCalculator;
        private BlockPos? _lastCheckedPos;
        private EntityType<object>? _lastCheckedType;
        private double _lastCharge;

        public SpawnState(int spawnableChunkCount, Dictionary<MobCategory, int> mobCategoryCounts,
            PotentialCalculator spawnPotential, LocalMobCapCalculator localMobCapCalculator)
        {
            _spawnableChunkCount = spawnableChunkCount;
            _mobCategoryCounts = mobCategoryCounts;
            _spawnPotential = spawnPotential;
            _localMobCapCalculator = localMobCapCalculator;
        }

        public int GetSpawnableChunkCount() => _spawnableChunkCount;

        public IReadOnlyDictionary<MobCategory, int> GetMobCategoryCounts() => _mobCategoryCounts;

        //CanSpawn checks the biome's mob charge budget for one candidate, maps to vanilla canSpawn
        public bool CanSpawn(EntityType<object> type, BlockPos testPos, ChunkAccess chunk)
        {
            _lastCheckedPos = testPos;
            _lastCheckedType = type;
            var biome = GetRoughBiome(testPos, chunk);
            if (!biome.MobSettings.SpawnCosts.TryGetValue(type.Id, out var mobSpawnCost))
            {
                _lastCharge = 0.0d;
                return true;
            }
            _lastCharge = mobSpawnCost.Charge;
            var energyChange = _spawnPotential.GetPotentialEnergyChange(testPos, mobSpawnCost.Charge);
            return energyChange <= mobSpawnCost.EnergyBudget;
        }

        //AfterSpawn records one spawned mob's charge, category count and local cap usage, maps to vanilla afterSpawn
        public void AfterSpawn(Mob mob, ChunkAccess chunk)
        {
            var type = mob.Type!;
            var pos = mob.BlockPosition();
            var charge = 0.0d;
            if (pos == _lastCheckedPos && ReferenceEquals(type, _lastCheckedType))
            {
                charge = _lastCharge;
            }
            else
            {
                var biome = GetRoughBiome(pos, chunk);
                if (biome.MobSettings.SpawnCosts.TryGetValue(type.Id, out var mobSpawnCost))
                    charge = mobSpawnCost.Charge;
            }
            _spawnPotential.AddCharge(pos, charge);
            var category = type.MobCategory;
            _mobCategoryCounts[category] = _mobCategoryCounts.GetValueOrDefault(category) + 1;
            _localMobCapCalculator.AddMob(new ChunkPos(pos.X >> 4, pos.Z >> 4), category);
        }

        //AddMob records one spawned mob's charge, category count and local player cap usage
        public void AddMob(BlockPos pos, MobCategory category, double charge)
        {
            _spawnPotential.AddCharge(pos, charge);
            _mobCategoryCounts[category] = _mobCategoryCounts.GetValueOrDefault(category) + 1;
            _localMobCapCalculator.AddMob(new ChunkPos(pos.X >> 4, pos.Z >> 4), category);
        }

        //CanSpawnForCategoryGlobal checks the per-category world-wide cap, maps to vanilla canSpawnForCategoryGlobal
        public bool CanSpawnForCategoryGlobal(MobCategory mobCategory)
        {
            var maxMobCount = mobCategory.MaxInstancesPerChunk() * _spawnableChunkCount / MagicNumber;
            return _mobCategoryCounts.GetValueOrDefault(mobCategory) < maxMobCount;
        }

        public bool CanSpawnForCategoryLocal(MobCategory mobCategory, ChunkPos chunkPos)
            => _localMobCapCalculator.CanSpawn(mobCategory, chunkPos);
    }

    //CreateState counts the loaded mobs and records spawn cost and local cap usage, maps to vanilla createState
    public static SpawnState CreateState(int spawnableChunkCount, IEnumerable<RegEntity> entities,
        ChunkGetter chunkGetter, LocalMobCapCalculator localMobCapCalculator)
    {
        var spawnPotential = new PotentialCalculator();
        var mobCounts = new Dictionary<MobCategory, int>();
        foreach (var entity in entities)
        {
            if (entity is Mob mob && (mob.PersistenceRequired || mob.RequiresCustomPersistence())) continue;
            var type = entity.Type;
            var category = type?.MobCategory ?? MobCategory.Misc;
            if (category == MobCategory.Misc) continue;
            var pos = entity.BlockPosition();
            chunkGetter.Query(ChunkPos.Pack(pos.X >> 4, pos.Z >> 4), chunk =>
            {
                var biome = GetRoughBiome(pos, chunk);
                if (type is not null && biome.MobSettings.SpawnCosts.TryGetValue(type.Id, out var cost))
                    spawnPotential.AddCharge(pos, cost.Charge);
                if (entity is Mob)
                    localMobCapCalculator.AddMob(chunk.Pos, category);
                mobCounts[category] = mobCounts.GetValueOrDefault(category) + 1;
            });
        }
        return new SpawnState(spawnableChunkCount, mobCounts, spawnPotential, localMobCapCalculator);
    }

    //Compatibility overload with an explicit category resolver for callers that carry their own category table
    public static SpawnState CreateState(int spawnableChunkCount, IEnumerable<RegEntity> entities,
        ChunkGetter chunkGetter, LocalMobCapCalculator localMobCapCalculator,
        Func<RegEntity, MobCategory?> categoryGetter) => CreateState(spawnableChunkCount, entities, chunkGetter,
        localMobCapCalculator);

    private static Biome GetRoughBiome(BlockPos pos, ChunkAccess chunk)
        => chunk.GetNoiseBiome(QuartPos.FromBlock(pos.X), QuartPos.FromBlock(pos.Y), QuartPos.FromBlock(pos.Z)).Value;

    //GetFilteredSpawningCategories filters categories by enemy/persistent policy and global caps, maps to vanilla
    public static List<MobCategory> GetFilteredSpawningCategories(SpawnState state, bool spawnEnemies,
        bool spawnPersistent)
    {
        var spawningCategories = new List<MobCategory>(SpawningCategories.Length);
        foreach (var category in SpawningCategories)
        {
            if (spawnEnemies || category.IsFriendly())
            {
                if (spawnPersistent || !category.IsPersistent())
                {
                    if (state.CanSpawnForCategoryGlobal(category))
                        spawningCategories.Add(category);
                }
            }
        }
        return spawningCategories;
    }

    //SpawnForChunk spawns all eligible categories in one chunk, maps to vanilla spawnForChunk
    public static void SpawnForChunk(ServerLevel level, ChunkAccess chunk, SpawnState state,
        IReadOnlyList<MobCategory> spawningCategories)
    {
        var canSpawn = new DelegateSpawnPredicate(state.CanSpawn);
        var afterSpawn = new DelegateAfterSpawnCallback(state.AfterSpawn);
        foreach (var category in spawningCategories)
        {
            if (!state.CanSpawnForCategoryLocal(category, chunk.Pos)) continue;
            SpawnCategoryForChunk(category, level, chunk, canSpawn, afterSpawn);
        }
    }

    //SpawnCategoryForChunk picks a random start inside the chunk and runs spawnCategoryForPosition, maps to vanilla
    public static void SpawnCategoryForChunk(MobCategory category, ServerLevel level, ChunkAccess chunk,
        SpawnPredicate extraTest, AfterSpawnCallback spawnCallback)
    {
        var start = GetRandomPosWithin(level, chunk);
        if (start.Y < level.MinBuildHeight + 1) return;
        SpawnCategoryForPosition(category, level, chunk, start, extraTest, spawnCallback);
    }

    //SpawnCategoryForPosition debug entry that spawns directly around the given position, maps to vanilla debug overload
    public static void SpawnCategoryForPosition(MobCategory category, ServerLevel level, BlockPos start)
    {
        var chunk = level.GetChunk(new ChunkPos(start.X >> 4, start.Z >> 4));
        if (chunk is null) return;
        SpawnCategoryForPosition(category, level, chunk, start, AlwaysSpawnPredicate.Instance,
            NoOpAfterSpawnCallback.Instance);
    }

    //SpawnCategoryForPosition spawns up to three groups around start, maps to vanilla spawnCategoryForPosition
    public static void SpawnCategoryForPosition(MobCategory category, ServerLevel level, ChunkAccess chunk,
        BlockPos start, SpawnPredicate extraTest, AfterSpawnCallback spawnCallback)
    {
        var random = level.Random;
        var yStart = start.Y;
        if (level.GetBlockState(start) is { } startState && startState.Owner is BlockBehaviour startBehaviour
            && startBehaviour.IsCollisionShapeFullBlock(startState, EmptyBlockGetter.Instance, start))
            return;
        var clusterSize = 0;
        for (var groupCount = 0; groupCount < 3; groupCount++)
        {
            var x = start.X;
            var z = start.Z;
            SpawnerData? currentSpawnData = null;
            SpawnGroupData? groupData = null;
            var max = Mth.Ceil(random.NextFloat() * 4.0f);
            var groupSize = 0;
            for (var placement = 0; placement < max; placement++)
            {
                x += random.NextInt(6) - random.NextInt(6);
                z += random.NextInt(6) - random.NextInt(6);
                var pos = new BlockPos(x, yStart, z);
                var xx = x + 0.5;
                var zz = z + 0.5;
                var nearestPlayer = GetNearestPlayer(level, xx, yStart, zz);
                if (nearestPlayer is null) continue;
                var nearestPlayerDistanceSqr = nearestPlayer.Pos.DistanceToSqr(new Vec3(xx, yStart, zz));
                if (!IsRightDistanceToPlayerAndSpawnPoint(level, chunk, pos, nearestPlayerDistanceSqr)) continue;
                if (currentSpawnData is null)
                {
                    currentSpawnData = GetRandomSpawnMobAt(level, category, random, pos);
                    if (currentSpawnData is null) break;
                    max = currentSpawnData.MinCount
                          + random.NextInt(1 + currentSpawnData.MaxCount - currentSpawnData.MinCount);
                }
                if (!IsValidSpawnPositionForType(level, category, currentSpawnData, pos, nearestPlayerDistanceSqr)
                    || !extraTest.Test(BuiltInRegistries.ENTITY_TYPE.GetValue(currentSpawnData.Type)!, pos, chunk))
                    continue;
                var mob = GetMobForSpawn(level, currentSpawnData.Type);
                if (mob is null) return;
                mob.SnapTo(xx, yStart, zz, random.NextFloat() * 360.0f, 0.0f);
                if (!IsValidPositionForMob(level, mob, nearestPlayerDistanceSqr)) continue;
                groupData = mob.FinalizeSpawn(level, EntitySpawnReason.NATURAL, groupData);
                groupSize++;
                level.AddEntity(mob);
                spawnCallback.Run(mob, chunk);
                if (++clusterSize >= mob.GetMaxSpawnClusterSize()) return;
                if (mob.IsMaxGroupSizeReached(groupSize)) break;
            }
        }
    }

    private static Player? GetNearestPlayer(ServerLevel level, double x, double y, double z)
    {
        var players = PlayerProvider?.Invoke(level);
        if (players is null || players.Count == 0) return null;
        Player? nearest = null;
        var best = double.MaxValue;
        var target = new Vec3(x, y, z);
        foreach (var player in players)
        {
            if (player.IsSpectator()) continue;
            var distance = player.Pos.DistanceToSqr(target);
            if (distance >= best) continue;
            best = distance;
            nearest = player;
        }
        return nearest;
    }

    private static bool IsRightDistanceToPlayerAndSpawnPoint(ServerLevel level, ChunkAccess chunk, BlockPos pos,
        double nearestPlayerDistanceSqr)
    {
        if (nearestPlayerDistanceSqr <= 576.0d) return false;
        if (level.WorldRespawnData is { } respawn
            && respawn.Dimension == level.Dimension.ToString()
            && new Vec3(pos.X + 0.5, pos.Y, pos.Z + 0.5).CloserThan(
                new Vec3(respawn.X + 0.5, respawn.Y + 0.5, respawn.Z + 0.5), 24.0d))
            return false;
        var chunkPos = new ChunkPos(pos.X >> 4, pos.Z >> 4);
        return chunkPos == chunk.Pos || level.GetLoadedChunk(chunkPos) is not null;
    }

    private static bool IsValidSpawnPositionForType(ServerLevel level, MobCategory mobCategory,
        SpawnerData currentSpawnData, BlockPos pos, double nearestPlayerDistanceSqr)
    {
        var type = BuiltInRegistries.ENTITY_TYPE.GetValue(currentSpawnData.Type);
        if (type is null) return false;
        if (type.MobCategory == MobCategory.Misc) return false;
        var despawn = type.MobCategory.DespawnDistance();
        if (!type.CanSpawnFarFromPlayer && nearestPlayerDistanceSqr > (double)despawn * despawn) return false;
        if (!type.CanSummon || !CanSpawnMobAt(level, mobCategory, currentSpawnData, pos)) return false;
        if (!SpawnPlacements.IsSpawnPositionOk(type, level, pos)) return false;
        if (!SpawnPlacements.CheckSpawnRules(type, level, EntitySpawnReason.NATURAL, pos, level.Random)) return false;
        return HasNoCollision(level, type.GetSpawnAABB(pos.X + 0.5, pos.Y, pos.Z + 0.5));
    }

    private static bool HasNoCollision(ServerLevel level, AABB box)
    {
        CollisionGetter collision = new LevelCollisionGetter(level, level.MinBuildHeight >> 4,
            (level.MaxBuildHeight - level.MinBuildHeight) >> 4);
        return collision.NoBlockCollision(null, box);
    }

    private static Mob? GetMobForSpawn(ServerLevel level, Identifier typeId)
    {
        var type = BuiltInRegistries.ENTITY_TYPE.GetValue(typeId);
        if (type?.Factory is null) return null;
        try
        {
            return type.Create(level) as Mob;
        }
        catch
        {
            return null;
        }
    }

    private static bool IsValidPositionForMob(ServerLevel level, Mob mob, double nearestPlayerDistanceSqr)
    {
        var type = mob.Type;
        if (type is null) return false;
        var despawn = type.MobCategory.DespawnDistance();
        if (nearestPlayerDistanceSqr > (double)despawn * despawn && mob.RemoveWhenFarAway(nearestPlayerDistanceSqr))
            return false;
        return mob.CheckSpawnRules(level, EntitySpawnReason.NATURAL) && mob.CheckSpawnObstruction(level);
    }

    private static SpawnerData? GetRandomSpawnMobAt(ServerLevel level, MobCategory mobCategory, RandomSource random,
        BlockPos pos)
    {
        var biome = level.GetBiome(pos);
        if (mobCategory == MobCategory.WaterAmbient && biome is not null
            && biome.Is(BiomeTags.ReducedWaterAmbientSpawns) && random.NextFloat() < 0.98f)
            return null;
        var candidates = GetSpawnerList(level, mobCategory, pos, biome);
        return candidates.Count == 0 ? null : PickWeighted(candidates, random);
    }

    private static bool CanSpawnMobAt(ServerLevel level, MobCategory mobCategory, SpawnerData spawnerData,
        BlockPos pos)
    {
        var candidates = GetSpawnerList(level, mobCategory, pos, null);
        return candidates.Any(candidate => ReferenceEquals(candidate, spawnerData)
                                            || (candidate.Type == spawnerData.Type && candidate.Weight == spawnerData.Weight
                                                && candidate.MinCount == spawnerData.MinCount
                                                && candidate.MaxCount == spawnerData.MaxCount));
    }

    private static IReadOnlyList<SpawnerData> GetSpawnerList(ServerLevel level, MobCategory mobCategory,
        BlockPos pos, Holder<Biome>? biome)
    {
        if (IsInNetherFortressBounds(pos, level, mobCategory)) return NetherFortressEnemies;
        biome ??= level.GetBiome(pos);
        if (biome is null) return Array.Empty<SpawnerData>();
        return biome.Value.MobSettings.Spawners.TryGetValue(mobCategory, out var candidates)
            ? candidates
            : Array.Empty<SpawnerData>();
    }

    private static SpawnerData? PickWeighted(IReadOnlyList<SpawnerData> candidates, RandomSource random)
    {
        var totalWeight = 0;
        foreach (var candidate in candidates) totalWeight += Math.Max(0, candidate.Weight);
        if (totalWeight <= 0) return null;
        var pick = random.NextInt(totalWeight);
        foreach (var candidate in candidates)
        {
            pick -= Math.Max(0, candidate.Weight);
            if (pick < 0) return candidate;
        }
        return candidates[^1];
    }

    private static BlockPos GetRandomPosWithin(ServerLevel level, ChunkAccess chunk)
    {
        var chunkPos = chunk.Pos;
        var x = chunkPos.MinBlockX + level.Random.NextInt(16);
        var z = chunkPos.MinBlockZ + level.Random.NextInt(16);
        var topEmptyY = chunk.GetHeight(Heightmap.Types.WorldSurface, x, z) + 1;
        var y = Mth.RandomBetweenInclusive(level.Random, level.MinBuildHeight, topEmptyY);
        return new BlockPos(x, y, z);
    }

    //IsValidEmptySpawnBlock checks a cell is clear enough for spawning, maps to vanilla isValidEmptySpawnBlock
    public static bool IsValidEmptySpawnBlock(BlockGetter level, BlockPos pos, BlockState blockState,
        FluidState fluidState, EntityType<object> type)
    {
        if (blockState.Owner is BlockBehaviour behaviour
            && behaviour.IsCollisionShapeFullBlock(blockState, level, pos)) return false;
        if (blockState.Owner is BlockBehaviour signalBehaviour && signalBehaviour.IsSignalSource) return false;
        if (!fluidState.IsEmpty) return false;
        if (blockState.Is(BlockTags.PreventMobSpawningInside)) return false;
        return true;
    }

    //IsValidEmptySpawnBlock overload used when only a ServerLevel is available
    public static bool IsValidEmptySpawnBlock(ServerLevel level, BlockPos pos, BlockState blockState,
        FluidState fluidState, EntityType<object> type)
    {
        if (blockState.Owner is BlockBehaviour behaviour
            && behaviour.IsCollisionShapeFullBlock(blockState, EmptyBlockGetter.Instance, pos)) return false;
        if (blockState.Owner is BlockBehaviour signalBehaviour && signalBehaviour.IsSignalSource) return false;
        if (!fluidState.IsEmpty) return false;
        if (blockState.Is(BlockTags.PreventMobSpawningInside)) return false;
        return true;
    }

    //SpawnMobsForChunkGeneration creates the initial creatures of a newly generated chunk, maps to vanilla spawnMobsForChunkGeneration
    //Only the CREATURE category is placed; biome creature probability drives repeated group attempts
    public static void SpawnMobsForChunkGeneration(WorldGenRegion region, Holder<Biome> biome, ChunkPos chunkPos,
        RandomSource random)
    {
        var mobSettings = biome.Value.MobSettings;
        if (!mobSettings.Spawners.TryGetValue(MobCategory.Creature, out var mobs) || mobs.Count == 0) return;
        if (!(region.GameRules?.GetBool(GameRules.SpawnMobs) ?? true)) return;
        var level = region.SpawnLevel;
        level.Random = region.Random;
        var xo = chunkPos.MinBlockX;
        var zo = chunkPos.MinBlockZ;
        while (random.NextFloat() < mobSettings.CreatureSpawnProbability)
        {
            var spawnerData = PickWeighted(mobs, random);
            if (spawnerData is null) continue;
            var count = spawnerData.MinCount + random.NextInt(1 + spawnerData.MaxCount - spawnerData.MinCount);
            SpawnGroupData? groupSpawnData = null;
            var x = xo + random.NextInt(16);
            var z = zo + random.NextInt(16);
            var startX = x;
            var startZ = z;
            for (var i = 0; i < count; i++)
            {
                var success = false;
                for (var attempts = 0; !success && attempts < 4; attempts++)
                {
                    var type = BuiltInRegistries.ENTITY_TYPE.GetValue(spawnerData.Type);
                    if (type is null) continue;
                    var pos = GetTopNonCollidingPos(region, level, type, x, z);
                    if (type.CanSummon && SpawnPlacements.IsSpawnPositionOk(type, level, pos))
                    {
                        var width = type.Width;
                        var fx = Mth.Clamp((double)x, xo + (double)width, xo + 16.0 - (double)width);
                        var fz = Mth.Clamp((double)z, zo + (double)width, zo + 16.0 - (double)width);
                        var spawnPos = new BlockPos((int)Math.Floor(fx), pos.Y, (int)Math.Floor(fz));
                        if (HasNoCollision(level, type.GetSpawnAABB(fx, pos.Y, fz))
                            && SpawnPlacements.CheckSpawnRules(type, level, EntitySpawnReason.CHUNK_GENERATION,
                                spawnPos, level.Random))
                        {
                            var mob = GetMobForSpawn(level, spawnerData.Type);
                            if (mob is null) continue;
                            mob.SnapTo(fx, pos.Y, fz, random.NextFloat() * 360.0f, 0.0f);
                            if (mob.CheckSpawnRules(level, EntitySpawnReason.CHUNK_GENERATION)
                                && mob.CheckSpawnObstruction(level))
                            {
                                groupSpawnData = mob.FinalizeSpawn(level, EntitySpawnReason.CHUNK_GENERATION,
                                    groupSpawnData);
                                level.AddEntity(mob);
                                success = true;
                            }
                        }
                    }
                    x += random.NextInt(5) - random.NextInt(5);
                    z += random.NextInt(5) - random.NextInt(5);
                    while (x < xo || x >= xo + 16 || z < zo || z >= zo + 16)
                    {
                        x = startX + random.NextInt(5) - random.NextInt(5);
                        z = startZ + random.NextInt(5) - random.NextInt(5);
                    }
                }
            }
        }
    }

    //GetTopNonCollidingPos finds the column top through the type's heightmap and applies its placement adjustment
    //Ceiling dimensions walk down from the roof and stop on the first open cell above the floor, maps to vanilla getTopNonCollidingPos
    private static BlockPos GetTopNonCollidingPos(WorldGenRegion region, WorldGenRegionLevel level,
        EntityType<object> type, int x, int z)
    {
        var heightType = SpawnPlacements.GetHeightmap(type) ?? Heightmap.Types.MotionBlockingNoLeaves;
        var pos = new BlockPos(x, region.GetHeight(heightType, x, z), z);
        if (region.HasCeiling)
        {
            do { pos = pos.Offset(Direction.Down); }
            while (level.GetBlockState(pos) is { } state && !state.IsAir);
            do { pos = pos.Offset(Direction.Down); }
            while ((level.GetBlockState(pos)?.IsAir ?? true) && pos.Y > level.MinBuildHeight);
        }
        return SpawnPlacements.AdjustSpawnPosition(type, level, pos);
    }

    //IsInNetherFortressBounds checks whether pos lies inside a generated nether fortress structure, maps to vanilla
    public static bool IsInNetherFortressBounds(BlockPos pos, ServerLevel level, MobCategory category)
    {
        if (category != MobCategory.Monster) return false;
        if (level.GetBlockState(pos.Offset(0, -1, 0)) is not { } below
            || below.Owner.Id != Identifier.WithDefaultNamespace("nether_bricks")) return false;
        if (!StructureManagers.TryGetValue(level, out var structures)) return false;
        var chunkPos = new ChunkPos(pos.X >> 4, pos.Z >> 4);
        foreach (var start in structures.StartsForStructure(chunkPos, Identifier.WithDefaultNamespace("fortress")))
            if (start.BoundingBox.IsInside(pos.X, pos.Y, pos.Z))
                return true;
        return false;
    }

    //TickLevel runs one world-wide natural spawning pass, maps to ServerChunkCache.tickChunks natural spawn part
    public static void TickLevel(ServerLevel level, bool spawnEnemies, int spawnableChunkCount,
        IEnumerable<RegEntity> entities, IEnumerable<ChunkAccess> chunks, LocalMobCapCalculator localCap)
    {
        var spawnState = CreateState(spawnableChunkCount, entities,
            new DelegateChunkGetter(key =>
                level.GetLoadedChunk(ChunkPos.Unpack(key))), localCap);
        var spawnMobs = level.GameRules?.GetBool(NacreCraft.Game.World.Level.GameRules.SpawnMobs) ?? true;
        var categories = spawnMobs
            ? GetFilteredSpawningCategories(spawnState, spawnEnemies, level.GameTime % 400 == 0)
            : new List<MobCategory>();
        //Copy to avoid mutation by chunk callbacks while iterating the weakly consistent chunk view
        foreach (var chunk in chunks.ToArray())
            SpawnForChunk(level, chunk, spawnState, categories);
    }

    private sealed class DelegateSpawnPredicate(Func<EntityType<object>, BlockPos, ChunkAccess, bool> predicate)
        : SpawnPredicate
    {
        public bool Test(EntityType<object> type, BlockPos pos, ChunkAccess chunk) => predicate(type, pos, chunk);
    }

    private sealed class DelegateAfterSpawnCallback(Action<Mob, ChunkAccess> callback) : AfterSpawnCallback
    {
        public void Run(Mob mob, ChunkAccess chunk) => callback(mob, chunk);
    }

    private sealed class DelegateChunkGetter(Func<long, ChunkAccess?> lookup) : ChunkGetter
    {
        public void Query(long chunkKey, Action<ChunkAccess> output)
        {
            if (lookup(chunkKey) is { } chunk) output(chunk);
        }
    }

    private sealed class AlwaysSpawnPredicate : SpawnPredicate
    {
        public static readonly AlwaysSpawnPredicate Instance = new();
        public bool Test(EntityType<object> type, BlockPos pos, ChunkAccess chunk) => true;
    }

    private sealed class NoOpAfterSpawnCallback : AfterSpawnCallback
    {
        public static readonly NoOpAfterSpawnCallback Instance = new();
        public void Run(Mob mob, ChunkAccess chunk) { }
    }
}
