using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.Server.Network;
using NacreCraft.Game.Server.Network.Config;
using NacreCraft.Game.Server.Progress;
using NacreCraft.Logging;
using NacreCraft.Network;
using NacreCraft.Network.Protocol.Common;
using NacreCraft.Network.Protocol.Configuration;
using NacreCraft.Network.Protocol.Cookie;
using NacreCraft.Network.Protocol.Login;
using NacreCraft.Network.Protocol.Status;
using NacreCraft.Primitives;
using NacreCraft.Storage;

namespace NacreCraft.Network.Protocol.Configuration;

//ServerConfigurationPacketListenerImpl, the server configuration listener implementation
//Runs the vanilla configuration task queue: SynchronizeRegistries -> optional code/resource pack -> PrepareSpawn -> JoinWorld
//finish_configuration is sent only after the spawn preload completes; the play listener is attached on the client's reply
public sealed class ServerConfigurationPacketListenerImpl : ServerConfigurationPacketListener, TickablePacketListener
{
    private readonly Connection _connection;
    private readonly ServerConfigurationContext _context;
    private readonly GameProfile _profile;
    private readonly Queue<ConfigurationTask> _configurationTasks = new();
    private ConfigurationTask? _currentTask;
    private SynchronizeRegistriesTask? _synchronizeRegistriesTask;
    private PrepareSpawnTask? _prepareSpawnTask;
    private ClientInformation _clientInformation = ClientInformation.Default;

    public ServerConfigurationPacketListenerImpl(Connection connection, GameProfile profile, ServerConfigurationContext context)
    {
        _connection = connection;
        _profile = profile;
        _context = context;
    }

    //CurrentTask the task currently waiting for a response or tick completion, maps to vanilla ServerConfigurationPacketListenerImpl.currentTask
    public ConfigurationTask? CurrentTask => _currentTask;

    //StartConfiguration starts the configuration task queue and sends select_known_packs
    //Maps to the vanilla startConfiguration flow; NC sends the single built-in minecraft:core pack
    public void StartConfiguration()
    {
        Log.Debug($"StartConfiguration profile={_profile.Name}");
        var knownPacks = new List<KnownPack> { new("minecraft", "core", "26.2") };
        _synchronizeRegistriesTask = new SynchronizeRegistriesTask(knownPacks,
            send => _context.SendSynchronizedRegistries(send));
        _configurationTasks.Enqueue(_synchronizeRegistriesTask);

        var codeOfConducts = _context.Server.GetCodeOfConducts();
        if (codeOfConducts.Count > 0)
            _configurationTasks.Enqueue(new ServerCodeOfConductConfigurationTask(() => SelectCodeOfConduct(codeOfConducts)));

        var resourcePack = _context.Server.GetServerResourcePack();
        if (resourcePack.IsPresent)
            _configurationTasks.Enqueue(new ServerResourcePackConfigurationTask(resourcePack.Get()));

        _prepareSpawnTask = new PrepareSpawnTask(_context.Server, NameAndId.From(_profile.Id, _profile.Name));
        _configurationTasks.Enqueue(_prepareSpawnTask);
        _configurationTasks.Enqueue(new JoinWorldTask());
        StartNextTask();
    }

    //HandleConfigurationFinished finishes the join task and switches to Play after the client accepts configuration
    public void HandleConfigurationFinished(ServerboundFinishConfigurationPacket packet)
    {
        Log.Debug($"HandleConfigurationFinished entry profile={_profile.Name}");
        if (_currentTask?.TaskType == JoinWorldTask.TYPE)
            FinishCurrentTask(JoinWorldTask.TYPE);
        var spawnPosition = _prepareSpawnTask?.SpawnPosition ?? _context.Server.SpawnPos;
        var spawnAngle = _prepareSpawnTask?.SpawnAngle ?? Vec2.Zero;
        _context.TransitionToGame(_connection, _profile, spawnPosition, spawnAngle.X, spawnAngle.Y);
    }

    //HandleSelectKnownPacks sends registry_data and finishes the synchronization task after the client replies
    public void HandleSelectKnownPacks(ServerboundSelectKnownPacks packet)
    {
        Log.Debug($"HandleSelectKnownPacks entry packs={packet.KnownPacks.Count}");
        if (_synchronizeRegistriesTask is null)
        {
            Log.Warning($"Unexpected pack selection without ongoing negotiation profile={_profile.Name}");
            return;
        }
        try
        {
            _synchronizeRegistriesTask.HandleResponse(packet.KnownPacks, SendPacket);
            if (_currentTask?.TaskType == SynchronizeRegistriesTask.TYPE)
                FinishCurrentTask(SynchronizeRegistriesTask.TYPE);
        }
        catch (Exception e)
        {
            Log.Warning($"registry_data send failed {_profile.Name} {e.Message}");
        }
    }

    //TickListener ticks the current task and renews the spawn preload tickets while waiting
    //Maps to the task.tick and prepareSpawnTask.keepAlive calls in vanilla ServerConfigurationPacketListenerImpl.tick
    public void TickListener()
    {
        if (_currentTask is not null)
        {
            try
            {
                if (_currentTask.Tick())
                    FinishCurrentTask(_currentTask.TaskType);
            }
            catch (Exception e)
            {
                Log.Error($"Configuration task {_currentTask.TaskType} failed profile={_profile.Name} {e}");
                _connection.Disconnect("multiplayer.disconnect.configuration_error");
                return;
            }
        }
        _prepareSpawnTask?.KeepAlive();
    }

    //HandleAcceptCodeOfConduct finishes the code-of-conduct task when the client accepts it
    public void HandleAcceptCodeOfConduct(ServerboundAcceptCodeOfConductPacket packet)
    {
        if (_currentTask?.TaskType == ServerCodeOfConductConfigurationTask.TYPE)
            FinishCurrentTask(ServerCodeOfConductConfigurationTask.TYPE);
    }

    //HandleClientInformation remembers the client language and settings for optional configuration tasks
    public void HandleClientInformation(ServerboundClientInformationPacket packet)
    {
        _clientInformation = new ClientInformation(
            packet.Language, packet.ViewDistance, packet.ChatVisibility, packet.ChatColors,
            packet.ModelCustomisation, packet.MainHand, packet.TextFiltering, packet.AllowListing,
            packet.ParticleStatus);
    }

    //HandleResourcePack finishes the resource pack task on a terminal response
    public void HandleResourcePack(ServerboundResourcePackPacket packet)
    {
        if (packet.Action.IsTerminal() && _currentTask?.TaskType == ServerResourcePackConfigurationTask.TYPE)
            FinishCurrentTask(ServerResourcePackConfigurationTask.TYPE);
    }

    //The following are methods inherited from ServerCommonPacketListener and ServerCookiePacketListener
    //ConfigurationProtocols does not register these packets, so they are never decoded and stay no-ops
    public void HandleCustomPayload(ServerboundCustomPayloadPacket packet) { }
    public void HandleKeepAlive(ServerboundKeepAlivePacket packet) { }
    public void HandlePong(ServerboundPongPacket packet) { }
    public void HandleCustomClickAction(ServerboundCustomClickActionPacket packet) { }
    public void HandleCookieResponse(ServerboundCookieResponsePacket packet) { }

    public void OnDisconnect(string reason)
    {
        Log.Info($"configuration phase disconnect reason={reason} profile={_profile.Name}");
    }

    private void SendPacket(IPacket packet) => ConfigurationPacketSink.Send(_connection, packet);

    private string SelectCodeOfConduct(IReadOnlyDictionary<string, string> codeOfConducts)
    {
        var language = _clientInformation.Language.ToLowerInvariant();
        if (codeOfConducts.TryGetValue(language, out var code)) return code;
        if (codeOfConducts.TryGetValue("en_us", out var fallback)) return fallback;
        return codeOfConducts.Values.FirstOrDefault() ?? string.Empty;
    }

    private void StartNextTask()
    {
        if (_currentTask is not null)
            throw new InvalidOperationException($"Task {_currentTask.TaskType.Id} has not finished yet");
        if (!_connection.IsConnected) return;
        if (!_configurationTasks.TryDequeue(out var task)) return;
        _currentTask = task;
        try
        {
            task.Start(SendPacket);
        }
        catch (Exception e)
        {
            Log.Warning($"Configuration task start failed {task.TaskType.Id} profile={_profile.Name} {e.Message}");
        }
    }

    private void FinishCurrentTask(ConfigurationTask.Type taskTypeToFinish)
    {
        if (_currentTask is null || _currentTask.TaskType != taskTypeToFinish)
            throw new InvalidOperationException(
                $"Unexpected request for task finish, current task: {_currentTask?.TaskType.Id}, requested: {taskTypeToFinish.Id}");
        _currentTask = null;
        StartNextTask();
    }
}

//ServerConfigurationContext, configuration phase context, implemented by DedicatedServer and wrapping the switch to Game logic
public interface ServerConfigurationContext
{
    //Server the running server owning player data and settings
    MinecraftServer Server { get; }

    //TransitionToGame switches the connection to the Play phase, attaches ServerGamePacketListenerImpl and triggers PlayerList.PlaceNewPlayer
    void TransitionToGame(Connection connection, GameProfile profile, Vec3 spawnPosition, float yaw, float pitch);

    //SendSynchronizedRegistries sends registry_data and update_tags for all SYNCHRONIZED_REGISTRIES
    void SendSynchronizedRegistries(Connection connection);

    //SendSynchronizedRegistries packet-sink overload used by SynchronizeRegistriesTask so task code stays connection-agnostic
    void SendSynchronizedRegistries(Action<IPacket> send);

    //PrepareSpawnChunks submits chunk loading around the spawn point, kept for callers that still use the older direct preload helper
    SpawnChunkPreload PrepareSpawnChunks();

    //KeepAliveSpawnTickets renews the spawn preload tickets, kept for callers that still use the older direct preload helper
    void KeepAliveSpawnTickets();

    //LoadListener the level loading progress listener, maps to vanilla PrepareSpawnTask.loadListener
    LevelLoadListener LoadListener { get; }
}

//SpawnChunkPreload the result of one spawn preload, each configuration connection holds its own
public readonly record struct SpawnChunkPreload(Task[] Tasks, ChunkLoadCounter Counter);
