using System.Globalization;
using System.Text.Json;
using NacreCraft.Network.Protocol.Login;
using NacreCraft.Network.Protocol.Status;

namespace NacreCraft.Game.Server;

//BanList player ban list, maps to vanilla net.minecraft.server.players.UserBanList
//Persisted to banned-players.json with fields aligned with vanilla uuid/name/created/source/expires/reason
//Name matching as a fallback: in offline mode the uuid is derived from the name, so a hand-written list with only the name still hits
public class BanList : StoredJsonList<BanEntry>
{
    //Forever never expires; like vanilla, this project does no expiry and always writes forever
    public const string Forever = "forever";

    //DefaultReason default text when no reason is given, aligned with vanilla BAN_REASON
    public const string DefaultReason = "Banned by an operator.";

    public BanList(string path) : base(path) { }

    //Path the list file path
    public new string Path => base.Path;

    //File the list file path, maps to vanilla getFile
    public string File => Path;

    public string GetFile() => Path;

    //IsEmpty whether the ban list has no entries, maps to vanilla isEmpty
    public bool IsEmpty => Count == 0;

    //GetUserList the banned player names, maps to vanilla getUserList
    public string[] GetUserList() => Entries.Select(entry => entry.Name).ToArray();

    //GetEntries the ban records, maps to vanilla getEntries
    public IReadOnlyList<BanEntry> GetEntries() => Entries;

    //IsBanned whether the player is banned
    public bool IsBanned(GameProfile profile) => Find(profile) is not null;

    public bool IsBanned(NameAndId user) => Find(ToProfile(user)) is not null;

    //Contains whether the profile is banned, maps to vanilla contains
    public bool Contains(GameProfile profile) => Find(profile) is not null;

    public bool Contains(NameAndId user) => Find(ToProfile(user)) is not null;

    //Get looks up one ban record by profile, maps to vanilla get
    public BanEntry? Get(GameProfile profile) => Find(profile);

    public BanEntry? Get(NameAndId user) => Find(ToProfile(user));

    //Find looks up by uuid then by name, the same dual-index fallback strategy as OpList
    public BanEntry? Find(GameProfile profile)
    {
        RemoveExpired();
        foreach (var entry in Entries)
            if (entry.Id != Guid.Empty && entry.Id == profile.Id) return entry;
        foreach (var entry in Entries)
            if (string.Equals(entry.Name, profile.Name, StringComparison.OrdinalIgnoreCase)) return entry;
        return null;
    }

    //RemoveExpired drops records whose expires timestamp has passed, maps to vanilla removeExpired
    public void RemoveExpired()
    {
        foreach (var entry in Entries.ToList())
        {
            if (!IsExpired(entry)) continue;
            RemoveEntry(candidate => ReferenceEquals(candidate, entry));
        }
    }

    private static bool IsExpired(BanEntry entry)
    {
        if (string.IsNullOrEmpty(entry.Expires) || string.Equals(entry.Expires, Forever, StringComparison.OrdinalIgnoreCase))
            return false;
        return DateTimeOffset.TryParse(entry.Expires, CultureInfo.InvariantCulture, DateTimeStyles.None, out var expires)
            && expires <= DateTimeOffset.UtcNow;
    }

    //Add writes a ban record and persists it; returns false when already on the list
    public bool Add(GameProfile profile, string source, string reason) => Add(profile, source, reason, Forever);

    //Add by name and id, maps to vanilla add(UserBanListEntry)
    public bool Add(NameAndId user, string source, string reason) => Add(ToProfile(user), source, reason, Forever);

    public bool Add(NameAndId user, string source, string reason, string expires)
        => Add(ToProfile(user), source, reason, expires);

    //Add with an explicit expiry string, maps to the vanilla ban entry expires field
    public bool Add(GameProfile profile, string source, string reason, string expires)
    {
        if (Find(profile) is not null) return false;
        AddEntry(new BanEntry(profile.Id, profile.Name, DateTimeOffset.UtcNow.ToString("o"),
            source, expires, reason));
        return true;
    }

    //Remove unbans and returns whether a record was hit
    public bool Remove(GameProfile profile)
    {
        var existing = Find(profile);
        return existing is not null && RemoveEntry(entry => ReferenceEquals(entry, existing));
    }

    //Remove by name and id, maps to vanilla remove(NameAndId)
    public bool Remove(NameAndId user) => Remove(ToProfile(user));

    //ToProfile converts a NameAndId to the profile key used by the search
    private static GameProfile ToProfile(NameAndId user)
        => new(Guid.TryParse(user.Id, out var id) ? id : Guid.Empty, user.Name);

    //ReadEntry reads one ban record; a missing name makes the entry invalid and it is skipped
    protected override BanEntry? ReadEntry(JsonElement element)
    {
        var name = element.TryGetProperty("name", out var nameNode) ? nameNode.GetString() : null;
        if (string.IsNullOrWhiteSpace(name)) return null;
        var idText = element.TryGetProperty("uuid", out var idNode) ? idNode.GetString() : null;
        return new BanEntry(
            Guid.TryParse(idText, out var id) ? id : Guid.Empty,
            name,
            ReadString(element, "created"),
            ReadString(element, "source"),
            ReadString(element, "expires", Forever),
            ReadString(element, "reason", DefaultReason));
    }

    protected override void WriteEntry(Utf8JsonWriter writer, BanEntry entry)
    {
        writer.WriteStartObject();
        writer.WriteString("uuid", entry.Id.ToString("D"));
        writer.WriteString("name", entry.Name);
        writer.WriteString("created", entry.Created);
        writer.WriteString("source", entry.Source);
        writer.WriteString("expires", entry.Expires);
        writer.WriteString("reason", entry.Reason);
        writer.WriteEndObject();
    }

    private static string ReadString(JsonElement element, string key, string fallback = "")
        => element.TryGetProperty(key, out var node) && node.GetString() is { } text ? text : fallback;
}

//BanEntry a single player ban record, fields aligned with vanilla UserBanListEntry
public sealed record BanEntry(Guid Id, string Name, string Created, string Source, string Expires, string Reason);
