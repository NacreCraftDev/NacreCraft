using NacreCraft.Registry;
using NacreCraft.Storage.Chunk;

namespace NacreCraft.Storage;

//ChunkGenerationTask one chunk's ascent to a target status, maps to vanilla net.minecraft.server.level.ChunkGenerationTask
//The task scheduler creates it when a ticket asks for a status the chunk does not have yet
public sealed class ChunkGenerationTask
{
    public ChunkGenerationTask(ChunkHolder holder, ChunkStatus targetStatus)
    {
        Holder = holder ?? throw new ArgumentNullException(nameof(holder));
        TargetStatus = targetStatus ?? throw new ArgumentNullException(nameof(targetStatus));
    }

    public ChunkGenerationTask(GenerationChunkHolder holder, ChunkStatus targetStatus)
    {
        ArgumentNullException.ThrowIfNull(holder);
        GenerationHolder = holder;
        Holder = holder.Holder;
        TargetStatus = targetStatus ?? throw new ArgumentNullException(nameof(targetStatus));
    }

    public ChunkHolder Holder { get; }

    //GenerationHolder the generation-side view when the task was scheduled by GeneratingChunkMap
    public GenerationChunkHolder? GenerationHolder { get; }

    public ChunkStatus TargetStatus { get; private set; }

    //Started whether the task already handed work to a stage
    public bool Started { get; private set; }

    //MarkStarted records that the task began, maps to vanilla the started flag
    public void MarkStarted() => Started = true;

    //AdvanceTarget raises the target when a ticket asks for a further status
    public void AdvanceTarget(ChunkStatus targetStatus)
    {
        ArgumentNullException.ThrowIfNull(targetStatus);
        if (!targetStatus.IsOrAfter(TargetStatus)) return;
        TargetStatus = targetStatus;
        GenerationHolder?.SetTargetStatus(targetStatus);
    }

    //IsComplete whether the chunk reached or passed the target status
    public bool IsComplete
    {
        get
        {
            var chunk = GenerationHolder?.Chunk ?? Holder.Chunk;
            return chunk is not null && chunk.ChunkStatus.IsOrAfter(TargetStatus);
        }
    }
}
