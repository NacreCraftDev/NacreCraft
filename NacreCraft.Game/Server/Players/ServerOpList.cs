using NacreCraft.Game.Server;
using NacreCraft.Network.Protocol.Login;
using NacreCraft.Network.Protocol.Status;
using NacreCraft.Registry;

namespace NacreCraft.Game.Server.Players;

//ServerOpList operator list in the vanilla shape, maps to vanilla net.minecraft.server.players.ServerOpList
//The storage and persistence live in the existing OpList; this view exposes the NameAndId-shaped entries used by the
//management layer and the old-file converter
public class ServerOpList : OpList
{
    public ServerOpList(string path) : base(path)
    {
    }

    //FindEntry looks up one operator record in the vanilla shape
    public ServerOpListEntry? FindEntry(GameProfile profile)
    {
        foreach (var entry in Entries)
            if (entry.Id == profile.Id || string.Equals(entry.Name, profile.Name, StringComparison.OrdinalIgnoreCase))
                return ToEntry(entry);
        return null;
    }

    //FindEntry by name and id, maps to vanilla lookup by NameAndId
    public ServerOpListEntry? FindEntry(NameAndId user)
    {
        foreach (var entry in Entries)
            if (string.Equals(entry.Id.ToString("D"), user.Id, StringComparison.OrdinalIgnoreCase)
                || string.Equals(entry.Name, user.Name, StringComparison.OrdinalIgnoreCase))
                return ToEntry(entry);
        return null;
    }

    //Get returns the vanilla-shaped entry for a profile, maps to vanilla get
    public new ServerOpListEntry? Get(GameProfile profile) => FindEntry(profile);

    //Get by name and id, maps to vanilla get
    public new ServerOpListEntry? Get(NameAndId user) => FindEntry(user);

    //IsOp by name and id, maps to vanilla check
    public new bool IsOp(NameAndId user) => base.IsOp(user);

    //CanBypassPlayerLimit by name and id, maps to vanilla canBypassPlayerLimit
    public new bool CanBypassPlayerLimit(NameAndId user) => base.CanBypassPlayerLimit(user);

    //Add a vanilla-shaped operator entry, maps to vanilla add(ServerOpListEntry)
    public bool Add(ServerOpListEntry entry)
    {
        if (entry.User is null) return false;
        return base.Add(entry.User, (int)entry.Permissions, entry.BypassesPlayerLimit);
    }

    //Add by name and id, maps to vanilla add
    public new bool Add(NameAndId user, PermissionLevel permissions, bool bypassesPlayerLimit = false)
        => base.Add(user, permissions, bypassesPlayerLimit);

    //Remove by name and id, maps to vanilla remove(NameAndId)
    public new bool Remove(NameAndId user) => base.Remove(user);

    //Remove a vanilla-shaped operator entry, maps to vanilla remove(StoredUserEntry)
    public bool Remove(ServerOpListEntry entry) => entry.User is not null && base.Remove(entry.User);

    //Clear removes every operator record, maps to vanilla clear
    public new void Clear() => base.Clear();

    //GetUserList operator names, maps to vanilla getUserList
    public new string[] GetUserList() => base.GetUserList();

    //GetEntries all operator records in the vanilla shape, maps to vanilla getEntries
    public new IReadOnlyList<ServerOpListEntry> GetEntries() => VanillaEntries;

    //VanillaEntries every operator record in the vanilla shape
    public IReadOnlyList<ServerOpListEntry> VanillaEntries => Entries.Select(ToEntry).ToList();

    private static ServerOpListEntry ToEntry(OpEntry entry)
        => new(NameAndId.From(entry.Id, entry.Name), (PermissionLevel)entry.Level, entry.BypassesPlayerLimit);
}
