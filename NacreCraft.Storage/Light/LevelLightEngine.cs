using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage.Chunk;

namespace NacreCraft.Storage.Light;

//LevelLightEngine, world lighting facade, maps to vanilla net.minecraft.world.level.lighting.LevelLightEngine
//Merges the block light and sky light engines into one LightEventListener that forwards uniformly
public class LevelLightEngine : LightEventListener
{
    public const int LightSectionPadding = 1;

    public static readonly LevelLightEngine Empty = new();

    private readonly LevelHeightAccessor _heightAccessor;
    private readonly LightEngine<BlockLightSectionStorage.BlockDataLayerStorageMap, BlockLightSectionStorage>? _blockEngine;
    private readonly LightEngine<SkyLightSectionStorage.SkyDataLayerStorageMap, SkyLightSectionStorage>? _skyEngine;

    public LevelLightEngine(LightChunkGetter chunkSource, bool hasBlockLight, bool hasSkyLight)
    {
        _heightAccessor = chunkSource.GetLevel();
        _blockEngine = hasBlockLight ? new BlockLightEngine(chunkSource) : null;
        _skyEngine = hasSkyLight ? new SkyLightEngine(chunkSource) : null;
    }

    //Copy constructor shares the underlying layer engines; the threaded wrapper keeps inner identity while using this engine
    protected LevelLightEngine(LevelLightEngine other)
    {
        _heightAccessor = other._heightAccessor;
        _blockEngine = other._blockEngine;
        _skyEngine = other._skyEngine;
    }

    private LevelLightEngine()
    {
        _heightAccessor = new SimpleLevelHeightAccessor(0, 0);
        _blockEngine = null;
        _skyEngine = null;
    }

    protected LevelHeightAccessor HeightAccessor => _heightAccessor;

    public virtual void CheckBlock(BlockPos pos)
    {
        _blockEngine?.CheckBlock(pos);
        _skyEngine?.CheckBlock(pos);
    }

    public virtual bool HasLightWork()
    {
        if (_skyEngine is not null && _skyEngine.HasLightWork()) return true;
        return _blockEngine is not null && _blockEngine.HasLightWork();
    }

    public virtual int RunLightUpdates() => RunLightUpdates(0);

    //RunLightUpdates passes the budget through to both layers; batching processes only a limited amount per round
    public virtual int RunLightUpdates(int budget)
    {
        var count = 0;
        if (_blockEngine is not null) count += _blockEngine.RunLightUpdates(budget);
        if (_skyEngine is not null) count += _skyEngine.RunLightUpdates(budget);
        return count;
    }

    public virtual void UpdateSectionStatus(SectionPos pos, bool sectionEmpty)
    {
        _blockEngine?.UpdateSectionStatus(pos, sectionEmpty);
        _skyEngine?.UpdateSectionStatus(pos, sectionEmpty);
    }

    public virtual void SetLightEnabled(ChunkPos pos, bool enable)
    {
        _blockEngine?.SetLightEnabled(pos, enable);
        _skyEngine?.SetLightEnabled(pos, enable);
    }

    public virtual void PropagateLightSources(ChunkPos pos)
    {
        _blockEngine?.PropagateLightSources(pos);
        _skyEngine?.PropagateLightSources(pos);
    }

    //getLayerListener returns the per-layer listener, or an empty implementation when that layer is disabled
    public virtual LayerLightEventListener GetLayerListener(LightLayer layer)
    {
        if (layer == LightLayer.Block)
        {
            if (_blockEngine is null) return DummyLightLayerEventListener.Instance;
            return _blockEngine;
        }
        if (_skyEngine is null) return DummyLightLayerEventListener.Instance;
        return _skyEngine;
    }

    public string GetDebugData(LightLayer layer, SectionPos pos)
    {
        if (layer == LightLayer.Block)
            return _blockEngine?.GetDebugData(pos.AsLong()) ?? "n/a";
        return _skyEngine?.GetDebugData(pos.AsLong()) ?? "n/a";
    }

    public SectionType GetDebugSectionType(LightLayer layer, SectionPos pos)
    {
        if (layer == LightLayer.Block)
        {
            if (_blockEngine is not null) return _blockEngine.GetDebugSectionType(pos.AsLong());
        }
        else if (_skyEngine is not null)
        {
            return _skyEngine.GetDebugSectionType(pos.AsLong());
        }
        return SectionType.Empty;
    }

    public virtual void QueueSectionData(LightLayer layer, SectionPos pos, DataLayer? data)
    {
        if (layer == LightLayer.Block) _blockEngine?.QueueSectionData(pos.AsLong(), data);
        else _skyEngine?.QueueSectionData(pos.AsLong(), data);
    }

    public virtual void RetainData(ChunkPos pos, bool retain)
    {
        _blockEngine?.RetainData(pos, retain);
        _skyEngine?.RetainData(pos, retain);
    }

    //GetLightSection returns the layer data for a section Y using the first stored layer with that Y; the overload below
    //takes the full section coordinates when the chunk is known
    public virtual DataLayer? GetLightSection(int sectionY, bool sky)
        => sky
            ? _skyEngine?.Storage.FindDataLayerBySectionY(sectionY)
            : _blockEngine?.Storage.FindDataLayerBySectionY(sectionY);

    public virtual DataLayer? GetLightSection(ChunkPos chunk, int sectionY, bool sky)
        => sky
            ? _skyEngine?.Storage.GetDataLayerData(SectionPos.AsLong(chunk.X, sectionY, chunk.Z))
            : _blockEngine?.Storage.GetDataLayerData(SectionPos.AsLong(chunk.X, sectionY, chunk.Z));

    public virtual DataLayer? GetLightSection(SectionPos pos, bool sky)
        => GetLightSection(new ChunkPos(pos.X, pos.Z), pos.Y, sky);

    public virtual int GetRawBrightness(BlockPos pos, int skyDampen)
    {
        var skyLight = _skyEngine is null ? 0 : _skyEngine.GetLightValue(pos) - skyDampen;
        var blockLight = _blockEngine is null ? 0 : _blockEngine.GetLightValue(pos);
        return Math.Max(blockLight, skyLight);
    }

    //lightOnInColumn, whether both light layers are enabled for that column
    public bool LightOnInColumn(long sectionZeroNode)
        => (_blockEngine is null || _blockEngine.Storage.LightOnInColumn(sectionZeroNode))
           && (_skyEngine is null || _skyEngine.Storage.LightOnInColumn(sectionZeroNode));

    public int GetLightSectionCount() => _heightAccessor.SectionsCount + 2;

    public int GetMinLightSection() => _heightAccessor.MinSectionY - 1;

    public int GetMaxLightSection() => GetMinLightSection() + GetLightSectionCount();
}
