using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//VaultSharedData shared vault display item and connected players, maps to vanilla net.minecraft.world.level.block.entity.vault.VaultSharedData
public sealed class VaultSharedData
{
    public const string TagName = "shared_data";

    private ItemStack _displayItem = ItemStack.Empty;
    private HashSet<Guid> _connectedPlayers = new();
    private double _connectedParticlesRange = VaultConfig.DEFAULT.DeactivationRange;

    public bool IsDirty { get; internal set; }

    public ItemStack DisplayItem => _displayItem;

    public bool HasDisplayItem => !_displayItem.IsEmpty();

    public IReadOnlySet<Guid> ConnectedPlayers => _connectedPlayers;

    public IReadOnlySet<Guid> GetConnectedPlayers() => _connectedPlayers;

    public bool HasConnectedPlayers => _connectedPlayers.Count > 0;

    public double ConnectedParticlesRange => _connectedParticlesRange;

    public double GetConnectedParticlesRange() => _connectedParticlesRange;

    public void SetDisplayItem(ItemStack stack)
    {
        if (_displayItem.IsEmpty() && stack.IsEmpty()) return;
        if (!_displayItem.IsEmpty() && !stack.IsEmpty()
            && _displayItem.GetCount() == stack.GetCount()
            && _displayItem.IsSameItemAndComponentsAs(stack)) return;
        _displayItem = stack.Copy();
        IsDirty = true;
    }

    public void UpdateConnectedPlayersWithinRange(ServerLevel level, BlockPos pos, VaultServerData serverData,
        VaultConfig config, double limit)
    {
        var rewarded = serverData.GetRewardedPlayers();
        var current = new HashSet<Guid>();
        var detected = config.PlayerDetector.Detect(level, config.EntitySelector, pos, limit, false);
        foreach (var playerId in detected)
            if (!rewarded.Contains(playerId)) current.Add(playerId);
        if (_connectedPlayers.SetEquals(current)) return;
        _connectedPlayers = current;
        IsDirty = true;
    }

    public void Set(VaultSharedData from)
    {
        _displayItem = from._displayItem;
        _connectedPlayers = new HashSet<Guid>(from._connectedPlayers);
        _connectedParticlesRange = from._connectedParticlesRange;
    }

    public void Load(CompoundTag tag)
    {
        _displayItem = tag.GetCompound("display_item") is { } displayTag
            ? ItemStack.ReadNbt(displayTag)
            : ItemStack.Empty;
        _connectedPlayers = new HashSet<Guid>();
        TrialChamberNbt.ReadUuidCollection(tag.GetList("connected_players"), _connectedPlayers);
        _connectedParticlesRange = tag.GetDouble("connected_particles_range") is { } range
            ? range.Value
            : VaultConfig.DEFAULT.DeactivationRange;
    }

    public void Save(CompoundTag tag)
    {
        if (ItemStack.ToNbt(_displayItem) is { } displayTag) tag.Put("display_item", displayTag);
        tag.Put("connected_players", TrialChamberNbt.WriteUuidList(_connectedPlayers));
        tag.PutDouble("connected_particles_range", _connectedParticlesRange);
    }
}
