using System.Collections.Concurrent;
using NacreCraft.Registry;

namespace NacreCraft.Storage;

//PlayerMap vanilla per-player ignore flag table, maps to net.minecraft.server.level.PlayerMap
//Keyed by identity like vanilla's Object2BooleanMap; concurrent because chunk workers and the main thread read and write it
public sealed class PlayerMap
{
    private readonly ConcurrentDictionary<Entity, bool> _players =
        new(ReferenceEqualityComparer.Instance);

    //GetAllPlayers the tracked player keys
    public IReadOnlyCollection<Entity> GetAllPlayers() => _players.Keys.ToArray();

    //AddPlayer adds a player with its initial ignored flag, maps to vanilla addPlayer
    public void AddPlayer(Entity player, bool ignored)
    {
        ArgumentNullException.ThrowIfNull(player);
        _players[player] = ignored;
    }

    //RemovePlayer drops a player from the map, maps to vanilla removePlayer
    public void RemovePlayer(Entity player)
    {
        ArgumentNullException.ThrowIfNull(player);
        _players.TryRemove(player, out _);
    }

    //IgnorePlayer sets the player's ignored flag to true without adding unknown players, maps to vanilla ignorePlayer
    public void IgnorePlayer(Entity player)
    {
        ArgumentNullException.ThrowIfNull(player);
        if (_players.ContainsKey(player)) _players[player] = true;
    }

    //UnIgnorePlayer sets the player's ignored flag to false without adding unknown players, maps to vanilla unIgnorePlayer
    public void UnIgnorePlayer(Entity player)
    {
        ArgumentNullException.ThrowIfNull(player);
        if (_players.ContainsKey(player)) _players[player] = false;
    }

    //IgnoredOrUnknown returns true for an unknown player so callers treat missing state as ignored, maps to vanilla
    public bool IgnoredOrUnknown(Entity player)
        => !_players.TryGetValue(player, out var ignored) || ignored;

    //Ignored returns the stored flag, false when the player is unknown, maps to vanilla getBoolean default false
    public bool Ignored(Entity player)
        => _players.TryGetValue(player, out var ignored) && ignored;

    public bool Contains(Entity player) => _players.ContainsKey(player);

    public int Count => _players.Count;

    public void Clear() => _players.Clear();
}

//PlayerMap<V> per-player value table, the NC generic form of PlayerMap
//Looked up by player uuid on the game thread and by chunk workers, so the backing dictionary is concurrent
public sealed class PlayerMap<V>
{
    private readonly ConcurrentDictionary<Guid, V> _values = new();

    public V? Get(Guid playerId) => _values.TryGetValue(playerId, out var value) ? value : default;

    public void Put(Guid playerId, V value) => _values[playerId] = value;

    public V? Remove(Guid playerId) => _values.TryRemove(playerId, out var value) ? value : default;

    public IReadOnlyCollection<KeyValuePair<Guid, V>> Entries => _values.ToArray();

    public int Count => _values.Count;

    public void Clear() => _values.Clear();

    public bool TryGet(Guid playerId, out V value) => _values.TryGetValue(playerId, out value!);

    public bool TryRemove(Guid playerId, out V value) => _values.TryRemove(playerId, out value!);

    public bool Contains(Guid playerId) => _values.ContainsKey(playerId);

    public V GetOrAdd(Guid playerId, Func<Guid, V> factory)
        => _values.GetOrAdd(playerId, factory);

    public V GetOrAdd(Guid playerId, V value) => _values.GetOrAdd(playerId, value);

    public V AddOrUpdate(Guid playerId, V addValue, Func<Guid, V, V> update)
    {
        while (true)
        {
            if (_values.TryGetValue(playerId, out var existing))
            {
                var updated = update(playerId, existing);
                if (_values.TryUpdate(playerId, updated, existing)) return updated;
                continue;
            }
            if (_values.TryAdd(playerId, addValue)) return addValue;
        }
    }
}
