using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Level.Block;

//SuspiciousEffectHolder behavior contract, maps to vanilla net.minecraft.world.level.block.SuspiciousEffectHolder
//Blocks and items that carry suspicious stew effects implement this, such as flowers and suspicious stew
public interface SuspiciousEffectHolder
{
    //GetSuspiciousEffects the stew effects granted, maps to vanilla getSuspiciousEffects
    SuspiciousStewEffects GetSuspiciousEffects();

    //GetAllEffectHolders collects every registered item or its block that implements this contract, maps to vanilla getAllEffectHolders
    static IReadOnlyList<SuspiciousEffectHolder> GetAllEffectHolders()
    {
        var result = new List<SuspiciousEffectHolder>();
        foreach (var id in BuiltInRegistries.ITEM.KeySet)
        {
            var item = BuiltInRegistries.ITEM.GetValue(id);
            if (item is null) continue;
            if (TryGet(new ItemLike(item)) is { } holder) result.Add(holder);
        }
        return result;
    }

    //TryGet resolves the suspicious effect holder behind an item or block item, maps to vanilla tryGet
    static SuspiciousEffectHolder? TryGet(ItemLike item)
    {
        var asItem = item.AsItem();
        if (asItem is BlockItem blockItem && blockItem.PlacedBlock is SuspiciousEffectHolder blockHolder)
            return blockHolder;
        return asItem as SuspiciousEffectHolder;
    }
}
