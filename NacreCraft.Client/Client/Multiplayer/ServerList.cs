using NacreCraft.Nbt;

namespace NacreCraft.Client.Multiplayer;

//ServerList loads and saves servers.dat, maps to net.minecraft.client.multiplayer.ServerList
//Root compound key "servers" holds one compound per entry, the same layout vanilla uses
public sealed class ServerList
{
    private readonly string _path;
    private readonly List<ServerData> _servers = new();

    public ServerList(string? path = null)
        => _path = path ?? Path.Combine(AppContext.BaseDirectory, "servers.dat");

    public IReadOnlyList<ServerData> Servers => _servers;

    public int Count => _servers.Count;

    public ServerData this[int index] => _servers[index];

    public void Load()
    {
        _servers.Clear();
        try
        {
            var root = NbtIo.ReadCompressed(_path, NbtAccounter.UnlimitedHeap());
            var list = root?.GetList("servers");
            if (list is null) return;
            for (var i = 0; i < list.Count; i++)
            {
                var entry = list.GetCompound(i);
                if (entry is null) continue;
                _servers.Add(new ServerData
                {
                    Name = entry.GetStringValue("name"),
                    Ip = entry.GetStringValue("ip"),
                    Icon = entry.GetByteArray("icon")?.Value,
                    Hidden = entry.GetBooleanOr("hidden", false),
                    AcceptTextures = entry.GetBooleanOr("acceptTextures", false)
                });
            }
        }
        catch (Exception)
        {
            //A damaged servers.dat must not stop the game from starting with an empty list
            _servers.Clear();
        }
    }

    public void Save()
    {
        var root = new CompoundTag();
        var list = new ListTag();
        foreach (var server in _servers)
        {
            var entry = new CompoundTag();
            entry.PutString("name", server.Name);
            entry.PutString("ip", server.Ip);
            if (server.Icon is { Length: > 0 }) entry.PutByteArray("icon", server.Icon);
            entry.PutBoolean("hidden", server.Hidden);
            entry.PutBoolean("acceptTextures", server.AcceptTextures);
            list.Add(entry);
        }
        root.Put("servers", list);
        try
        {
            NbtIo.WriteCompressed(root, _path);
        }
        catch (Exception)
        {
            //Write failures are non-fatal; the in-memory list is still usable for this session
        }
    }

    public void Add(ServerData server, bool save = true)
    {
        _servers.Add(server);
        if (save) Save();
    }

    public void RemoveAt(int index)
    {
        if ((uint)index >= (uint)_servers.Count) return;
        _servers.RemoveAt(index);
        Save();
    }

    public void Replace(int index, ServerData server)
    {
        if ((uint)index >= (uint)_servers.Count) return;
        _servers[index] = server;
        Save();
    }

    public void Move(int from, int to)
    {
        if ((uint)from >= (uint)_servers.Count || (uint)to >= (uint)_servers.Count) return;
        var server = _servers[from];
        _servers.RemoveAt(from);
        _servers.Insert(to, server);
        Save();
    }
}
