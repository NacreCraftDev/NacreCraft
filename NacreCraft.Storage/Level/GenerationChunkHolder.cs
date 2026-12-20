using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage.Chunk;

namespace NacreCraft.Storage;

//GenerationChunkHolder chunk holder seen by generation stages, maps to vanilla net.minecraft.server.level.GenerationChunkHolder
//Adds the status the stage is working towards and the generated flag on top of ChunkHolder
public sealed class GenerationChunkHolder
{
    private ChunkAccess? _chunk;

    public GenerationChunkHolder(ChunkHolder holder)
    {
        Holder = holder ?? throw new ArgumentNullException(nameof(holder));
    }

    public ChunkHolder Holder { get; }

    public ChunkPos Pos => Holder.Pos;

    //Chunk the generation-side chunk; falls back to the holder's completed chunk
    public ChunkAccess? Chunk => _chunk ?? Holder.Chunk;

    public ChunkStatus CurrentStatus => Chunk?.ChunkStatus ?? ChunkStatus.EMPTY;

    public ChunkStatus TargetStatus { get; private set; } = ChunkStatus.EMPTY;

    //Generated whether the chunk reached or passed the target status
    public bool Generated => Chunk is { } chunk && chunk.ChunkStatus.IsOrAfter(TargetStatus);

    public void SetTargetStatus(ChunkStatus status) => TargetStatus = status;

    //SetChunk publishes the in-progress generated chunk to the generation holder
    public void SetChunk(ChunkAccess chunk)
    {
        ArgumentNullException.ThrowIfNull(chunk);
        _chunk = chunk;
    }

    //ClearChunk drops the generation-side reference, letting the holder's own chunk be read
    public void ClearChunk() => _chunk = null;
}
