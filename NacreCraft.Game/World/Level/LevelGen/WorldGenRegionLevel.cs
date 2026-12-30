using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Chunk;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.LevelGen;

//WorldGenRegionLevel adapts a WorldGenRegion to the ServerLevel surface spawn rules and mob finalization expect
//Read-only queries are delegated to the region; entities added during generation are routed through the region sink
public sealed class WorldGenRegionLevel : SimpleServerLevel
{
    private readonly WorldGenRegion _region;

    public WorldGenRegionLevel(WorldGenRegion region)
        : base(region.HostLevel?.Dimension ?? Identifier.WithDefaultNamespace("overworld"),
            region.HostLevel?.DataVersion ?? 0,
            region.HostLevel?.RegistryAccess)
    {
        _region = region;
        if (region.HostLevel is { } host)
        {
            Seed = host.Seed;
            GameTime = host.GameTime;
            DifficultyName = host.DifficultyName;
            WorldBorder = host.WorldBorder;
            EnvironmentAttributes = host.EnvironmentAttributes;
            EnabledFeatures = host.EnabledFeatures;
        }
        else
        {
            Seed = region.Seed;
        }
        Random = region.Random;
    }

    public WorldGenRegion Region => _region;

    public override GameRuleMap? GameRules => _region.GameRules;

    public override int MinBuildHeight => _region.MinSectionY * 16;

    public override int MaxBuildHeight => (_region.MaxSectionY + 1) * 16;

    public override ChunkAccess? GetChunk(ChunkPos pos) => _region.GetChunk(pos.X, pos.Z);

    public override ChunkAccess? GetLoadedChunk(ChunkPos pos) => _region.GetChunk(pos.X, pos.Z);

    public override BlockState? GetBlockState(BlockPos pos) => _region.GetBlockState(pos);

    public override Holder<Biome>? GetBiome(BlockPos pos) => _region.GetBiome(pos);

    public override int GetHeight(NacreCraft.Registry.Heightmap.Types type, int x, int z)
        => _region.GetHeight(type, x, z);

    public override int GetMaxLocalRawBrightness(BlockPos pos) => _region.GetMaxLocalRawBrightness(pos);

    public override int GetLightValue(LightLayer layer, BlockPos pos)
        => _region.HostLevel?.GetLightValue(layer, pos) ?? 0;

    public override bool AddEntity(NacreCraft.Registry.Entity entity)
    {
        _region.AddGeneratedEntity(entity);
        return true;
    }
}
