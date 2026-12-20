using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Network.Chat;

namespace NacreCraft.Game.Server;

//ServerBossEvent a boss bar shown to a set of players, maps to vanilla net.minecraft.server.level.ServerBossEvent
//The server keeps the authoritative name, progress, colour and overlay and broadcasts ClientboundBossEventPacket updates
public class ServerBossEvent(Component name)
{
    private readonly HashSet<Guid> _players = new();
    private Component _name = name;
    private float _progress;
    private BossBarColor _color = BossBarColor.White;
    private BossBarOverlay _overlay = BossBarOverlay.Progress;
    private bool _visible = true;
    private bool _darkenScreen;
    private bool _playBossMusic;
    private bool _createWorldFog;

    //Id the boss bar identity carried in ClientboundBossEventPacket, maps to vanilla BossEvent.id
    public Guid Id { get; } = Guid.NewGuid();

    //PlayerResolver maps a tracked player UUID to the online ServerPlayer for packet delivery
    public static Func<Guid, ServerPlayer?>? PlayerResolver { get; set; }

    //PacketSink optional test hook replacing the real connection send
    public static Action<ServerPlayer, ClientboundBossEventPacket>? PacketSink { get; set; }

    public Component Name
    {
        get => _name;
        set
        {
            _name = value;
            Broadcast(ClientboundBossEventPacket.UpdateName);
        }
    }

    //Progress 0..1 fill ratio, clamped like vanilla
    public float Progress
    {
        get => _progress;
        set
        {
            _progress = Math.Clamp(value, 0f, 1f);
            Broadcast(ClientboundBossEventPacket.UpdateProgress);
        }
    }

    public BossBarColor Color
    {
        get => _color;
        set
        {
            if (_color == value) return;
            _color = value;
            Broadcast(ClientboundBossEventPacket.UpdateStyle);
        }
    }

    public BossBarOverlay Overlay
    {
        get => _overlay;
        set
        {
            if (_overlay == value) return;
            _overlay = value;
            Broadcast(ClientboundBossEventPacket.UpdateStyle);
        }
    }

    //Visible whether the bar is rendered at all
    public bool Visible
    {
        get => _visible;
        set => _visible = value;
    }

    public bool DarkenScreen
    {
        get => _darkenScreen;
        set
        {
            if (_darkenScreen == value) return;
            _darkenScreen = value;
            Broadcast(ClientboundBossEventPacket.UpdateProperties);
        }
    }

    public bool PlayBossMusic
    {
        get => _playBossMusic;
        set
        {
            if (_playBossMusic == value) return;
            _playBossMusic = value;
            Broadcast(ClientboundBossEventPacket.UpdateProperties);
        }
    }

    public bool CreateWorldFog
    {
        get => _createWorldFog;
        set
        {
            if (_createWorldFog == value) return;
            _createWorldFog = value;
            Broadcast(ClientboundBossEventPacket.UpdateProperties);
        }
    }

    public IReadOnlyCollection<Guid> Players => _players;

    public virtual bool AddPlayer(Guid playerId)
    {
        if (!_players.Add(playerId)) return false;
        SendTo(playerId, Operation(ClientboundBossEventPacket.Add));
        return true;
    }

    public virtual bool RemovePlayer(Guid playerId)
    {
        if (!_players.Remove(playerId)) return false;
        SendTo(playerId, Operation(ClientboundBossEventPacket.Remove));
        return true;
    }

    public virtual void RemoveAllPlayers()
    {
        if (_players.Count == 0) return;
        var players = _players.ToList();
        _players.Clear();
        foreach (var playerId in players)
            SendTo(playerId, Operation(ClientboundBossEventPacket.Remove));
    }

    public bool ShouldDarkenScreen => DarkenScreen && Visible;

    public bool ShouldPlayBossMusic => PlayBossMusic && Visible;

    public bool ShouldCreateWorldFog => CreateWorldFog && Visible;

    public BossEventOperation Operation(int type)
        => new(type, _name, _progress, (int)_color, (int)_overlay, _darkenScreen, _playBossMusic, _createWorldFog);

    public void Broadcast(int type)
    {
        if (_players.Count == 0) return;
        var operation = Operation(type);
        foreach (var playerId in _players.ToList())
            SendTo(playerId, operation);
    }

    private void SendTo(Guid playerId, BossEventOperation operation)
    {
        if (PlayerResolver?.Invoke(playerId) is not { } player) return;
        var packet = new ClientboundBossEventPacket(Id, operation);
        if (PacketSink is not null)
        {
            PacketSink(player, packet);
            return;
        }
        player.Connection.Send(packet);
    }

    public enum BossBarColor
    {
        Pink,
        Blue,
        Red,
        Green,
        Yellow,
        Purple,
        White,
    }

    public enum BossBarOverlay
    {
        Progress,
        Notched10,
        Notched12,
        Notched20,
    }
}
