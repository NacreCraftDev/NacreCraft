using NacreCraft.Codec;
using NacreCraft.Game.World.Level.LevelGen.Features.Impl.Nether;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Chunk;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using PosCodec = NacreCraft.Game.World.Level.LevelGen.Placement.BlockPosCodec;

namespace NacreCraft.Game.World.Level.Block;

//TheEndGatewayBlockEntity end gateway block entity, maps to vanilla net.minecraft.world.level.block.entity.TheEndGatewayBlockEntity
//Stores the spawn animation age, the teleport cooldown, the cached exit portal and the exact flag, and looks up or creates an exit in the end
public class TheEndGatewayBlockEntity : TheEndPortalBlockEntity, IBlockEntityTriggerEvent
{
    //SPAWN_TIME ticks the gateway takes to reach full spawn animation, maps to vanilla SPAWN_TIME
    public const int SpawnTime = 200;

    //COOLDOWN_TIME ticks the gateway refuses another teleport after one entity uses it, maps to vanilla COOLDOWN_TIME
    public const int CooldownTime = 40;

    //ATTENTION_INTERVAL ticks between automatic cooldown pulses, maps to vanilla ATTENTION_INTERVAL
    public const int AttentionInterval = 2400;

    //GateWayHeightAboveSurface blocks above the found exit position the created return gateway sits, maps to vanilla GATEWAY_HEIGHT_ABOVE_SURFACE
    public const int GatewayHeightAboveSurface = 10;

    private const long DefaultAge = 0L;
    private const bool DefaultExactTeleport = false;

    private long _age = DefaultAge;
    private int _teleportCooldown;
    private BlockPos? _exitPortal;
    private bool _exactTeleport = DefaultExactTeleport;

    public TheEndGatewayBlockEntity(BlockPos pos) : base(BlockEntityTypes.END_GATEWAY, pos) { }

    public TheEndGatewayBlockEntity(BlockPos pos, BlockState state) : this(pos) { }

    //Age ticks the gateway has existed, maps to vanilla age
    public long Age => _age;

    //TeleportCooldown remaining cooldown ticks before another teleport, maps to vanilla teleportCooldown
    public int TeleportCooldown => _teleportCooldown;

    //ExitPortal the cached exit position, null when it still has to be found, maps to vanilla exitPortal
    public BlockPos? ExitPortal => _exitPortal;

    //ExactTeleport whether the exit position is used as is instead of searching for the tallest block over it, maps to vanilla exactTeleport
    public bool ExactTeleport => _exactTeleport;

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        tag.PutLong("Age", _age);
        if (_exitPortal is { } exitPortal)
            tag.Store("exit_portal", PosCodec.Instance, NbtOps.Instance, exitPortal);
        if (_exactTeleport) tag.PutBoolean("ExactTeleport", true);
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        _age = tag.GetLongOr("Age", DefaultAge);
        var exit = tag.Read("exit_portal", PosCodec.Instance, NbtOps.Instance);
        _exitPortal = exit.IsPresent && IsInSpawnableBounds(exit.Get()) ? exit.Get() : null;
        _exactTeleport = tag.GetBooleanOr("ExactTeleport", DefaultExactTeleport);
    }

    //BeamAnimationTick advances the visual spawn beam, maps to vanilla beamAnimationTick
    public static void BeamAnimationTick(ServerLevel level, BlockPos pos, BlockState state,
        TheEndGatewayBlockEntity entity)
    {
        entity._age++;
        if (entity.IsCoolingDown()) entity._teleportCooldown--;
    }

    //PortalTick advances the server gateway: spawning animation, cooldown decay and the periodic cooldown pulse, maps to vanilla portalTick
    public static void PortalTick(ServerLevel level, BlockPos pos, BlockState state, TheEndGatewayBlockEntity entity)
    {
        var wasSpawning = entity.IsSpawning();
        var wasCoolingDown = entity.IsCoolingDown();
        entity._age++;
        if (wasCoolingDown)
        {
            entity._teleportCooldown--;
        }
        else if (entity._age % AttentionInterval == 0)
        {
            TriggerCooldown(level, pos, state, entity);
        }
        if (wasSpawning != entity.IsSpawning() || wasCoolingDown != entity.IsCoolingDown())
            entity.MarkUpdated();
    }

    //Tick routes the block entity through the server portal tick, maps to vanilla BlockEntity.tick -> portalTick
    public override void Tick()
    {
        if (Level is not ServerLevel level) return;
        var state = level.GetBlockState(Pos) ?? Blocks.GetState("end_gateway");
        PortalTick(level, Pos, state, this);
    }

    public bool IsSpawning() => _age < SpawnTime;

    public bool IsCoolingDown() => _teleportCooldown > 0;

    //GetSpawnPercent linear spawn progress clamped to 0..1, maps to vanilla getSpawnPercent
    public float GetSpawnPercent(float partialTick)
        => Mth.Clamp((_age + partialTick) / (float)SpawnTime, 0f, 1f);

    //GetCooldownPercent linear cooldown progress clamped to 0..1, maps to vanilla getCooldownPercent
    public float GetCooldownPercent(float partialTick)
        => 1f - Mth.Clamp((_teleportCooldown - partialTick) / CooldownTime, 0f, 1f);

    //TriggerCooldown puts the gateway on a 40 tick cooldown, broadcasts block event 1 and marks the data changed
    //Maps to vanilla TheEndGatewayBlockEntity.triggerCooldown
    public static void TriggerCooldown(ServerLevel level, BlockPos pos, BlockState state,
        TheEndGatewayBlockEntity entity)
    {
        entity._teleportCooldown = CooldownTime;
        level.BlockEvent(pos, state.Owner, 1, 0);
        entity.MarkUpdated();
    }

    //TriggerEvent handles block event 1 by starting the teleport cooldown, maps to vanilla triggerEvent
    public bool TriggerEvent(int paramA, int paramB)
    {
        if (paramA != 1) return false;
        _teleportCooldown = CooldownTime;
        return true;
    }

    //GetPortalPosition returns the destination position, creating the exit portal when the gateway was placed without one
    //Maps to vanilla TheEndGatewayBlockEntity.getPortalPosition
    public Vec3? GetPortalPosition(ServerLevel currentLevel, BlockPos portalEntryPos)
    {
        if (_exitPortal is null && currentLevel.Dimension == LevelKeys.END.Identifier)
        {
            var exitPortalPos = FindOrCreateValidTeleportPos(currentLevel, portalEntryPos)
                .Offset(0, GatewayHeightAboveSurface, 0);
            SpawnGatewayPortal(currentLevel, exitPortalPos, new EndGatewayConfiguration(portalEntryPos, false));
            SetExitPosition(exitPortalPos, _exactTeleport);
        }
        if (_exitPortal is { } exitPortal)
        {
            var destination = _exactTeleport ? exitPortal : FindExitPosition(currentLevel, exitPortal);
            return Vec3.AtBottomCenterOf(destination);
        }
        return null;
    }

    //FindExitPosition finds the tallest non-bedrock block around the exit portal position, maps to vanilla findExitPosition
    private static BlockPos FindExitPosition(ServerLevel level, BlockPos exitPortal)
        => FindTallestBlock(level, exitPortal.Offset(0, 2, 0), 5, false).Offset(0, 1, 0);

    //FindOrCreateValidTeleportPos scans outward into empty end chunks, picks a valid end stone spawn or grows an end island
    //Maps to vanilla findOrCreateValidTeleportPos
    private static BlockPos FindOrCreateValidTeleportPos(ServerLevel level, BlockPos endGatewayPos)
    {
        var tentativeXZ = FindExitPortalXZPosTentative(level, endGatewayPos);
        var exitPortalPos = FindValidSpawnInChunk(GetChunk(level, tentativeXZ));
        if (exitPortalPos is null)
        {
            var newExitPortalPos = new BlockPos(Mth.Floor(tentativeXZ.X + 0.5), 75, Mth.Floor(tentativeXZ.Z + 0.5));
            SpawnEndIsland(level, newExitPortalPos);
            exitPortalPos = newExitPortalPos;
        }
        return FindTallestBlock(level, exitPortalPos.Value, 16, true);
    }

    //FindExitPortalXZPosTentative walks 1024 blocks out along the gateway direction and skips non-empty and empty chunks
    //Maps to vanilla findExitPortalXZPosTentative
    private static Vec3 FindExitPortalXZPosTentative(ServerLevel level, BlockPos endGatewayPos)
    {
        var direction = new Vec3(endGatewayPos.X, 0.0, endGatewayPos.Z).Normalize();
        var pos = direction.Multiply(1024.0);
        var chunkLimit = 16;
        while (!IsChunkEmpty(level, pos) && chunkLimit-- > 0)
            pos = pos.Add(direction.Multiply(-16.0));
        chunkLimit = 16;
        while (IsChunkEmpty(level, pos) && chunkLimit-- > 0)
            pos = pos.Add(direction.Multiply(16.0));
        return pos;
    }

    //IsChunkEmpty whether every section of the chunk containing the position is all air, maps to vanilla isChunkEmpty
    private static bool IsChunkEmpty(ServerLevel level, Vec3 pos)
    {
        var chunk = GetChunk(level, pos);
        if (chunk is null) return true;
        for (var sectionY = chunk.MaxSectionY; sectionY >= chunk.MinSectionY; sectionY--)
        {
            var section = chunk.GetSection(sectionY);
            if (section is not null && !section.HasOnlyAir()) return false;
        }
        return true;
    }

    //GetChunk resolves the chunk containing the position, maps to vanilla getChunk(Level, Vec3)
    private static ChunkAccess? GetChunk(ServerLevel level, Vec3 pos)
        => level.GetChunk(new ChunkPos(Mth.Floor(pos.X / 16.0), Mth.Floor(pos.Z / 16.0)));

    //FindTallestBlock finds the highest collision-full block in a square around the origin, optionally skipping bedrock
    //Maps to vanilla findTallestBlock
    private static BlockPos FindTallestBlock(ServerLevel level, BlockPos around, int distance, bool allowBedrock)
    {
        BlockPos? tallest = null;
        for (var xd = -distance; xd <= distance; xd++)
        for (var zd = -distance; zd <= distance; zd++)
        {
            if (xd == 0 && zd == 0 && !allowBedrock) continue;
            for (var y = level.MaxBuildHeight - 1; y > (tallest?.Y ?? level.MinBuildHeight); y--)
            {
                var pos = new BlockPos(around.X + xd, y, around.Z + zd);
                var state = level.GetBlockState(pos);
                if (state is null) continue;
                if (!IsCollisionShapeFullBlock(state.Value, pos)) continue;
                if (!allowBedrock && state.Value.Owner.Id.Path == "bedrock") continue;
                tallest = pos;
                break;
            }
        }
        return tallest ?? around;
    }

    //FindValidSpawnInChunk picks the end stone closest to the origin with two air cells above it, maps to vanilla findValidSpawnInChunk
    private static BlockPos? FindValidSpawnInChunk(ChunkAccess? chunk)
    {
        if (chunk is null) return null;
        var chunkPos = chunk.Pos;
        var startX = chunkPos.MinBlockX;
        var startZ = chunkPos.MinBlockZ;
        var maxY = chunk.MaxSectionY * 16 + 15;
        BlockPos? closest = null;
        var closestDistance = 0.0;
        for (var x = startX; x <= chunkPos.MaxBlockX; x++)
        for (var z = startZ; z <= chunkPos.MaxBlockZ; z++)
        for (var y = 30; y <= maxY; y++)
        {
            var pos = new BlockPos(x, y, z);
            var state = chunk.GetBlockState(x, y, z);
            if (state.Owner.Id.Path != "end_stone") continue;
            var above = new BlockPos(x, y + 1, z);
            var above2 = new BlockPos(x, y + 2, z);
            if (IsCollisionShapeFullBlock(chunk.GetBlockState(x, y + 1, z), above)
                || IsCollisionShapeFullBlock(chunk.GetBlockState(x, y + 2, z), above2)) continue;
            var dx = x + 0.5;
            var dy = y + 0.5;
            var dz = z + 0.5;
            var distance = dx * dx + dy * dy + dz * dz;
            if (closest is not null && !(distance < closestDistance)) continue;
            closest = pos;
            closestDistance = distance;
        }
        return closest;
    }

    private static bool IsCollisionShapeFullBlock(BlockState state, BlockPos pos)
        => state.Owner is BlockBehaviour behaviour
           && behaviour.IsCollisionShapeFullBlock(state, EmptyBlockGetter.Instance, pos);

    //SpawnEndIsland grows an end island at the fallback exit position, maps to vanilla spawnEndIsland
    private static void SpawnEndIsland(ServerLevel level, BlockPos pos)
    {
        EnsureChunkLoaded(level, pos);
        EndIslandFeature.PlaceAt(level, pos, RandomSource.Create(pos.AsLong()));
    }

    //SpawnGatewayPortal creates the exit end gateway and writes its destination data, maps to vanilla spawnGatewayPortal
    private static void SpawnGatewayPortal(ServerLevel level, BlockPos pos, EndGatewayConfiguration config)
    {
        EnsureChunkLoaded(level, pos);
        EndGatewayFeature.PlaceAt(level, pos, config);
    }

    //EnsureChunkLoaded makes the target chunk live before placing feature blocks directly through SetBlock
    private static void EnsureChunkLoaded(ServerLevel level, BlockPos pos)
    {
        var chunkPos = new ChunkPos(pos.X >> 4, pos.Z >> 4);
        if (level is PersistentServerLevel persistent)
            _ = persistent.GetChunkSync(chunkPos);
        else
            _ = level.GetChunk(chunkPos);
    }

    //ShouldRenderFace checks the face between this gateway and its neighbor using the occlusion shapes
    //Maps to vanilla TheEndGatewayBlockEntity.shouldRenderFace
    public override bool ShouldRenderFace(Direction direction)
    {
        if (Level is not ServerLevel level) return base.ShouldRenderFace(direction);
        var state = level.GetBlockState(Pos) ?? Blocks.GetState("end_gateway");
        var neighbor = level.GetBlockState(Pos.Offset(direction)) ?? Blocks.AIR.DefaultBlockState;
        var occluder = neighbor.Owner.CanOcclude
            ? neighbor.Owner.GetOcclusionShape(neighbor).GetFaceShape(direction.Opposite)
            : Shapes.Empty();
        if (ReferenceEquals(occluder, Shapes.Block())) return false;
        if (state.Owner is BlockBehaviour behaviour && behaviour.SkipRendering(state, neighbor, direction))
            return false;
        if (occluder.IsEmpty) return true;
        var face = state.Owner.CanOcclude
            ? state.Owner.GetOcclusionShape(state).GetFaceShape(direction)
            : Shapes.Empty();
        if (face.IsEmpty) return true;
        return Shapes.JoinIsNotEmpty(face, occluder, BooleanOps.OnlyFirst);
    }

    //GetParticleAmount counts the faces visible to the particle spawner, maps to vanilla getParticleAmount
    public int GetParticleAmount()
    {
        var count = 0;
        foreach (var direction in Direction.Values)
            if (ShouldRenderFace(direction)) count++;
        return count;
    }

    //SetExitPosition sets the cached exit position and exact flag, maps to vanilla setExitPosition
    public void SetExitPosition(BlockPos exactPosition, bool exact)
    {
        _exactTeleport = exact;
        _exitPortal = exactPosition;
        MarkUpdated();
    }

    //MarkUpdated syncs block entity data to clients, maps to vanilla setChanged
    private void MarkUpdated() => Level?.BlockEntityChanged(Pos);

    //IsInSpawnableBounds whether the position lies inside the vanilla spawnable bounds, maps to vanilla Level.isInSpawnableBounds
    private static bool IsInSpawnableBounds(BlockPos pos)
        => Math.Abs(pos.X) <= 29999999 && Math.Abs(pos.Z) <= 29999999
           && pos.Y >= -64 && pos.Y <= 319;
}
