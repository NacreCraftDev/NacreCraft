using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items.Component;

namespace NacreCraft.Game.World.Items;

//ItemUtils item helper methods, maps to vanilla net.minecraft.world.item.ItemUtils
//startUsingInstantly waits for the use/action pipeline; onContainerDestroyed waits for the container item layer
public static class ItemUtils
{
    //HurtAndBreak damages an item stack with MAX_DAMAGE/DAMAGE components; creative players do not consume durability
    //Returns true when the item breaks, matching the break result of vanilla ItemStack.hurtAndBreak
    public static bool HurtAndBreak(ItemStack stack, int amount, Player player)
    {
        if (stack.IsEmpty() || player.HasInfiniteMaterials()) return false;
        if (stack.Get<object>(DataComponents.MAX_DAMAGE) is not int maxDamage || maxDamage <= 0) return false;
        var current = stack.Get<object>(DataComponents.DAMAGE) is int damage ? damage : 0;
        var total = current + amount;
        if (total >= maxDamage)
        {
            stack.SetCount(stack.GetCount() - 1);
            return true;
        }
        stack.Set<object>(DataComponents.DAMAGE, total);
        return false;
    }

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
