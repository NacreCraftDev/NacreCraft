using NacreCraft.Game.Data;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//EnchantmentTagsProvider base for enchantment tag providers, maps to vanilla net.minecraft.data.tags.EnchantmentTagsProvider
public abstract class EnchantmentTagsProvider : TagsProvider<Enchantment>
{
    protected EnchantmentTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.ENCHANTMENT, lookupProvider)
    {
    }

    //TooltipOrder writes the tooltip order tag and validates that every registered enchantment is listed, maps to vanilla tooltipOrder
    protected void TooltipOrder(HolderLookupProvider registries, params ResourceKey<Enchantment>[] order)
    {
        Tag(CreateTag("tooltip_order")).Add(order);
        var listed = new HashSet<ResourceKey<Enchantment>>(order);
        var registry = registries.LookupOrThrow(Registries.ENCHANTMENT);
        var unlisted = registry.EntrySet
            .Where(entry => !listed.Contains(entry.Key))
            .Select(entry => entry.Key.Identifier.ToString())
            .ToList();
        if (unlisted.Count > 0)
            throw new InvalidOperationException("Not all enchantments were registered for tooltip ordering. Missing: " + string.Join(", ", unlisted));
    }
}
