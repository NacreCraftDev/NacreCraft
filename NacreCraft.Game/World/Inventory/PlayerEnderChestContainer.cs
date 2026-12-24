using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Nbt;

namespace NacreCraft.Game.World.Inventory;

//PlayerEnderChestContainer the player's ender chest inventory, maps to vanilla net.minecraft.world.inventory.PlayerEnderChestContainer
//27 slots shared by every ender chest the player opens; tracks the active chest block entity to forward open/close and distance checks
public sealed class PlayerEnderChestContainer : SimpleContainer
{
    private EnderChestBlockEntity? _activeChest;

    public PlayerEnderChestContainer() : base(27) { }

    //ActiveChest the ender chest block entity currently opened by this player, null while no menu is open
    public EnderChestBlockEntity? ActiveChest => _activeChest;

    //SetActiveChest points the open container at the ender chest block entity being viewed, maps to vanilla setActiveChest
    public void SetActiveChest(EnderChestBlockEntity? activeChest) => _activeChest = activeChest;

    //IsActiveChest whether the given block entity is the one currently open, maps to vanilla isActiveChest
    public bool IsActiveChest(EnderChestBlockEntity? chest) => ReferenceEquals(_activeChest, chest);

    //StartOpen forwards the open notification to the active block entity, maps to vanilla startOpen
    public void StartOpen(Player? player) => _activeChest?.StartOpen(player);

    //StopOpen forwards the close notification and clears the active chest, maps to vanilla stopOpen
    public void StopOpen(Player? player)
    {
        _activeChest?.StopOpen(player);
        _activeChest = null;
    }

    //StillValid valid while the active chest still exists and the player is close enough, maps to vanilla stillValid
    public bool StillValid(ServerPlayer player) => _activeChest is null || _activeChest.StillValid(player);

    //FromSlots restores the saved ender items list, each entry carries Slot plus the item stack fields, maps to vanilla fromTag
    public void FromSlots(ListTag? list)
    {
        ClearContent();
        if (list is null) return;
        for (var i = 0; i < list.Count; i++)
        {
            if (list.GetCompound(i) is not { } entry) continue;
            var slot = entry.GetByteValue("Slot") & 255;
            if (slot >= Size) continue;
            var stack = ItemStack.ReadNbt(entry);
            if (stack.IsEmpty()) continue;
            SetItem(slot, stack);
        }
        SetChanged();
    }

    //StoreAsSlots serializes every non-empty slot as Slot plus the item stack fields, maps to vanilla createTagCollection
    public ListTag StoreAsSlots()
    {
        var list = new ListTag();
        for (var i = 0; i < Size; i++)
        {
            var stack = GetItem(i);
            if (stack.IsEmpty()) continue;
            if (ItemStack.ToNbt(stack) is not { } entry) continue;
            entry.PutByte("Slot", (byte)i);
            list.Add(entry);
        }
        return list;
    }
}
