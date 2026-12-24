using NacreCraft.Game.Server;
using NacreCraft.Network.Protocol.Login;
using NacreCraft.Network.Protocol.Status;

namespace NacreCraft.Game.Server.Players;

//UserBanList player ban list in the vanilla shape, maps to vanilla net.minecraft.server.players.UserBanList
//The storage and persistence live in the existing BanList; this view exposes the NameAndId-shaped entries the management
//layer and old-file converter use, converting at the boundary instead of keeping two copies of the list
public class UserBanList : BanList
{
    public UserBanList(string path) : base(path)
    {
    }

    //FindEntry looks up one ban record in the vanilla shape
    public UserBanListEntry? FindEntry(GameProfile profile)
        => Find(profile) is { } entry ? UserBanListEntry.FromBanEntry(entry) : null;

    //FindEntry by name and id, maps to vanilla lookup by NameAndId
    public UserBanListEntry? FindEntry(NameAndId user)
        => Get(user) is { } entry ? entry : null;

    //Get returns the vanilla-shaped entry for a profile, maps to vanilla get
    public new UserBanListEntry? Get(GameProfile profile) => FindEntry(profile);

    //Get by name and id, maps to vanilla get
    public new UserBanListEntry? Get(NameAndId user)
        => base.Get(user) is { } entry ? UserBanListEntry.FromBanEntry(entry) : null;

    //IsBanned by name and id, maps to vanilla isBanned
    public new bool IsBanned(NameAndId user) => base.IsBanned(user);

    //Add a vanilla-shaped ban entry, maps to vanilla add(UserBanListEntry)
    public bool Add(UserBanListEntry entry)
    {
        if (entry.User is null) return false;
        var profile = ToProfile(entry.User);
        return base.Add(profile, entry.Source, entry.Reason, entry.Expires);
    }

    //Add by name and id with ban metadata, maps to vanilla add
    public new bool Add(NameAndId user, string source, string reason)
        => base.Add(user, source, reason);

    public new bool Add(NameAndId user, string source, string reason, string expires)
        => base.Add(user, source, reason, expires);

    //Remove by name and id, maps to vanilla remove(NameAndId)
    public new bool Remove(NameAndId user) => base.Remove(user);

    //Remove a vanilla-shaped ban entry, maps to vanilla remove(StoredUserEntry)
    public bool Remove(UserBanListEntry entry) => entry.User is not null && base.Remove(entry.User);

    //Clear removes every ban record, maps to vanilla clear
    public override void Clear() => base.Clear();

    //GetUserList banned player names, maps to vanilla getUserList
    public new string[] GetUserList() => base.GetUserList();

    //GetEntries all ban records in the vanilla shape, maps to vanilla getEntries
    public new IReadOnlyList<UserBanListEntry> GetEntries() => VanillaEntries;

    //VanillaEntries every ban record in the vanilla shape
    public IReadOnlyList<UserBanListEntry> VanillaEntries
        => Entries.Select(UserBanListEntry.FromBanEntry).ToList();

    private static GameProfile ToProfile(NameAndId user)
        => new(Guid.TryParse(user.Id, out var id) ? id : Guid.Empty, user.Name);
}
