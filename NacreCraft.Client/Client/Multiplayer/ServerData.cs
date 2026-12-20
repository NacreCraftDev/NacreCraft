namespace NacreCraft.Client.Multiplayer;

//ServerData one saved multiplayer entry, maps to net.minecraft.client.multiplayer.ServerData
public sealed class ServerData
{
    public string Name { get; set; } = string.Empty;
    public string Ip { get; set; } = string.Empty;
    public byte[]? Icon { get; set; }
    public bool Hidden { get; set; }
    public bool AcceptTextures { get; set; }

    //PingState filled by ServerPinger; never persisted
    public int Ping { get; set; } = -1;
    public string Motd { get; set; } = string.Empty;
    public int OnlinePlayers { get; set; } = -1;
    public int MaxPlayers { get; set; } = -1;

    public ServerData Clone() => new()
    {
        Name = Name,
        Ip = Ip,
        Icon = Icon,
        Hidden = Hidden,
        AcceptTextures = AcceptTextures
    };
}
