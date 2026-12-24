using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Nbt;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Level.Block;

//VaultServerData server-only vault reward tracking and ejection queue, maps to vanilla net.minecraft.world.level.block.entity.vault.VaultServerData
public sealed class VaultServerData
{
    public const string TagName = "server_data";
    private const int MaxRewardPlayers = 128;

    private readonly LinkedList<Guid> _rewardedPlayers = new();
    private readonly List<ItemStack> _itemsToEject = new();
    private long _stateUpdatingResumesAt;
    private long _lastInsertFailTimestamp;

    public bool IsDirty { get; internal set; }

    public long StateUpdatingResumesAt => _stateUpdatingResumesAt;

    public int TotalEjectionsNeeded { get; private set; }

    public IReadOnlyCollection<Guid> RewardedPlayers => _rewardedPlayers;

    public long GetLastInsertFailTimestamp() => _lastInsertFailTimestamp;

    public void SetLastInsertFailTimestamp(long timestamp) => _lastInsertFailTimestamp = timestamp;

    public IReadOnlyList<Guid> GetRewardedPlayers() => _rewardedPlayers.ToList();

    public bool HasRewardedPlayer(Player player) => _rewardedPlayers.Contains(player.Uuid);

    public void AddToRewardedPlayers(Player player)
    {
        if (!_rewardedPlayers.Contains(player.Uuid)) _rewardedPlayers.AddLast(player.Uuid);
        while (_rewardedPlayers.Count > MaxRewardPlayers && _rewardedPlayers.First is { } first)
            _rewardedPlayers.RemoveFirst();
        IsDirty = true;
    }

    public void PauseStateUpdatingUntil(long timestamp)
    {
        _stateUpdatingResumesAt = timestamp;
        IsDirty = true;
    }

    public IReadOnlyList<ItemStack> GetItemsToEject() => _itemsToEject;

    public void MarkEjectionFinished()
    {
        TotalEjectionsNeeded = 0;
        IsDirty = true;
    }

    public void SetItemsToEject(IReadOnlyList<ItemStack> items)
    {
        _itemsToEject.Clear();
        _itemsToEject.AddRange(items);
        TotalEjectionsNeeded = _itemsToEject.Count;
        IsDirty = true;
    }

    public ItemStack GetNextItemToEject()
        => _itemsToEject.Count == 0 ? ItemStack.Empty : _itemsToEject[^1];

    public ItemStack PopNextItemToEject()
    {
        if (_itemsToEject.Count == 0) return ItemStack.Empty;
        IsDirty = true;
        var item = _itemsToEject[^1];
        _itemsToEject.RemoveAt(_itemsToEject.Count - 1);
        return item;
    }

    public void Set(VaultServerData from)
    {
        _stateUpdatingResumesAt = from._stateUpdatingResumesAt;
        _itemsToEject.Clear();
        _itemsToEject.AddRange(from._itemsToEject);
        _rewardedPlayers.Clear();
        foreach (var playerId in from._rewardedPlayers) _rewardedPlayers.AddLast(playerId);
        TotalEjectionsNeeded = from.TotalEjectionsNeeded;
    }

    public float EjectionProgress()
    {
        if (TotalEjectionsNeeded == 1) return 1.0f;
        return 1.0f - Mth.InverseLerp(_itemsToEject.Count, 1.0f, TotalEjectionsNeeded);
    }

    public void Load(CompoundTag tag)
    {
        _rewardedPlayers.Clear();
        var rewarded = new List<Guid>();
        TrialChamberNbt.ReadUuidCollection(tag.GetList("rewarded_players"), rewarded);
        foreach (var playerId in rewarded) _rewardedPlayers.AddLast(playerId);
        _stateUpdatingResumesAt = tag.GetLongOr("state_updating_resumes_at", 0L);
        _itemsToEject.Clear();
        _itemsToEject.AddRange(TrialChamberNbt.ReadItemList(tag.GetList("items_to_eject")));
        TotalEjectionsNeeded = tag.GetIntOr("total_ejections_needed", 0);
    }

    public void Save(CompoundTag tag)
    {
        tag.Put("rewarded_players", TrialChamberNbt.WriteUuidList(_rewardedPlayers));
        tag.PutLong("state_updating_resumes_at", _stateUpdatingResumesAt);
        tag.Put("items_to_eject", TrialChamberNbt.WriteItemList(_itemsToEject));
        tag.PutInt("total_ejections_needed", TotalEjectionsNeeded);
    }
}
