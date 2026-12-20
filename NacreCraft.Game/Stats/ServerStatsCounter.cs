using System.Text.Json;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Registry;

namespace NacreCraft.Game.Stats;

//ServerStatsCounter server-side statistic storage, maps to vanilla net.minecraft.stats.ServerStatsCounter
//The first batch keeps the counters in memory and persists the dirty set as a small JSON map; the vanilla typed JSON codec
//is not ported yet, so the file is a string key map owned by this class rather than the vanilla stats layout
public sealed class ServerStatsCounter : StatsCounter
{
    private readonly string? _file;
    private readonly HashSet<Stat> _dirty = new();

    public ServerStatsCounter(string? file = null)
    {
        _file = file;
        if (file is not null) Load();
    }

    public override void SetValue(Player? player, Stat stat, int count)
    {
        base.SetValue(player, stat, count);
        _dirty.Add(stat);
    }

    public void MarkAllDirty() => _dirty.UnionWith(Counters.Keys);

    //SendStats sends and clears the dirty counters, maps to vanilla sendStats
    public void SendStats(ServerPlayer player)
    {
        if (_dirty.Count == 0) return;
        var packet = new Dictionary<(int Type, int Value), int>(_dirty.Count);
        foreach (var stat in _dirty)
        {
            var typeId = BuiltInRegistries.STAT_TYPE.GetId(stat.Type);
            if (typeId < 0) continue;
            packet[(typeId, stat.ValueId)] = GetValue(stat);
        }
        _dirty.Clear();
        if (packet.Count > 0) player.Connection.Send(new ClientboundAwardStatsPacket(packet));
    }

    //Save writes the counters to the configured file; a missing path makes this a no-op for detached tests
    public void Save()
    {
        if (_file is null) return;
        try
        {
            var directory = Path.GetDirectoryName(_file);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            var map = Counters.ToDictionary(
                entry => entry.Key.Type.Id + "|" + Stats.ValueKey(entry.Key.Value),
                entry => entry.Value);
            File.WriteAllText(_file, JsonSerializer.Serialize(map));
        }
        catch (Exception e)
        {
            NacreCraft.Logging.Log.Error($"Stats save failed {_file}: {e.Message}");
        }
    }

    //Load reads the string map written by Save, resolving each entry back through the registries
    public void Load()
    {
        if (_file is null || !File.Exists(_file)) return;
        try
        {
            var map = JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(_file));
            if (map is null) return;
            foreach (var (key, value) in map)
            {
                var separator = key.IndexOf('|');
                if (separator <= 0) continue;
                var stat = Stats.Resolve(key[..separator], key[(separator + 1)..]);
                if (stat is not null) base.SetValue(null, stat, value);
            }
        }
        catch (Exception e)
        {
            NacreCraft.Logging.Log.Error($"Stats load failed {_file}: {e.Message}");
        }
    }
}
