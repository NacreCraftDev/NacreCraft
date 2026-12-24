using NacreCraft.Game.Server;

namespace NacreCraft.Game.Server.Players;

//StoredUserList persisted user list base, maps to vanilla net.minecraft.server.players.StoredUserList
//NC's StoredJsonList already implements the JSON array load/save strategy; this class exposes the vanilla-named base
//of the list hierarchy so user lists can be expressed in the vanilla shape without duplicating the persistence code
public abstract class StoredUserList<TEntry> : StoredJsonList<TEntry> where TEntry : class
{
    protected StoredUserList(string path) : base(path)
    {
    }

    //File the backing list file path, maps to vanilla getFile
    public string File => Path;

    //GetFile the backing list file path, maps to vanilla getFile
    public string GetFile() => Path;

    //IsEmpty whether the list has no entries, maps to vanilla isEmpty
    public bool IsEmpty => Count == 0;

    //GetEntries all entries, maps to vanilla getEntries
    public IReadOnlyList<TEntry> GetEntries() => Entries;

    //GetUserList names of the stored entries, maps to vanilla getUserList
    //Concrete lists override this when the user carries a dedicated name field
    public virtual string[] GetUserList() => Entries.Select(entry => entry?.ToString() ?? string.Empty).ToArray();

    //Add adds an entry and persists it; an equal existing entry is rejected, maps to vanilla add
    public bool Add(TEntry entry)
    {
        if (Entries.Contains(entry)) return false;
        AddEntry(entry);
        return true;
    }

    //Remove removes an entry equal to the given one and persists it, maps to vanilla remove(StoredUserEntry)
    public bool Remove(TEntry entry)
        => RemoveEntry(candidate => EqualityComparer<TEntry>.Default.Equals(candidate, entry));

    //Contains whether an equal entry is stored, maps to vanilla contains
    public bool Contains(TEntry entry) => Entries.Contains(entry);
}
