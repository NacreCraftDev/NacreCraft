using NacreCraft.Game.Server;
using NacreCraft.Network.Protocol.Login;
using NacreCraft.Network.Protocol.Status;

namespace NacreCraft.Game.Server.Players;

//UserWhiteList whitelist in the vanilla shape, maps to vanilla net.minecraft.server.players.UserWhiteList
//The storage and persistence live in the existing WhiteList; this view exposes the NameAndId-shaped entries used by the
//management layer and the old-file converter
public class UserWhiteList : WhiteList
{
    public UserWhiteList(string path) : base(path)
    {
    }

    //FindEntry looks up one whitelist record in the vanilla shape
    public UserWhiteListEntry? FindEntry(GameProfile profile)
    {
        foreach (var entry in Entries)
            if (entry.Id == profile.Id || string.Equals(entry.Name, profile.Name, StringComparison.OrdinalIgnoreCase))
                return new UserWhiteListEntry(NameAndId.From(entry.Id, entry.Name));
        return null;
    }

    //FindEntry by name and id, maps to vanilla lookup by NameAndId
    public UserWhiteListEntry? FindEntry(NameAndId user)
    {
        foreach (var entry in Entries)
            if (NameAndId.From(entry.Id, entry.Name) == user
                || string.Equals(entry.Name, user.Name, StringComparison.OrdinalIgnoreCase))
                return new UserWhiteListEntry(NameAndId.From(entry.Id, entry.Name));
        return null;
    }

    //Get returns the vanilla-shaped entry for a profile, maps to vanilla get
    public new UserWhiteListEntry? Get(GameProfile profile) => FindEntry(profile);

    //Get by name and id, maps to vanilla get
    public new UserWhiteListEntry? Get(NameAndId user) => FindEntry(user);

    //IsWhiteListed by name and id, maps to vanilla isWhiteListed
    public new bool IsWhiteListed(NameAndId user) => base.IsWhiteListed(user);

    //Add a vanilla-shaped whitelist entry, maps to vanilla add(UserWhiteListEntry)
    public bool Add(UserWhiteListEntry entry) => entry.User is not null && base.Add(entry.User);

    //Add by name and id, maps to vanilla add
    public new bool Add(NameAndId user) => base.Add(user);

    //Remove by name and id, maps to vanilla remove(NameAndId)
    public new bool Remove(NameAndId user) => base.Remove(user);

    //Remove a vanilla-shaped whitelist entry, maps to vanilla remove(StoredUserEntry)
    public bool Remove(UserWhiteListEntry entry) => entry.User is not null && base.Remove(entry.User);

    //Clear removes every whitelist record, maps to vanilla clear
    public new void Clear() => base.Clear();

    //GetUserList whitelisted player names, maps to vanilla getUserList
    public new string[] GetUserList() => base.GetUserList();

    //GetEntries all whitelist records in the vanilla shape, maps to vanilla getEntries
    public new IReadOnlyList<UserWhiteListEntry> GetEntries() => VanillaEntries;

    //VanillaEntries every whitelist record in the vanilla shape
    public IReadOnlyList<UserWhiteListEntry> VanillaEntries
        => Entries.Select(entry => new UserWhiteListEntry(NameAndId.From(entry.Id, entry.Name))).ToList();
}
