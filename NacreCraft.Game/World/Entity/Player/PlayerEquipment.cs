using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;

namespace NacreCraft.Game.World.Entity;

//PlayerEquipment the equipment view of a player, maps to vanilla net.minecraft.world.entity.player.PlayerEquipment
//The main-hand slot is not a separate slot: reads and writes go to the selected hotbar slot, so holding a sword and selecting
//another hotbar slot change the same equipment entry
public sealed class PlayerEquipment(Player player) : EntityEquipment
{
    public Player Player => player;

    //InventorySlot maps a non-mainhand equipment slot onto the ServerPlayer menu inventory layout
    //The menu inventory uses the vanilla player container indices: 36 feet, 37 legs, 38 chest, 39 head, 40 offhand
    private static int InventorySlot(EquipmentSlot slot) => slot switch
    {
        EquipmentSlot.FEET => 36,
        EquipmentSlot.LEGS => 37,
        EquipmentSlot.CHEST => 38,
        EquipmentSlot.HEAD => 39,
        EquipmentSlot.OFFHAND => 40,
        _ => -1,
    };

    public override ItemStack Get(EquipmentSlot slot)
    {
        //ServerPlayer keeps its playable inventory in PlayerInventory; route equipment reads there so GetItemInHand and menu contents agree
        if (player is ServerPlayer serverPlayer)
        {
            if (slot == EquipmentSlot.MAINHAND) return serverPlayer.Inventory.GetSelectedItem();
            var index = InventorySlot(slot);
            if (index >= 0) return serverPlayer.Inventory.GetItem(index);
            return base.Get(slot);
        }
        return slot == EquipmentSlot.MAINHAND ? player.Inventory.SelectedItem : base.Get(slot);
    }

    public override void Set(EquipmentSlot slot, ItemStack stack)
    {
        if (player is ServerPlayer serverPlayer)
        {
            if (slot == EquipmentSlot.MAINHAND)
            {
                serverPlayer.Inventory.SetItem(serverPlayer.Inventory.SelectedSlot, stack ?? ItemStack.Empty);
                return;
            }
            var index = InventorySlot(slot);
            if (index >= 0)
            {
                serverPlayer.Inventory.SetItem(index, stack ?? ItemStack.Empty);
                return;
            }
            base.Set(slot, stack ?? ItemStack.Empty);
            return;
        }
        if (slot == EquipmentSlot.MAINHAND) player.Inventory.SelectedItem = stack;
        else base.Set(slot, stack);
    }

    public override bool IsEmpty()
    {
        if (player is ServerPlayer serverPlayer)
        {
            if (!serverPlayer.Inventory.GetSelectedItem().IsEmpty()) return false;
            if (!serverPlayer.Inventory.GetItem(36).IsEmpty()) return false;
            if (!serverPlayer.Inventory.GetItem(37).IsEmpty()) return false;
            if (!serverPlayer.Inventory.GetItem(38).IsEmpty()) return false;
            if (!serverPlayer.Inventory.GetItem(39).IsEmpty()) return false;
            if (!serverPlayer.Inventory.GetItem(40).IsEmpty()) return false;
            return base.IsEmpty();
        }
        return player.Inventory.SelectedItem.IsEmpty() && base.IsEmpty();
    }

    public override void Clear()
    {
        if (player is ServerPlayer serverPlayer)
        {
            serverPlayer.Inventory.SetItem(serverPlayer.Inventory.SelectedSlot, ItemStack.Empty);
            serverPlayer.Inventory.SetItem(36, ItemStack.Empty);
            serverPlayer.Inventory.SetItem(37, ItemStack.Empty);
            serverPlayer.Inventory.SetItem(38, ItemStack.Empty);
            serverPlayer.Inventory.SetItem(39, ItemStack.Empty);
            serverPlayer.Inventory.SetItem(40, ItemStack.Empty);
            base.Clear();
            return;
        }
        base.Clear();
    }
}
