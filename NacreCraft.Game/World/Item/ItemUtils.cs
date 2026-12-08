using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;

namespace NacreCraft.Game.World.Items;

//ItemUtils item helper methods, maps to vanilla net.minecraft.world.item.ItemUtils
//startUsingInstantly waits for the use/action pipeline; onContainerDestroyed waits for the container item layer
public static class ItemUtils
{
    //CreateFilledResult replaces one used item with its container result, maps to vanilla createFilledResult
    public static ItemStack CreateFilledResult(ItemStack itemStack, Player player, ItemStack newItemStack)
        => CreateFilledResult(itemStack, player, newItemStack, true);

    public static ItemStack CreateFilledResult(ItemStack itemStack, Player player, ItemStack newItemStack,
        bool limitCreativeStackSize)
    {
        var creative = player.HasInfiniteMaterials();
        if (limitCreativeStackSize && creative)
        {
            if (!player.Inventory.Contains(newItemStack)) player.Inventory.Add(newItemStack.Copy());
            return itemStack;
        }
        itemStack.Shrink(1);
        if (itemStack.IsEmpty()) return newItemStack;
        if (!player.Inventory.Add(newItemStack.Copy()))
        {
            if (player is ServerPlayer serverPlayer) serverPlayer.Drop(newItemStack, false, false);
        }
        return itemStack;
    }
}
