using System.Text.Json;
using NacreCraft.Network.Protocol.Login;
using NacreCraft.Network.Protocol.Status;
using NacreCraft.Logging;

namespace NacreCraft.Game.Server;

//WhiteList whitelist, maps to vanilla net.minecraft.server.players.WhiteList
//Persisted to whitelist.json with fields aligned with vanilla uuid/name; a list with only a name still hits by name
public class WhiteList
{
    private readonly string _path;
    private readonly Dictionary<Guid, WhiteListEntry> _byId = new();
    private readonly Dictionary<string, WhiteListEntry> _byName = new(StringComparer.OrdinalIgnoreCase);

    public WhiteList(string path)
    {
        _path = path;
        Load();
    }

    //Path the list file path
    public string Path => _path;

    //File the list file path, maps to vanilla getFile
    public string File => _path;

    public string GetFile() => _path;

    //Count the number of list entries
    public int Count => _byName.Count;

    //IsEmpty whether the list has no entries, maps to vanilla isEmpty
    public bool IsEmpty => _byName.Count == 0;

    //Names a snapshot of list names, listed by the command
    public IReadOnlyList<string> Names => _byName.Values.Select(e => e.Name).ToList();

    //GetUserList the whitelisted names, maps to vanilla getUserList
    public string[] GetUserList() => _byName.Values.Select(e => e.Name).ToArray();

    //GetEntries the whitelist records, maps to vanilla getEntries
    public IReadOnlyList<WhiteListEntry> GetEntries() => Entries;

    //Get looks up one whitelist record by profile, maps to vanilla get
    public WhiteListEntry? Get(GameProfile profile) => Find(profile);

    public WhiteListEntry? Get(NameAndId user) => Find(ToProfile(user));

    //Contains whether the profile is on the whitelist, maps to vanilla contains
    public bool Contains(GameProfile profile) => Find(profile) is not null;

    public bool Contains(NameAndId user) => Find(ToProfile(user)) is not null;

    //IsAllowed whether it is on the whitelist
    public bool IsAllowed(GameProfile profile) => Find(profile) is not null;

    public bool IsAllowed(NameAndId user) => IsAllowed(ToProfile(user));

    //IsWhiteListed vanilla spelling of the whitelist membership check
    public bool IsWhiteListed(GameProfile profile) => IsAllowed(profile);

    public bool IsWhiteListed(NameAndId user) => IsAllowed(user);

    //Entries a snapshot of the whitelist records, used by the management RPC
    public IReadOnlyList<WhiteListEntry> Entries => _byName.Values.ToList();

    //Clear removes every record and persists the empty list
    public void Clear()
    {
        _byId.Clear();
        _byName.Clear();
        Save();
    }

    //Add writes to the list and persists it; returns whether an entry was added
    public bool Add(GameProfile profile)
    {
        var added = Find(profile) is null;
        Index(new WhiteListEntry(profile.Id, profile.Name));
        Save();
        return added;
    }

    //Add by name and id, maps to vanilla add(UserWhiteListEntry)
    public bool Add(NameAndId user) => Add(ToProfile(user));

    //Remove removes from the list and persists it; returns whether an entry was hit
    public bool Remove(GameProfile profile)
    {
        var existing = Find(profile);
        if (existing is null) return false;
        _byId.Remove(existing.Id);
        _byName.Remove(existing.Name);
        Save();
        return true;
    }

    //Remove by name and id, maps to vanilla remove(NameAndId)
    public bool Remove(NameAndId user) => Remove(ToProfile(user));

    //ToProfile converts a NameAndId to the profile key used by the id and name indices
    private static GameProfile ToProfile(NameAndId user)
        => new(Guid.TryParse(user.Id, out var id) ? id : Guid.Empty, user.Name);

    //Find looks up by uuid then by name
    private WhiteListEntry? Find(GameProfile profile)
    {
        if (_byId.TryGetValue(profile.Id, out var byId)) return byId;
        return _byName.TryGetValue(profile.Name, out var byName) ? byName : null;
    }

    //Index registers an entry; an old same-name entry is cleared first so two uuids do not fight over one name
    private void Index(WhiteListEntry entry)
    {
        if (_byName.TryGetValue(entry.Name, out var previous))
            _byId.Remove(previous.Id);
        _byId.Remove(entry.Id);
        _byName[entry.Name] = entry;
    }

    //Reload re-reads the list from disk, used by the whitelist reload command
    public void Reload() => Load();

    //Load reads the list; a missing file creates an empty list and a parse failure is treated as empty without blocking startup
    public void Load()
    {
        _byId.Clear();
        _byName.Clear();
        if (!System.IO.File.Exists(_path))
        {
            Log.Info($"whitelist.json does not exist, generating an empty list at {_path}");
            Save();
            return;
        }

        try
        {
            using var document = JsonDocument.Parse(System.IO.File.ReadAllText(_path));
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                Log.Warning($"whitelist.json top level is not an array, treating it as empty {_path}");
                return;
            }

            foreach (var element in document.RootElement.EnumerateArray())
            {
                var name = element.TryGetProperty("name", out var nameNode) ? nameNode.GetString() : null;
                if (string.IsNullOrWhiteSpace(name))
                {
                    Log.Warning($"whitelist.json entry is missing name, skipped {element}");
                    continue;
                }
                var idText = element.TryGetProperty("uuid", out var idNode) ? idNode.GetString() : null;
                //When the uuid is missing or invalid only the name index is used; a hand-written list may contain only names
                var id = Guid.TryParse(idText, out var parsedId) ? parsedId : Guid.Empty;
                var entry = new WhiteListEntry(id, name);
                _byName[name] = entry;
                if (id != Guid.Empty) _byId[id] = entry;
            }
            Log.Info($"Whitelist loaded {_path} with {_byName.Count} entries");
        }
        catch (Exception e)
        {
            Log.Error($"whitelist.json parse failed, treating it as empty {_path}: {e.Message}");
        }
    }

    //Save writes the list; a write failure only logs and does not affect running
    public void Save()
    {
        try
        {
            var directory = System.IO.Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                writer.WriteStartArray();
                foreach (var entry in _byName.Values)
                {
                    writer.WriteStartObject();
                    writer.WriteString("uuid", entry.Id.ToString("D"));
                    writer.WriteString("name", entry.Name);
                    writer.WriteEndObject();
                }
                writer.WriteEndArray();
            }
            System.IO.File.WriteAllText(_path, System.Text.Encoding.UTF8.GetString(stream.ToArray()));
        }
        catch (Exception e)
        {
            Log.Error($"whitelist.json write failed {_path}: {e.Message}");
        }
    }

    //WhiteListEntry a single whitelist record
    public sealed record WhiteListEntry(Guid Id, string Name);
}
