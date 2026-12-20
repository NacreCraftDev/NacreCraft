using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Storage.Chunk;

namespace NacreCraft.Game.Server;

//SpawnFinder new-world spawn search, maps to the candidate chunk scan of vanilla MinecraftServer.setInitialSpawn
//From the suggested landing point it walks chunks in vanilla spiral order looking for a standable surface, stopping on the first hit
public static class SpawnFinder
{
    //CandidateRadius candidate chunk radius, maps to ±5 of vanilla Mth.square(11)
    private const int CandidateRadius = 5;

    //Find finds a safe spawn point; returns null when none, leaving the caller to keep the original value
    //suggestion is the suggested landing point; vanilla gives it by noise sampling, this takes the current spawn
    public static BlockPos? Find(PersistentServerLevel level, BlockPos suggestion, int minY)
    {
        var centerX = suggestion.X >> 4;
        var centerZ = suggestion.Z >> 4;
        var offsetX = 0;
        var offsetZ = 0;
        var stepX = 0;
        var stepZ = -1;
        for (var i = 0; i < (CandidateRadius * 2 + 1) * (CandidateRadius * 2 + 1); i++)
        {
            if (Math.Abs(offsetX) <= CandidateRadius && Math.Abs(offsetZ) <= CandidateRadius
                && FindInChunk(level, new ChunkPos(centerX + offsetX, centerZ + offsetZ), minY) is { } found)
                return found;
            //Vanilla spiral stepping turning at corners; the order participates in the selection result and must not change
            if (offsetX == offsetZ || (offsetX < 0 && offsetX == -offsetZ)
                || (offsetX > 0 && offsetX == 1 - offsetZ))
                (stepX, stepZ) = (-stepZ, stepX);
            offsetX += stepX;
            offsetZ += stepZ;
        }
        return null;
    }

    //FindInChunk scans the chunk column by column for the first safe landing point, maps to vanilla PlayerSpawnFinder.getSpawnPosInChunk
    private static BlockPos? FindInChunk(PersistentServerLevel level, ChunkPos pos, int minY)
    {
        if (level.GetChunkSync(pos) is null) return null;
        CollisionGetter collision = new LevelCollisionGetter(level, level.MinSectionY, level.SectionsCount);
        return PlayerSpawnFinder.FindSpawnInChunk(level, pos,
            (state, at) => Block.IsFaceFull(
                CollisionContext.Empty.GetCollisionShape(state, collision, at), Direction.Up),
            null);
    }
}
