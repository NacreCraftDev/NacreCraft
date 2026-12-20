using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Util.Random;

namespace NacreCraft.Storage;

//PlayerSpawnFinder searches a safe spawn position, maps to vanilla net.minecraft.server.level.PlayerSpawnFinder
//The search samples columns inside the respawn radius, checks the standing face and the player's two-block clearance,
//and falls back to fixing up the suggestion height when no candidate passes. Collision shapes live in the game layer, so
//the exact face and clearance checks can be supplied as callbacks; the storage defaults use the block occlusion shape.
public static class PlayerSpawnFinder
{
    public const int AbsoluteMaxAttempts = 1024;
    public const int DefaultRespawnRadius = 10;

    //FindSpawnPositions candidate spawn positions around a centre, nearest first
    //The positions are the search candidates at the centre's Y, ordered by squared horizontal distance and bounded by the radius
    public static IReadOnlyList<BlockPos> FindSpawnPositions(BlockPos center, int radius)
    {
        if (radius < 0) throw new ArgumentOutOfRangeException(nameof(radius), "Radius must not be negative");
        var result = new List<BlockPos>();
        //A huge radius cannot be materialised; keep the nearest square that can still contain the first 1024 candidates
        var boundedRadius = Math.Min(radius, 33);
        for (var dz = -boundedRadius; dz <= boundedRadius; dz++)
        for (var dx = -boundedRadius; dx <= boundedRadius; dx++)
            result.Add(new BlockPos(center.X + dx, center.Y, center.Z + dz));
        result.Sort((a, b) =>
        {
            var ax = a.X - center.X;
            var az = a.Z - center.Z;
            var bx = b.X - center.X;
            var bz = b.Z - center.Z;
            var distance = ((long)ax * ax + (long)az * az).CompareTo((long)bx * bx + (long)bz * bz);
            if (distance != 0) return distance;
            var xOrder = a.X.CompareTo(b.X);
            return xOrder != 0 ? xOrder : a.Z.CompareTo(b.Z);
        });
        if (result.Count > AbsoluteMaxAttempts) result.RemoveRange(AbsoluteMaxAttempts, result.Count - AbsoluteMaxAttempts);
        return result.AsReadOnly();
    }

    //FindSpawn finds a safe spawn point around the suggestion, maps to vanilla PlayerSpawnFinder.findSpawn
    //radius < 0 reads the respawn_radius game rule (default 10). The world border clips the radius exactly as vanilla does.
    //faceFull checks the block face the player stands on; playerSafe checks the full player box for collisions and liquids.
    public static BlockPos? FindSpawn(ServerLevel level, BlockPos spawnSuggestion, int radius = -1,
        Func<BlockState, BlockPos, bool>? faceFull = null, Func<BlockPos, bool>? playerSafe = null,
        RandomSource? random = null)
    {
        ArgumentNullException.ThrowIfNull(level);
        if (radius < 0) radius = ReadRespawnRadius(level);
        var distToBorder = (int)Math.Floor(level.WorldBorder.GetDistanceToBorder(spawnSuggestion.X, spawnSuggestion.Z));
        if (distToBorder < radius) radius = distToBorder;
        if (distToBorder <= 1) radius = 1;
        radius = Math.Max(0, radius);
        radius = Math.Min(radius, 30_000_000);

        var side = 2L * radius + 1L;
        var candidateCount = (int)Math.Min(AbsoluteMaxAttempts, side * side);
        var coprime = GetCoprime(candidateCount);
        var offset = random?.NextInt(candidateCount) ?? 0;
        var minY = level.MinBuildHeight;
        for (var candidateIndex = 0; candidateIndex < candidateCount; candidateIndex++)
        {
            var value = (offset + coprime * candidateIndex) % candidateCount;
            var deltaX = value % (radius * 2 + 1);
            var deltaZ = value / (radius * 2 + 1);
            var targetX = spawnSuggestion.X + deltaX - radius;
            var targetZ = spawnSuggestion.Z + deltaZ - radius;
            var spawnPos = GetLevelRespawnPos(level, targetX, targetZ, minY, faceFull);
            if (spawnPos is not { } pos) continue;
            if (!(playerSafe?.Invoke(pos) ?? HasPlayerClearance(level, pos))) continue;
            return pos;
        }
        return FixupSpawnHeight(level, spawnSuggestion, minY, playerSafe);
    }

    //FindSpawnInChunk finds the first standable column in a chunk, maps to vanilla getSpawnPosInChunk
    public static BlockPos? FindSpawnInChunk(ServerLevel level, ChunkPos chunkPos,
        Func<BlockState, BlockPos, bool>? faceFull = null, Func<BlockPos, bool>? playerSafe = null)
    {
        ArgumentNullException.ThrowIfNull(level);
        var minY = level.MinBuildHeight;
        for (var x = chunkPos.MinBlockX; x <= chunkPos.MaxBlockX; x++)
        for (var z = chunkPos.MinBlockZ; z <= chunkPos.MaxBlockZ; z++)
        {
            var spawnPos = GetLevelRespawnPos(level, x, z, minY, faceFull);
            if (spawnPos is not { } pos) continue;
            if (!(playerSafe?.Invoke(pos) ?? HasPlayerClearance(level, pos))) continue;
            return pos;
        }
        return null;
    }

    //GetLevelRespawnPos finds the respawn position of one column, maps to vanilla getLevelRespawnPos
    //MOTION_BLOCKING gives the surface, WORLD_SURFACE above OCEAN_FLOOR marks water columns and is rejected.
    public static BlockPos? GetLevelRespawnPos(ServerLevel level, int x, int z, int minY = int.MinValue,
        Func<BlockState, BlockPos, bool>? faceFull = null)
    {
        ArgumentNullException.ThrowIfNull(level);
        if (minY == int.MinValue) minY = level.MinBuildHeight;
        var chunk = GetChunk(level, new ChunkPos(x >> 4, z >> 4));
        if (chunk is null) return null;
        return GetLevelRespawnPos(chunk, x, z, minY, faceFull);
    }

    public static BlockPos? GetLevelRespawnPos(ChunkAccess chunk, int x, int z, int minY = int.MinValue,
        Func<BlockState, BlockPos, bool>? faceFull = null)
    {
        ArgumentNullException.ThrowIfNull(chunk);
        if (minY == int.MinValue) minY = chunk.MinSectionY * 16;
        var localX = x & 15;
        var localZ = z & 15;
        var topY = chunk.GetHeight(Heightmap.Types.MotionBlocking, localX, localZ);
        if (topY < minY) return null;
        var surface = chunk.GetHeight(Heightmap.Types.WorldSurface, localX, localZ);
        if (surface <= topY && surface > chunk.GetHeight(Heightmap.Types.OceanFloor, localX, localZ))
            return null;
        for (var y = topY + 1; y >= minY; y--)
        {
            var state = chunk.GetBlockState(x, y, z);
            if (state.IsAir) continue;
            if (!state.FluidState.IsEmpty) break;
            var pos = new BlockPos(x, y, z);
            var isFull = faceFull?.Invoke(state, pos)
                         ?? Block.IsFaceFull(state.Owner.GetOcclusionShape(state), Direction.Up);
            if (isFull) return new BlockPos(x, y + 1, z);
        }
        return null;
    }

    //FixupSpawnHeight nudges the suggestion vertically until the player fits, maps to vanilla fixupSpawnHeight
    public static BlockPos FixupSpawnHeight(ServerLevel level, BlockPos spawnPos, int minY = int.MinValue,
        Func<BlockPos, bool>? playerSafe = null)
    {
        ArgumentNullException.ThrowIfNull(level);
        if (minY == int.MinValue) minY = level.MinBuildHeight;
        var maxY = level.MaxBuildHeight - 1;
        var pos = new BlockPos(spawnPos.X, Math.Clamp(spawnPos.Y, minY, maxY), spawnPos.Z);
        bool Fits(BlockPos candidate) => playerSafe?.Invoke(candidate) ?? HasPlayerClearance(level, candidate);
        while (!Fits(pos) && pos.Y < maxY) pos = pos.Offset(0, 1, 0);
        pos = pos.Offset(0, -1, 0);
        while (Fits(pos) && pos.Y > minY) pos = pos.Offset(0, -1, 0);
        return pos.Offset(0, 1, 0);
    }

    private static int ReadRespawnRadius(ServerLevel level)
    {
        var rules = level.GameRules;
        if (rules is null || !rules.Contains("respawn_radius")) return DefaultRespawnRadius;
        return Math.Max(0, rules.Get<int>("respawn_radius"));
    }

    private static int GetCoprime(int possibleOrigins)
    {
        if (possibleOrigins <= 0) return 1;
        return possibleOrigins <= 16 ? Math.Max(1, possibleOrigins - 1) : 17;
    }

    private static ChunkAccess? GetChunk(ServerLevel level, ChunkPos pos)
    {
        var loaded = level.GetLoadedChunk(pos);
        if (loaded is not null) return loaded;
        if (level is PersistentServerLevel persistent) return persistent.GetChunkSync(pos);
        return level.GetChunk(pos);
    }

    //HasPlayerClearance checks the feet and head cells; used when the game layer does not inject a collision query
    private static bool HasPlayerClearance(ServerLevel level, BlockPos pos)
    {
        var chunk = GetChunk(level, new ChunkPos(pos.X >> 4, pos.Z >> 4));
        for (var y = pos.Y; y <= pos.Y + 1; y++)
        {
            var state = chunk is not null
                ? chunk.GetBlockState(pos.X, y, pos.Z)
                : level.GetBlockState(new BlockPos(pos.X, y, pos.Z)) ?? default;
            if (!state.FluidState.IsEmpty) return false;
            if (!state.IsAir && Block.IsShapeFullBlock(state.Owner.GetOcclusionShape(state))) return false;
        }
        return true;
    }
}
