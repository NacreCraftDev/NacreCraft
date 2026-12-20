using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//TradeRebalanceEnchantmentTagsProvider generates vanilla Enchantment tags, maps to net.minecraft.data.tags.TradeRebalanceEnchantmentTagsProvider
public sealed class TradeRebalanceEnchantmentTagsProvider : TagsProvider<Enchantment>
{
    public TradeRebalanceEnchantmentTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.ENCHANTMENT, lookupProvider)
    {
    }

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("trades_desert_common")).Add(CreateKey("fire_protection"), CreateKey("thorns"), CreateKey("infinity"));
        Tag(CreateTag("trades_jungle_common")).Add(CreateKey("feather_falling"), CreateKey("projectile_protection"), CreateKey("power"));
        Tag(CreateTag("trades_plains_common")).Add(CreateKey("punch"), CreateKey("smite"), CreateKey("bane_of_arthropods"));
        Tag(CreateTag("trades_savanna_common")).Add(CreateKey("knockback"), CreateKey("binding_curse"), CreateKey("sweeping_edge"));
        Tag(CreateTag("trades_snow_common")).Add(CreateKey("aqua_affinity"), CreateKey("looting"), CreateKey("frost_walker"));
        Tag(CreateTag("trades_swamp_common")).Add(CreateKey("depth_strider"), CreateKey("respiration"), CreateKey("vanishing_curse"));
        Tag(CreateTag("trades_taiga_common")).Add(CreateKey("blast_protection"), CreateKey("fire_aspect"), CreateKey("flame"));
    }
}
