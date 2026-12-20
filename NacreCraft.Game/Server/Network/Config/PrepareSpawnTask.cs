using NacreCraft.Game.Server.Network;
using NacreCraft.Game.Server.Progress;
using NacreCraft.Network;
using NacreCraft.Network.Protocol.Status;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.Server.Network.Config;

//PrepareSpawnTask loads the player's saved spawn position, preloads the spawn chunks and spawns the player
//Maps to vanilla net.minecraft.server.network.config.PrepareSpawnTask
//Simplified relative to vanilla: the player save tag is read through PlayerDataStorage and the existing PlayerList.PlaceNewPlayer
//owns creating/loading the ServerPlayer, so this task supplies the resolved spawn position and the load listener progress
public sealed class PrepareSpawnTask : ConfigurationTask
{
    public static readonly ConfigurationTask.Type TYPE = new("prepare_spawn");
    public const int PREPARE_CHUNK_RADIUS = 3;

    private readonly MinecraftServer _server;
    private readonly NameAndId _nameAndId;
    private readonly LevelLoadListener _loadListener;
    private PersistentServerLevel? _spawnLevel;
    private Vec3 _spawnPosition;
    private Vec2 _spawnAngle;
    private ChunkLoadCounter? _chunkLoadCounter;
    private Task[] _chunkLoadTasks = Array.Empty<Task>();
    private bool _started;
    private bool _preloadStarted;
    private bool _ready;

    public PrepareSpawnTask(MinecraftServer server, NameAndId nameAndId)
    {
        _server = server;
        _nameAndId = nameAndId;
        _loadListener = server.GetLevelLoadListener();
    }

    public PersistentServerLevel? SpawnLevel => _spawnLevel;

    public Vec3 SpawnPosition => _spawnPosition;

    public Vec2 SpawnAngle => _spawnAngle;

    public bool IsReady => _ready;

    public void Start(Action<IPacket> connection)
    {
        var saved = _server.PlayerData.ReadSavedTag(_nameAndId.Uuid);
        var dimension = ParseDimension(saved?.GetStringValue("Dimension"));
        _spawnLevel = _server.GetLevel(dimension) ?? _server.Overworld;
        _spawnPosition = ReadVec3(saved?.GetList("Pos")) ?? _server.SpawnPos;
        _spawnAngle = ReadVec2(saved?.GetList("Rotation")) ?? Vec2.Zero;
        _started = true;
        BeginPreload();
    }

    public bool Tick()
    {
        if (!_started || _spawnLevel is null || _chunkLoadCounter is null) return false;
        _loadListener.Update(LevelLoadListener.Stage.LoadPlayerChunks,
            _chunkLoadCounter.ReadyChunks, _chunkLoadCounter.TotalChunks);
        if (_chunkLoadCounter.PendingChunks() > 0) return false;
        foreach (var task in _chunkLoadTasks)
            if (!task.IsCompleted) return false;
        _loadListener.Finish(LevelLoadListener.Stage.LoadPlayerChunks);
        _ready = true;
        return true;
    }

    //KeepAlive renews the player spawn ticket while waiting so the preloaded chunks are not reclaimed
    public void KeepAlive()
    {
        if (!_ready || _spawnLevel is null) return;
        var spawnChunk = new ChunkPos((int)Math.Floor(_spawnPosition.X / 16), (int)Math.Floor(_spawnPosition.Z / 16));
        _spawnLevel.ChunkSource.TicketStorage?.AddTicketWithRadius(
            NacreCraft.Storage.TicketType.PlayerSpawn, spawnChunk, PREPARE_CHUNK_RADIUS);
    }

    //SpawnPlayer creates the player through PlayerList once the spawn preload finished
    //The listener path uses ServerConfigurationContext.TransitionToGame so the play listener is attached too
    public ServerPlayer SpawnPlayer(Connection connection, CommonListenerCookie cookie)
    {
        if (!_ready || _spawnLevel is null)
            throw new InvalidOperationException("Player spawn was not ready");
        return _server.PlayerList.PlaceNewPlayer(connection, cookie.GameProfile,
                   _spawnPosition, _spawnAngle.X, _spawnAngle.Y)
               ?? throw new InvalidOperationException("Failed to place player in world");
    }

    public ConfigurationTask.Type TaskType => TYPE;

    private void BeginPreload()
    {
        if (_preloadStarted || _spawnLevel is null) return;
        _preloadStarted = true;
        var chunkSource = _spawnLevel.ChunkSource;
        var spawnChunk = new ChunkPos((int)Math.Floor(_spawnPosition.X / 16), (int)Math.Floor(_spawnPosition.Z / 16));
        var counter = new ChunkLoadCounter();
        Task[] tasks = Array.Empty<Task>();
        counter.Track(_spawnLevel, () =>
        {
            chunkSource.TicketStorage?.AddTicketWithRadius(
                NacreCraft.Storage.TicketType.PlayerSpawn, spawnChunk, PREPARE_CHUNK_RADIUS);
            var list = new List<Task>((PREPARE_CHUNK_RADIUS * 2 + 1) * (PREPARE_CHUNK_RADIUS * 2 + 1));
            for (var dx = -PREPARE_CHUNK_RADIUS; dx <= PREPARE_CHUNK_RADIUS; dx++)
            for (var dz = -PREPARE_CHUNK_RADIUS; dz <= PREPARE_CHUNK_RADIUS; dz++)
                list.Add(chunkSource.GetChunkFuture(spawnChunk.X + dx, spawnChunk.Z + dz, ChunkStatus.FULL));
            tasks = list.ToArray();
        });
        _chunkLoadCounter = counter;
        _chunkLoadTasks = tasks;
        _loadListener.Start(LevelLoadListener.Stage.LoadPlayerChunks, counter.TotalChunks);
        _loadListener.UpdateFocus(
            ResourceKey<Level>.Create(Registries.DIMENSION, _spawnLevel.Dimension), spawnChunk);
    }

    private static ResourceKey<Level> ParseDimension(string? dimension)
    {
        if (string.IsNullOrEmpty(dimension)) return LevelKeys.OVERWORLD;
        var id = Identifier.TryParse(dimension);
        return id is null ? LevelKeys.OVERWORLD : ResourceKey<Level>.Create(Registries.DIMENSION, id.Value);
    }

    private static Vec3? ReadVec3(ListTag? list)
    {
        if (list is null || list.Count < 3) return null;
        var x = list.GetDouble(0)?.Value;
        var y = list.GetDouble(1)?.Value;
        var z = list.GetDouble(2)?.Value;
        return x is null || y is null || z is null ? null : new Vec3(x.Value, y.Value, z.Value);
    }

    private static Vec2? ReadVec2(ListTag? list)
    {
        if (list is null || list.Count < 2) return null;
        var yaw = list.GetFloat(0)?.Value;
        var pitch = list.GetFloat(1)?.Value;
        return yaw is null || pitch is null ? null : new Vec2(yaw.Value, pitch.Value);
    }
}
