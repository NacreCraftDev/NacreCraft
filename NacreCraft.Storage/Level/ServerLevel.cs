using NacreCraft.Config;
using NacreCraft.Logging;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage.Light;
using NacreCraft.Storage.Redstone;
using NacreCraft.Storage.Ticks;
using NacreCraft.Storage.Updates;
using NacreCraft.Util;
using NacreCraft.Util.Random;

namespace NacreCraft.Storage;

//ServerLevel, server level abstract class, maps to vanilla net.minecraft.world.level.ServerLevel
//Holds the dimension identifier and the level data access entry point; the block update chain also lives here as the single entry point for all world changes
//Implements ILevelReader, exposing the set of reads the predicate layer needs to the Registry side
public abstract class ServerLevel : ILevelReader, IBlockReader, NacreCraft.Registry.IEntityInsideHost,
    NacreCraft.Registry.IEntityBlockEffectHost
{
    //HorizontalLimit, the horizontal world bound, the vanilla ±30,000,000 block limit
    private const int HorizontalLimit = 30000000;

    //VerticalLimit, the vertical bound an entity may be placed in, the vanilla ±20,000,000 limit
    private const int VerticalLimit = 20000000;

    //Built lazily; it cannot be built during construction before the instance is ready
    private INeighborUpdater? _neighborUpdater;

    //Dimension, the dimension registry name such as the nether/end
    public abstract Identifier Dimension { get; }

    //DataVersion, the level data version used by the DataFixer upgrade check
    public abstract int DataVersion { get; }

    //RegistryAccess, the registry access entry point used by Codec parsing for lookups
    //Subclasses provide the concrete RegistryAccess instance, maps to vanilla serverLevel.registryAccess()
    public abstract RegistryAccess RegistryAccess { get; }

    //GetChunk gets the chunk access instance by ChunkPos, maps to vanilla getChunk
    //Returns null when the chunk is not loaded; subclasses provide the concrete load logic
    public abstract ChunkAccess? GetChunk(ChunkPos pos);

    //GetNextEntityId allocates the next available entity id, maps to vanilla ServerLevel.getNextEntityId
    //No dedup by default; only persistent levels know which entities they hold, subclasses override to wire in the occupancy check
    public virtual int GetNextEntityId() => NacreCraft.Registry.Entity.NextEntityId(_ => false);

    //AddEntity adds a fresh entity to the level, maps to vanilla Level.addFreshEntity
    //The abstract base carries no entity storage; persistent levels override it and forward to the entity manager
    public virtual bool AddEntity(NacreCraft.Registry.Entity entity) => false;

    //GetEntity looks up an entity by uuid, maps to vanilla Level.getEntity(uuid)
    //The abstract base has no entity storage; persistent levels override it and query the entity manager
    public virtual NacreCraft.Registry.Entity? GetEntity(Guid uuid) => null;

    //DataStorage world-level saved data storage attached by the server, maps to vanilla Level.getDataStorage
    public SavedDataStorage? DataStorage { get; set; }

    //ChunkGeneratorObject the Game-layer chunk generator of this level, kept as object because Storage cannot reference Game types
    public object? ChunkGeneratorObject { get; set; }

    //StructureManagerObject the Game-layer structure manager attached to this level, kept as object for the same layering reason
    public object? StructureManagerObject { get; set; }

    //GameRulesProvider supplies the game rule data of a level, maps to vanilla Level.getGameRules
    //The rules live on the server and the level does not reference it, so the server installs the provider at startup
    public static Func<GameRuleMap>? GameRulesProvider { get; set; }

    //GameRules the game rule data of this level, null until the server installed the provider
    public virtual GameRuleMap? GameRules => GameRulesProvider?.Invoke();

    //ParticlesHook broadcasts one particle to the clients that should see it
    //The server installs it because delivery needs the player list, which the level does not reference
    //The particle itself is passed as object for the same reason: the particle types sit above storage
    public static Action<ServerLevel, object, Vec3, Vec3, float, int>? ParticlesHook { get; set; }

    //SendParticles spawns count particles around a position and tells the clients, maps to vanilla Level.sendParticles
    public void SendParticles(object particle, Vec3 pos, Vec3 delta, float speed, int count)
        => ParticlesHook?.Invoke(this, particle, pos, delta, speed, count);

    //SendParticles overload with no spread, maps to vanilla sendParticles(particle, x, y, z, count, dx, dy, dz, speed)
    public void SendParticles(object particle, Vec3 pos, int count) => SendParticles(particle, pos, Vec3.Zero, 0.0f, count);

    //EntityEventHook broadcasts an entity animation/sound event to clients, maps to vanilla ServerLevel.broadcastEntityEvent
    //The server installs it because packet delivery needs the player list, which the level does not reference
    public static Action<ServerLevel, NacreCraft.Registry.Entity, byte>? EntityEventHook { get; set; }

    //BroadcastEntityEvent sends an entity event such as zombie cure start to tracking clients, maps to vanilla broadcastEntityEvent
    public void BroadcastEntityEvent(NacreCraft.Registry.Entity entity, byte eventId)
        => EntityEventHook?.Invoke(this, entity, eventId);

    //GameEventHook receives a dispatched game event; the game layer injects it because the dispatcher sits above storage
    public static Action<ServerLevel, NacreCraft.Registry.Entity?, NacreCraft.Registry.GameEvent, Vec3,
        NacreCraft.Registry.GameEvent.Context>? GameEventHook { get; set; }

    //GameEvent posts a game event at a position, maps to vanilla Level.gameEvent
    public void GameEvent(NacreCraft.Registry.Entity? source, NacreCraft.Registry.GameEvent gameEvent, Vec3 pos)
        => GameEvent(source, gameEvent, pos, NacreCraft.Registry.GameEvent.Context.Of(source, null));

    //GameEvent posts a game event with an explicit context, maps to vanilla Level.gameEvent(Entity, GameEvent, Vec3, Context)
    public void GameEvent(NacreCraft.Registry.Entity? source, NacreCraft.Registry.GameEvent gameEvent, Vec3 pos,
        NacreCraft.Registry.GameEvent.Context context)
        => GameEventHook?.Invoke(this, source, gameEvent, pos, context);

    //GameEvent posts a game event at a block position, maps to vanilla Level.gameEvent(Entity, GameEvent, BlockPos)
    public void GameEvent(NacreCraft.Registry.Entity? source, NacreCraft.Registry.GameEvent gameEvent, BlockPos pos)
        => GameEvent(source, gameEvent, new Vec3(pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5));

    //RespawnData the world respawn point used by natural spawn exclusion, maps to vanilla LevelData.RespawnData
    public NacreCraft.Storage.RespawnData? WorldRespawnData { get; set; }

    //GetAllEntities enumerates loaded entities for natural spawn bookkeeping, maps to vanilla getAllEntities
    public virtual IEnumerable<NacreCraft.Registry.Entity> GetAllEntities() => Enumerable.Empty<NacreCraft.Registry.Entity>();

    //GetEntitiesOfClass entities in the area whose runtime type matches, maps to vanilla getEntitiesOfClass
    //The base level has no entity index, so a level without entity management answers empty; PersistentServerLevel overrides it
    public virtual IReadOnlyList<T> GetEntitiesOfClass<T>(AABB area, Predicate<T>? selector = null)
        where T : NacreCraft.Registry.Entity
        => Array.Empty<T>();

    //GameTime, the total world game time
    public long GameTime { get; set; }

    //Seed, the world generation seed read by positional randomness such as trial spawner display item selection
    public long Seed { get; set; }

    //GetSeed returns the world generation seed, maps to vanilla ServerLevel.getSeed
    public virtual long GetSeed() => Seed;

    //EnvironmentAttributes environment attribute reader sampled by gameplay, maps to vanilla ServerLevel.environmentAttributes
    public NacreCraft.Registry.Environment.EnvironmentAttributeReader EnvironmentAttributes { get; set; }
        = NacreCraft.Registry.Environment.EnvironmentAttributeReader.Empty;

    public virtual NacreCraft.Registry.Environment.EnvironmentAttributeReader GetEnvironmentAttributes() => EnvironmentAttributes;

    //PoiManagerOrNull the point of interest store, null for levels that do not carry one
    public virtual SimplePoiManager? PoiManagerOrNull => null;

    //DifficultyName the world difficulty key, mirrors LevelData and is kept in sync by the server layer
    public string DifficultyName { get; set; } = "normal";

    //WorldBorder, world border; the server assembles a save instance, and without it this is the default max-size border
    public WorldBorder WorldBorder { get; set; } = new();

    //MinBuildHeight, the dimension's lowest placeable height; defaults to the vanilla overworld value, subclasses override with the real sections
    public virtual int MinBuildHeight => -64;

    //MaxBuildHeight, the exclusive upper bound of the dimension's placeable height; defaults to the vanilla overworld value
    public virtual int MaxBuildHeight => 320;

    //ORainLevel, the previous tick's rain level, paired with RainLevel for render interpolation, maps to vanilla oRainLevel
    public float ORainLevel { get; set; }

    //RainLevel, the current rain level 0-1, easing toward the weather target each tick
    public float RainLevel { get; set; }

    //OThunderLevel, the previous tick's thunder level, maps to vanilla oThunderLevel
    public float OThunderLevel { get; set; }

    //ThunderLevel, the current thunder level 0-1
    public float ThunderLevel { get; set; }

    //GetRainLevel interpolates the rain level by partial tick, maps to vanilla getRainLevel
    public float GetRainLevel(float deltaPartialTick) => Mth.Lerp(deltaPartialTick, ORainLevel, RainLevel);

    //SetRainLevel sets the rain level directly and aligns the previous value, maps to vanilla setRainLevel
    public void SetRainLevel(float rainLevel)
    {
        var clamped = Mth.Clamp(rainLevel, 0.0f, 1.0f);
        ORainLevel = clamped;
        RainLevel = clamped;
    }

    //GetThunderLevel scales the thunder level by the rain level, maps to vanilla getThunderLevel
    public float GetThunderLevel(float deltaPartialTick)
        => Mth.Lerp(deltaPartialTick, OThunderLevel, ThunderLevel) * GetRainLevel(deltaPartialTick);

    //SetThunderLevel sets the thunder level directly and aligns the previous value, maps to vanilla setThunderLevel
    public void SetThunderLevel(float thunderLevel)
    {
        var clamped = Mth.Clamp(thunderLevel, 0.0f, 1.0f);
        OThunderLevel = clamped;
        ThunderLevel = clamped;
    }

    //CanHaveWeather, whether the dimension has weather, maps to vanilla canHaveWeather
    //The vanilla test is no sky light or a ceiling or the end meaning no weather; this project currently has only the overworld as a dimension that can rain
    public virtual bool CanHaveWeather() => true;

    //IsRaining, whether it is raining, threshold 0.2, maps to vanilla isRaining
    public bool IsRaining => CanHaveWeather() && GetRainLevel(1.0f) > 0.2f;

    //IsThundering, whether it is thundering, threshold 0.9, maps to vanilla isThundering
    public bool IsThundering => CanHaveWeather() && GetThunderLevel(1.0f) > 0.9;

    //DayTime, day-night time cycling 0-23999; a legacy field only used as a transition in the command layer
    public long DayTime { get; set; }

    //DefaultClock, the dimension's default clock, maps to vanilla DimensionType.defaultClock, assembled by the server
    public Holder<WorldClock>? DefaultClock { get; set; }

    //NeighborUpdater, the update dispatcher; both the neighbor update and shape update channels queue through it
    public INeighborUpdater NeighborUpdater
        => _neighborUpdater ??= new CollectingNeighborUpdater(this, MaxChainedNeighborUpdates);

    //MaxChainedNeighborUpdates, the chained update limit; a negative value means unlimited
    protected virtual int MaxChainedNeighborUpdates => SharedConstants.MaxChainedNeighborUpdates;

    //BlockUpdateSink, the Game-layer side-effect sink of the update chain; without injection block entity removal and destroy side effects are missing
    public IBlockUpdateSink? BlockUpdateSink { get; set; }

    //BlockEntityBridge, the bridge for saving and cleaning block entities; without injection chunks are written without block entities
    public IBlockEntityBridge? BlockEntityBridge { get; set; }

    //StructureDataBridge, the save bridge for structure placements; without injection chunks are written without a structures section
    public IStructureDataBridge? StructureDataBridge { get; set; }

    //Random, the level random source, used by scheduled and random ticks
    public RandomSource Random { get; set; } = RandomSource.Create();

    //EnabledFeatures the feature flags of the world, maps to vanilla Level.enabledFeatures
    //The experimental redstone evaluator checks whether the redstone experiments are on
    public NacreCraft.Registry.Flag.FeatureFlagSet EnabledFeatures { get; set; } =
        NacreCraft.Registry.Flag.FeatureFlagSet.Of();

    //IsHandlingTick, whether a level tick is being processed, maps to vanilla ServerLevel.handlingTick
    //Set true by the server main loop at the start of a level tick and false after block events run
    //Piston retraction checks use it: a retraction signal in the same tick means the push is not done yet and must downgrade to a drop
    public bool IsHandlingTick { get; set; }

    //_subTickCount, the enqueue order within the same tick, maps to vanilla Level.subTickCount
    private long _subTickCount;
    private LevelTicks<NacreCraft.Registry.Block>? _blockTicks;
    private LevelTicks<NacreCraft.Registry.Fluid>? _fluidTicks;
    //_blockEvents, the block event queue, insertion-ordered and deduplicated, maps to vanilla ServerLevel.blockEvents
    private readonly LinkedList<BlockEventData> _blockEvents = new();
    private readonly HashSet<BlockEventData> _blockEventSet = new();
    private readonly List<BlockEventData> _blockEventsToReschedule = new();
    //_tickRegisteredChunks, chunks with a registered scheduled tick container, avoiding duplicate registration
    private readonly HashSet<long> _tickRegisteredChunks = new();

    //BlockTicks, the block scheduled tick collection, built lazily
    public LevelTicks<NacreCraft.Registry.Block> BlockTicks
        => _blockTicks ??= new LevelTicks<NacreCraft.Registry.Block>(IsPositionTicking);

    //FluidTicks, the fluid scheduled tick collection, built lazily
    public LevelTicks<NacreCraft.Registry.Fluid> FluidTicks
        => _fluidTicks ??= new LevelTicks<NacreCraft.Registry.Fluid>(IsPositionTicking);

    //IsPositionTicking, whether the chunk is within the tickable range; all allowed by default, the server narrows it by view distance
    protected virtual bool IsPositionTicking(long chunkKey) => true;

    //EnsureChunkTicksRegistered registers the chunk's scheduled tick container and does nothing when already registered
    //Cannot rely only on the chunk load callback; the path that retrieves a chunk directly through GetChunk does not trigger it
    //Unpack happens on first registration, converting relative delays from disk into absolute ticks against the current game tick
    public void EnsureChunkTicksRegistered(ChunkAccess chunk)
    {
        if (!_tickRegisteredChunks.Add(ChunkPos.Pack(chunk.Pos.X, chunk.Pos.Z))) return;
        chunk.BlockTicks.Unpack(GameTime);
        BlockTicks.AddContainer(chunk.Pos, chunk.BlockTicks);
        chunk.FluidTicks.Unpack(GameTime);
        FluidTicks.AddContainer(chunk.Pos, chunk.FluidTicks);
    }

    //EnsureChunkTicksRegistered registers by coords; if the chunk cannot be fetched it retries next time
    public void EnsureChunkTicksRegistered(ChunkPos pos)
    {
        if (_tickRegisteredChunks.Contains(ChunkPos.Pack(pos.X, pos.Z))) return;
        var chunk = GetChunk(pos);
        if (chunk is not null) EnsureChunkTicksRegistered(chunk);
    }

    //UnregisterChunkTicks detaches the chunk's scheduled tick container, maps to vanilla LevelChunk.unregisterTickContainerFromLevel
    //Required on chunk unload; leaving the container in the set would double-register the chunk on reload and land new ticks on the old container
    public void UnregisterChunkTicks(ChunkPos pos)
    {
        if (!_tickRegisteredChunks.Remove(ChunkPos.Pack(pos.X, pos.Z))) return;
        _blockTicks?.RemoveContainer(pos);
        _fluidTicks?.RemoveContainer(pos);
    }

    //GetBlockState reads a block state; returns null when the chunk or section is not loaded
    public virtual BlockState? GetBlockState(BlockPos pos)
    {
        var chunk = GetChunk(new ChunkPos(pos.X >> 4, pos.Z >> 4));
        return chunk?.GetSection(pos.Y >> 4)?.GetBlockState(pos.X & 15, pos.Y & 15, pos.Z & 15);
    }

    //GetLoadedChunk takes only a chunk already in memory without triggering a load
    //Levels without a chunk source fall back to plain GetChunk, having no notion of loading
    public virtual ChunkAccess? GetLoadedChunk(ChunkPos pos) => GetChunk(pos);

    //GetBlockStateIfLoaded reads a block state without triggering a load; a chunk not in memory gives null
    //Per-tick entity bounding box queries must go through it: when a position borders an unloaded chunk
    //plain GetBlockState would pull up a chunk with no ticket, which is reclaimed the same tick, so the chunk unloads and loads repeatedly
    //Every unload writes to disk and clears the chunk's block entities, so cross-tick intermediates like pistons lose their block entities
    public virtual BlockState? GetBlockStateIfLoaded(BlockPos pos)
    {
        var chunk = GetLoadedChunk(new ChunkPos(pos.X >> 4, pos.Z >> 4));
        return chunk?.GetSection(pos.Y >> 4)?.GetBlockState(pos.X & 15, pos.Y & 15, pos.Z & 15);
    }

    //IsLoaded: the position is within build height and its chunk is in memory, maps to vanilla isLoaded
    //Vanilla judges by the chunk load level; this project only checks whether the chunk is in memory, enough for predicates and command queries
    public virtual bool IsLoaded(BlockPos pos)
        => pos.Y >= MinBuildHeight && pos.Y < MaxBuildHeight
            && GetLoadedChunk(new ChunkPos(pos.X >> 4, pos.Z >> 4)) is not null;

    //IsInSpawnableBounds whether the position is inside the bounds an entity may be placed in, maps to vanilla Level.isInSpawnableBounds
    //Vanilla rejects teleports landing outside them; the vertical limit is wider than the build height but still finite
    public static bool IsInSpawnableBounds(BlockPos pos)
        => pos.Y >= -VerticalLimit && pos.Y < VerticalLimit
            && pos.X >= -HorizontalLimit && pos.Z >= -HorizontalLimit
            && pos.X < HorizontalLimit && pos.Z < HorizontalLimit;

    //GetFluidState: the fluid state at the position, giving empty fluid when the block state is unavailable, maps to vanilla getFluidState
    public virtual FluidState GetFluidState(BlockPos pos)
        => GetBlockState(pos)?.FluidState ?? FluidState.Empty;

    //GetMaxLocalRawBrightness: the position's max local brightness, the larger of block light and sky light, maps to vanilla getMaxLocalRawBrightness
    public virtual int GetMaxLocalRawBrightness(BlockPos pos)
        => Math.Max(
            GetLightValue(NacreCraft.Registry.LightLayer.Block, pos),
            GetLightValue(NacreCraft.Registry.LightLayer.Sky, pos));

    //CanSeeSky: the position sees the sky directly; sky light 15 counts as visible, maps to vanilla canSeeSky
    public virtual bool CanSeeSky(BlockPos pos)
        => GetLightValue(NacreCraft.Registry.LightLayer.Sky, pos) >= 15;

    //GetBiome: the biome of the chunk at the position, null when the chunk is not in memory, maps to vanilla getBiome
    public virtual Holder<Biome>? GetBiome(BlockPos pos)
        => GetLoadedChunk(new ChunkPos(pos.X >> 4, pos.Z >> 4))?
            .GetNoiseBiome(pos.X >> 2, pos.Y >> 2, pos.Z >> 2);

    //GetHeight world surface or motion height of a column, falling back to MinBuildHeight when the chunk is not loaded
    //Maps to vanilla LevelReader.getHeight(Heightmap.Types, x, z)
    public virtual int GetHeight(NacreCraft.Registry.Heightmap.Types type, int x, int z)
        => GetChunk(new ChunkPos(x >> 4, z >> 4))?.GetHeight(type, x, z) ?? MinBuildHeight;

    //UpdateLight, light recomputation after a block change; a no-op for levels without a light engine
    public virtual void UpdateLight(BlockPos pos) { }

    //GetLightValue reads the given light layer's value at the position; levels without a light engine return 0
    //Blocks that output by brightness like daylight detectors need the real sky light; when the base cannot provide it, treat as fully dark
    public virtual int GetLightValue(NacreCraft.Registry.LightLayer layer, BlockPos pos) => 0;

    //SetBlock writes a block and completes the interactions; the 3-arg version fills in the default propagation depth, maps to the vanilla same-named overload
    public bool SetBlock(BlockPos pos, BlockState state, int updateFlags = BlockUpdateFlags.All)
        => SetBlock(pos, state, updateFlags, BlockUpdateFlags.UpdateLimitDefault);

    //SetBlock writes a block and completes the interactions, maps to vanilla Level.setBlock
    //Order: write state -> light -> block entity removal -> removal effects -> onPlace -> neighbor updates -> shape updates
    //There is no "strict mode early return"; values like 816 only make the matching checks miss and the method still runs to the end
    public bool SetBlock(BlockPos pos, BlockState state, int updateFlags, int updateLimit)
    {
        var previous = WriteBlockState(pos, state);
        if (previous is null || previous.Value == state) return false;
        var oldState = previous.Value;
        var movedByPiston = (updateFlags & BlockUpdateFlags.MoveByPiston) != 0;
        //Only a change of block type counts as swapping a block; a state change on the same block does not
        var blockChanged = !ReferenceEquals(oldState.Owner, state.Owner);

        //A redstone component change is the first scene when diagnosing a signal chain; record the old and new states plus the side-effect flags
        if (RedstoneIds.IsRedstoneComponent(oldState.Owner.Id) || RedstoneIds.IsRedstoneComponent(state.Owner.Id))
            Log.Debug($"redstone write {pos} {oldState.Owner.Id}:{oldState.Id} -> {state.Owner.Id}:{state.Id} flags={updateFlags} changed={blockChanged}");

        //Mark the light dirty, maps to updateSectionStatus and checkBlock in vanilla LevelChunk.setBlockState
        //This cannot be filtered by hasDifferentLightProperties: when a section goes from fully empty to holding blocks like glass panes the light properties do not change
        //but the section empty flag must update too, or the light engine keeps treating it as empty
        //Marking only enqueues; the actual propagation and dispatch happen once at the end of each tick
        UpdateLight(pos);

        if (blockChanged && (updateFlags & BlockUpdateFlags.SkipBlockEntitySideEffects) == 0)
        {
            BlockUpdateSink?.RemoveBlockEntity(pos);
            BlockUpdateSink?.AddBlockEntity(pos, state);
        }

        if (blockChanged && ((updateFlags & BlockUpdateFlags.Neighbours) != 0 || movedByPiston)
            && oldState.Owner is IBlockUpdateBehaviour oldBehaviour)
            oldBehaviour.AffectNeighborsAfterRemoval(this, pos, oldState, movedByPiston);

        if ((updateFlags & BlockUpdateFlags.SkipOnPlace) == 0 && state.Owner is IBlockUpdateBehaviour newBehaviour)
            newBehaviour.OnPlace(this, pos, state, oldState, movedByPiston);

        if ((updateFlags & BlockUpdateFlags.Neighbours) != 0)
            UpdateNeighborsAt(pos, oldState.Owner);

        //Clear the neighbors and suppress-drops bits before the shape update, maps to vanilla updateFlags & -34
        if ((updateFlags & BlockUpdateFlags.KnownShape) == 0 && updateLimit > 0)
        {
            var shapeFlags = updateFlags & ~(BlockUpdateFlags.Neighbours | BlockUpdateFlags.SuppressDrops);
            var nextLimit = updateLimit - 1;
            BlockUpdateHelper.UpdateIndirectNeighbourShapes(this, oldState, pos, shapeFlags, nextLimit);
            BlockUpdateHelper.UpdateNeighbourShapes(this, state, pos, shapeFlags, nextLimit);
            BlockUpdateHelper.UpdateIndirectNeighbourShapes(this, state, pos, shapeFlags, nextLimit);
        }

        //Client sync comes after the side-effect chain, maps to the vanilla branch when flags contains UPDATE_CLIENTS
        if ((updateFlags & BlockUpdateFlags.Clients) != 0)
            BlockUpdateSink?.BlockChanged(pos, state);

        return true;
    }

    //LevelEvent broadcasts a world event, maps to vanilla Level.levelEvent
    public void LevelEvent(int kind, BlockPos pos, int data)
        => BlockUpdateSink?.LevelEvent(kind, pos, data);

    //GetBlockEntity gets the block entity at that pos; the block entity container is in the Game layer and provided by the side-effect sink
    public T? GetBlockEntity<T>(BlockPos pos) where T : class
        => BlockUpdateSink?.GetBlockEntity(pos) as T;

    //BlockEntityChanged syncs the client after block entity data changes
    public void BlockEntityChanged(BlockPos pos)
        => BlockUpdateSink?.BlockEntityChanged(pos);

    //SetBlockEntity puts in an already-built block entity, maps to vanilla Level.setBlockEntity
    //When a piston pushes, the block entity must carry the moved flag and motion params, so it cannot go through the create-by-state path
    public void SetBlockEntity(object entity)
        => BlockUpdateSink?.SetBlockEntity(entity);

    //RemoveBlockEntity removes the block entity at that pos, maps to vanilla Level.removeBlockEntity
    public void RemoveBlockEntity(BlockPos pos)
        => BlockUpdateSink?.RemoveBlockEntity(pos);

    //PlaySound plays a sound at the block pos, maps to vanilla Level.playSound without an entity
    public void PlaySound(SoundEvent sound, SoundSource source, BlockPos pos, float volume, float pitch)
        => BlockUpdateSink?.PlaySound(sound, source, pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5, volume, pitch);

    //PlaySound plays a sound at exact world coordinates, maps to vanilla Level.playSound with x/y/z
    public void PlaySound(SoundEvent sound, SoundSource source, double x, double y, double z,
        float volume, float pitch)
        => BlockUpdateSink?.PlaySound(sound, source, x, y, z, volume, pitch);

    //WriteBlockState writes only the state and heightmap without any interactions, maps to the write part of vanilla LevelChunk.setBlockState
    protected virtual BlockState? WriteBlockState(BlockPos pos, BlockState state)
    {
        var chunk = GetChunk(new ChunkPos(pos.X >> 4, pos.Z >> 4));
        var section = chunk?.GetSection(pos.Y >> 4);
        var previous = section?.SetBlockState(pos.X & 15, pos.Y & 15, pos.Z & 15, state);
        if (previous is not null && chunk is not null)
            chunk.UpdateHeightmaps(pos.X, pos.Y, pos.Z, state);
        return previous;
    }

    //UpdateNeighborsAt sends neighbor updates in all six directions, maps to vanilla updateNeighborsAt
    public void UpdateNeighborsAt(BlockPos pos, NacreCraft.Registry.Block sourceBlock)
        => NeighborUpdater.UpdateNeighborsAtExceptFromFacing(pos, sourceBlock, null);

    //UpdateNeighbourForOutputSignal notifies neighboring comparators that a comparator output source changed, maps to vanilla updateNeighbourForOutputSignal
    //Vanilla checks the four horizontal neighbors and the cell behind a conductor; this port resolves comparators by their registry path
    public virtual void UpdateNeighbourForOutputSignal(BlockPos pos, NacreCraft.Registry.Block changedBlock)
    {
        foreach (var direction in new[] { Direction.North, Direction.South, Direction.West, Direction.East })
        {
            var relativePos = pos.Offset(direction);
            var state = GetBlockState(relativePos);
            if (state is null) continue;
            if (state.Value.Owner.Id.Path == "comparator")
            {
                UpdateNeighborsAt(relativePos, changedBlock);
                continue;
            }
            var behindPos = relativePos.Offset(direction);
            var behindState = GetBlockState(behindPos);
            if (behindState is { } behind && behind.Owner.Id.Path == "comparator")
                UpdateNeighborsAt(behindPos, changedBlock);
        }
    }

    //UpdateNeighborsAtExceptFromFacing skips neighbor updates in the given direction, maps to the vanilla same-named method
    public void UpdateNeighborsAtExceptFromFacing(BlockPos pos, NacreCraft.Registry.Block sourceBlock,
        Direction? skipDirection)
        => NeighborUpdater.UpdateNeighborsAtExceptFromFacing(pos, sourceBlock, skipDirection);

    //NeighborChanged enqueues a single-point neighbor update; the state is re-read on execution
    public void NeighborChanged(BlockPos pos, NacreCraft.Registry.Block changedBlock)
        => NeighborUpdater.NeighborChanged(pos, changedBlock);

    //NeighborChanged with a state snapshot; not re-read on execution
    public void NeighborChanged(BlockPos pos, BlockState state, NacreCraft.Registry.Block changedBlock,
        bool movedByPiston)
        => NeighborUpdater.NeighborChanged(pos, state, changedBlock, movedByPiston);

    //NeighborChanged orientation-aware overloads, maps to the vanilla redstone-experiment signatures
    //The current block behaviors do not read the frame yet, so it is dropped at this boundary
    public void NeighborChanged(BlockPos pos, NacreCraft.Registry.Block changedBlock,
        NacreCraft.Storage.Redstone.Orientation? orientation)
        => NeighborChanged(pos, changedBlock);

    public void NeighborChanged(BlockState state, BlockPos pos, NacreCraft.Registry.Block changedBlock,
        NacreCraft.Storage.Redstone.Orientation? orientation, bool movedByPiston)
        => NeighborChanged(pos, state, changedBlock, movedByPiston);

    //NeighborShapeChanged enqueues a shape update, maps to vanilla neighborShapeChanged
    //pos is the block being updated; neighbourPos is the source block that triggered this update
    public void NeighborShapeChanged(Direction direction, BlockPos pos, BlockPos neighbourPos,
        BlockState neighbourState, int updateFlags, int updateLimit)
        => NeighborUpdater.ShapeUpdate(direction, neighbourState, pos, neighbourPos, updateFlags, updateLimit);

    //ScheduleTick schedules a block tick, maps to vanilla LevelAccessor.scheduleTick
    public void ScheduleTick(BlockPos pos, NacreCraft.Registry.Block block, int delay)
        => ScheduleTick(pos, block, delay, TickPriority.Normal);

    public void ScheduleTick(BlockPos pos, NacreCraft.Registry.Block block, int delay, TickPriority priority)
    {
        //The target chunk may not have a container registered yet; register it in place or this tick is dropped
        EnsureChunkTicksRegistered(new ChunkPos(pos.X >> 4, pos.Z >> 4));
        BlockTicks.Schedule(new ScheduledTick<NacreCraft.Registry.Block>(
            block, pos, GameTime + delay, priority, _subTickCount++));
        //Whether the scheduled tick got queued is the most important thing to confirm when redstone does not act
        if (RedstoneIds.IsRedstoneComponent(block.Id))
            Log.Debug($"redstone schedule {pos} block={block.Id} delay={delay} priority={priority} now={GameTime} due={GameTime + delay}");
    }

    //ScheduleTick schedules a fluid tick, maps to the fluid overload of vanilla LevelAccessor.scheduleTick
    public void ScheduleTick(BlockPos pos, NacreCraft.Registry.Fluid fluid, int delay)
        => ScheduleTick(pos, fluid, delay, TickPriority.Normal);

    public void ScheduleTick(BlockPos pos, NacreCraft.Registry.Fluid fluid, int delay, TickPriority priority)
    {
        EnsureChunkTicksRegistered(new ChunkPos(pos.X >> 4, pos.Z >> 4));
        FluidTicks.Schedule(new ScheduledTick<NacreCraft.Registry.Fluid>(
            fluid, pos, GameTime + delay, priority, _subTickCount++));
    }

    //HasScheduledTick, whether the same block's tick is already scheduled at that pos
    public bool HasScheduledTick(BlockPos pos, NacreCraft.Registry.Block block)
        => BlockTicks.HasScheduledTick(pos, block);

    //WillTickThisTick, whether the block tick at that pos has been collected this tick
    public bool WillTickThisTick(BlockPos pos, NacreCraft.Registry.Block block)
        => BlockTicks.WillTickThisTick(pos, block);

    //TickBlockTicks advances block scheduled ticks; the budget matches the 65536 in vanilla ServerLevel.tick
    public void TickBlockTicks(int maxTicksToProcess = 65536)
        => BlockTicks.Tick(GameTime, maxTicksToProcess, TickBlock);

    //TickFluidTicks advances fluid scheduled ticks with the same budget as block ticks, maps to FluidTicks.tick in vanilla ServerLevel.tick
    public void TickFluidTicks(int maxTicksToProcess = 65536)
        => FluidTicks.Tick(GameTime, maxTicksToProcess, TickFluid);

    //TickFluid, the fluid tick callback; dropped when the fluid now at the pos is not the same kind registered at scheduling
    private void TickFluid(BlockPos pos, NacreCraft.Registry.Fluid fluid)
    {
        var state = GetBlockState(pos);
        if (state is null) return;
        var fluidState = GetFluidState(pos);
        if (!ReferenceEquals(fluidState.Type, fluid)) return;
        if (fluid is IFluidBehaviour behaviour)
            behaviour.Tick(this, pos, state.Value, fluidState);
    }

    //TickBlock runs one block tick, maps to vanilla ServerLevel.tickBlock
    //The block at the pos must still be the one scheduled, otherwise it is dropped; vanilla relies on this to filter stale ticks
    private void TickBlock(BlockPos pos, NacreCraft.Registry.Block block)
    {
        var state = GetBlockState(pos);
        //Log stale ticks too, otherwise you only see "a tick was scheduled but nothing happened"
        //Returning here is what drops the tick; without it a chunk that unloaded between scheduling and running would
        //reach the two lines below and throw on state.Value
        if (state is null || !ReferenceEquals(state.Value.Owner, block))
        {
            if (RedstoneIds.IsRedstoneComponent(block.Id))
                Log.Debug($"redstone dropped expired tick {pos} block={block.Id} owner={state?.Owner.Id.ToString() ?? "chunk not loaded"}");
            return;
        }
        if (RedstoneIds.IsRedstoneComponent(block.Id))
            Log.Debug($"redstone run {pos} block={block.Id} state={state.Value.Id} time={GameTime}");
        if (state.Value.Owner is IBlockUpdateBehaviour behaviour)
            behaviour.Tick(this, pos, state.Value, Random);
    }

    //BlockEvent enqueues a block event, maps to vanilla ServerLevel.blockEvent
    public void BlockEvent(BlockPos pos, NacreCraft.Registry.Block block, int paramA, int paramB)
    {
        var data = new BlockEventData(pos, block, paramA, paramB);
        if (_blockEventSet.Add(data)) _blockEvents.AddLast(data);
    }

    //FlushBlockUpdates flushes this tick's accumulated block changes, maps to broadcastChanges in vanilla chunkSource.tick
    public void FlushBlockUpdates() => BlockUpdateSink?.FlushBlockUpdates();

    //RunBlockEvents runs the block event queue, maps to vanilla ServerLevel.runBlockEvents
    //Events outside the tickable range this tick defer to a later tick; a block type mismatch is dropped outright
    //Once a block accepts the event it is broadcast to clients through the side-effect sink with the vanilla three parameters
    public void RunBlockEvents()
    {
        _blockEventsToReschedule.Clear();
        while (_blockEvents.First is { } node)
        {
            var data = node.Value;
            _blockEvents.RemoveFirst();
            _blockEventSet.Remove(data);
            if (!IsPositionTicking(ChunkPos.Pack(data.Pos.X >> 4, data.Pos.Z >> 4)))
            {
                _blockEventsToReschedule.Add(data);
                continue;
            }
            var state = GetBlockState(data.Pos);
            if (state is null || !ReferenceEquals(state.Value.Owner, data.Block)) continue;
            if (state.Value.Owner is IBlockUpdateBehaviour behaviour
                && behaviour.TriggerEvent(this, data.Pos, state.Value, data.ParamA, data.ParamB))
                BlockUpdateSink?.BlockEvent(data.Pos, data.Block, data.ParamA, data.ParamB);
        }

        foreach (var data in _blockEventsToReschedule)
            if (_blockEventSet.Add(data)) _blockEvents.AddLast(data);
    }

    //GetSignal reads the signal the given pos outputs in a direction, maps to vanilla SignalGetter.getSignal
    //A conducting block merges the six directions' direct signals into its own; the signal strength and direct signal take the max
    //direction points from the receiver toward the queried block, as in vanilla
    public int GetSignal(BlockPos pos, Direction direction)
    {
        var state = GetBlockState(pos);
        if (state is null || state.Value.Owner is not IBlockSignalBehaviour behaviour) return 0;
        var current = state.Value;
        var signal = behaviour.GetSignal(this, pos, current, direction);
        if (behaviour.IsRedstoneConductor(this, pos, current))
            return Math.Max(signal, GetDirectSignalTo(pos));
        return signal;
    }

    //GetDirectSignal reads the direct signal at the given pos, maps to vanilla SignalGetter.getDirectSignal
    public int GetDirectSignal(BlockPos pos, Direction direction)
    {
        var state = GetBlockState(pos);
        if (state is null || state.Value.Owner is not IBlockSignalBehaviour behaviour) return 0;
        return behaviour.GetDirectSignal(this, pos, state.Value, direction);
    }

    //GetDirectSignalTo takes the max of the six directions' direct signals, returning early at 15, maps to vanilla getDirectSignalTo
    //The unrolled order DOWN UP NORTH SOUTH WEST EAST matches vanilla and must not become an iteration over Values
    public int GetDirectSignalTo(BlockPos pos)
    {
        var signal = Math.Max(0, GetDirectSignal(pos.Offset(Direction.Down), Direction.Down));
        if (signal >= 15) return signal;
        signal = Math.Max(signal, GetDirectSignal(pos.Offset(Direction.Up), Direction.Up));
        if (signal >= 15) return signal;
        signal = Math.Max(signal, GetDirectSignal(pos.Offset(Direction.North), Direction.North));
        if (signal >= 15) return signal;
        signal = Math.Max(signal, GetDirectSignal(pos.Offset(Direction.South), Direction.South));
        if (signal >= 15) return signal;
        signal = Math.Max(signal, GetDirectSignal(pos.Offset(Direction.West), Direction.West));
        if (signal >= 15) return signal;
        return Math.Max(signal, GetDirectSignal(pos.Offset(Direction.East), Direction.East));
    }

    //HasSignal, whether the given pos has a signal in a direction, maps to vanilla SignalGetter.hasSignal
    public bool HasSignal(BlockPos pos, Direction direction) => GetSignal(pos, direction) > 0;

    //HasNeighborSignal, whether any of the six directions has a signal, maps to vanilla hasNeighborSignal
    public bool HasNeighborSignal(BlockPos pos)
    {
        foreach (var direction in Direction.Values)
            if (GetSignal(pos.Offset(direction), direction) > 0) return true;
        return false;
    }

    //GetBestNeighborSignal takes the max of the six directions' signals, returning early at 15, maps to vanilla getBestNeighborSignal
    public int GetBestNeighborSignal(BlockPos pos)
    {
        var best = 0;
        foreach (var direction in Direction.Values)
        {
            var signal = GetSignal(pos.Offset(direction), direction);
            if (signal >= 15) return 15;
            if (signal > best) best = signal;
        }
        return best;
    }

    //GetBestOwnOrNeighbourSignal takes the max of its own and neighbor signals, maps to vanilla getBestOwnOrNeighbourSignal
    public int GetBestOwnOrNeighbourSignal(BlockPos pos)
    {
        var state = GetBlockState(pos);
        var own = state is not null && state.Value.Owner is IBlockSignalBehaviour { IsSignalSource: true } behaviour
            ? behaviour.OwnSignal(this, pos, state.Value)
            : 0;
        return Math.Max(GetBestNeighborSignal(pos), own);
    }

    //GetControlInputSignal reads the control input signal, maps to vanilla SignalGetter.getControlInputSignal
    //Repeater side locking and comparator side input both go through it
    //When onlyDiodes is true only diodes count; vanilla repeater locking uses this to exclude redstone wire
    public int GetControlInputSignal(BlockPos pos, Direction direction, bool onlyDiodes)
    {
        var state = GetBlockState(pos);
        if (state is null || state.Value.Owner is not IBlockSignalBehaviour behaviour) return 0;
        var current = state.Value;
        if (onlyDiodes) return behaviour.IsDiode ? GetDirectSignal(pos, direction) : 0;
        //Redstone block is always 15, redstone wire reads its own power, other signal sources read the direct signal, matching the vanilla three branches
        if (current.Owner.Id == RedstoneIds.Block) return 15;
        if (current.Owner.Id == RedstoneIds.Wire)
            return current.HasProperty(BlockStateProperties.Power)
                ? current.GetValue(BlockStateProperties.Power)
                : 0;
        return behaviour.IsSignalSource ? GetDirectSignal(pos, direction) : 0;
    }

    //InvokeStepOn dispatches the standing block's stepOn at the entity's supporting cell, maps to vanilla Entity.applyEffectsFromBlocks
    public void InvokeStepOn(NacreCraft.Registry.Entity entity)
    {
        if (!entity.OnGround) return;
        var supportPos = entity.GetOnPos();
        if (GetBlockState(supportPos) is { } state && state.Owner is IStepOnBehaviour behaviour)
            behaviour.StepOn(this, supportPos, state, entity);
    }

    //InvokeFallOn dispatches the landing block's fallOn or settles ordinary damage, maps to vanilla Entity.checkFallDamage
    public void InvokeFallOn(NacreCraft.Registry.Entity entity, double fallDistance)
    {
        var supportPos = entity.GetOnPos();
        if (GetBlockState(supportPos) is { } state && state.Owner is IFallOnBehaviour behaviour)
            behaviour.FallOn(this, state, supportPos, entity, fallDistance);
        else
            entity.CauseFallDamage(fallDistance, 1.0f);
    }

    //GetBlockBounceRestitution bounce restitution of the block at a position, maps to vanilla Block.getBounceRestitution
    public float GetBlockBounceRestitution(BlockPos pos)
        => GetBlockState(pos)?.Owner.BounceRestitution ?? 0f;

    //CheckInsideBlocks dispatches the entity-inside-block callback for the blocks this entity now covers, maps to vanilla Entity.checkInsideBlocks
    //Reached from the entity's own movement, so it runs once per move rather than once per level tick
    public void CheckInsideBlocks(NacreCraft.Registry.Entity entity)
        => CheckInsideBlocks(entity.BoundingBox, entity);

    //CheckInsideBlocks overload for a caller with no entity to hand over: the player boxes the game layer injects
    //Block reads use the non-loading variant: this runs per movement and must not incidentally pull up an unloaded neighboring chunk
    public void CheckInsideBlocks(AABB box, NacreCraft.Registry.Entity? entity)
    {
        var shrunk = box.Deflate(1.0E-3);
        //The box can sit far outside the world, and the saturating cast would then leave a bound where incrementing wraps
        //Nothing beyond these limits holds a block, so the ranges stop there; a box fully outside gives an empty loop
        var minX = Math.Max(Mth.Floor(shrunk.Min.X), -HorizontalLimit);
        var maxX = Math.Min(Mth.Floor(shrunk.Max.X), HorizontalLimit - 1);
        var minY = Math.Max(Mth.Floor(shrunk.Min.Y), MinBuildHeight);
        var maxY = Math.Min(Mth.Floor(shrunk.Max.Y), MaxBuildHeight - 1);
        var minZ = Math.Max(Mth.Floor(shrunk.Min.Z), -HorizontalLimit);
        var maxZ = Math.Min(Mth.Floor(shrunk.Max.Z), HorizontalLimit - 1);
        for (var x = minX; x <= maxX; x++)
            for (var y = minY; y <= maxY; y++)
                for (var z = minZ; z <= maxZ; z++)
                {
                    var pos = new BlockPos(x, y, z);
                    var state = GetBlockStateIfLoaded(pos);
                    if (state is null) continue;
                    var owner = state.Value.Owner;
                    var inside = true;
                    if (entity is not null && owner is IEntityInsideCollisionShapeProvider shapeProvider)
                    {
                        var insideShape = shapeProvider.GetEntityInsideCollisionShape(
                            state.Value, this as BlockGetter, pos, entity);
                        //An empty inside shape falls back to the full cell, matching the vanilla portal/web/powder-snow handling
                        if (!insideShape.IsEmpty)
                        {
                            var shapeBox = insideShape.Move(pos.X, pos.Y, pos.Z).Bounds()
                                .Inflate(1.0E-3, 1.0E-3, 1.0E-3);
                            inside = shapeBox.Intersects(box);
                        }
                    }
                    if (inside && owner is IEntityInsideBehaviour behaviour)
                        behaviour.OnEntityInside(this, pos, state.Value, entity);
                    //The entity-level hook is what advancement triggers listen to; it runs once per occupied block like vanilla onInsideBlock
                    if (inside) entity?.OnInsideBlock(state.Value);
                }
    }

    //CountEntitiesInBox counts entities in the box, used by pressure plates for signal strength, maps to the counting use of vanilla getEntitiesOfClass
    //Players sit in the entity manager like any other entity, so there is no longer a separate player pass here
    public int CountEntitiesInBox(AABB box)
    {
        return CountLevelEntitiesInBox(box);
    }

    //CountLevelEntitiesInBox counts entities in the level entity manager; 0 for levels without one
    protected virtual int CountLevelEntitiesInBox(AABB box) => 0;

    //EntitiesInBox, level entities in the box, shared by placement placeholder checks and future entity collision
    //Players are not in the entity manager; the caller counts ExtraEntityBoxes separately when needed
    public IEnumerable<NacreCraft.Registry.Entity> EntitiesInBox(AABB box) => LevelEntitiesInBox(box);

    //LevelEntitiesInBox, entities intersecting the box in the level entity manager; empty for levels without one
    protected virtual IEnumerable<NacreCraft.Registry.Entity> LevelEntitiesInBox(AABB box)
        => Enumerable.Empty<NacreCraft.Registry.Entity>();
}
