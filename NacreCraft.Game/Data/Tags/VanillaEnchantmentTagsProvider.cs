using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//VanillaEnchantmentTagsProvider generates vanilla Enchantment tags, maps to net.minecraft.data.tags.VanillaEnchantmentTagsProvider
public sealed class VanillaEnchantmentTagsProvider : EnchantmentTagsProvider
{
    public VanillaEnchantmentTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, lookupProvider)
    {
    }

    protected override void AddTags(HolderLookupProvider registries)
    {
        TooltipOrder(registries, CreateKey("binding_curse"), CreateKey("vanishing_curse"), CreateKey("riptide"), CreateKey("channeling"), CreateKey("wind_burst"), CreateKey("frost_walker"), CreateKey("lunge"), CreateKey("sharpness"), CreateKey("smite"), CreateKey("bane_of_arthropods"), CreateKey("impaling"), CreateKey("power"), CreateKey("density"), CreateKey("breach"), CreateKey("piercing"), CreateKey("sweeping_edge"), CreateKey("multishot"), CreateKey("fire_aspect"), CreateKey("flame"), CreateKey("knockback"), CreateKey("punch"), CreateKey("protection"), CreateKey("blast_protection"), CreateKey("fire_protection"), CreateKey("projectile_protection"), CreateKey("feather_falling"), CreateKey("fortune"), CreateKey("looting"), CreateKey("silk_touch"), CreateKey("luck_of_the_sea"), CreateKey("efficiency"), CreateKey("quick_charge"), CreateKey("lure"), CreateKey("respiration"), CreateKey("aqua_affinity"), CreateKey("soul_speed"), CreateKey("swift_sneak"), CreateKey("depth_strider"), CreateKey("thorns"), CreateKey("loyalty"), CreateKey("unbreaking"), CreateKey("infinity"), CreateKey("mending"));
        Tag(CreateTag("armor_exclusive")).Add(CreateKey("protection"), CreateKey("blast_protection"), CreateKey("fire_protection"), CreateKey("projectile_protection"));
        Tag(CreateTag("boots_exclusive")).Add(CreateKey("frost_walker"), CreateKey("depth_strider"));
        Tag(CreateTag("bow_exclusive")).Add(CreateKey("infinity"), CreateKey("mending"));
        Tag(CreateTag("crossbow_exclusive")).Add(CreateKey("multishot"), CreateKey("piercing"));
        Tag(CreateTag("damage_exclusive")).Add(CreateKey("sharpness"), CreateKey("smite"), CreateKey("bane_of_arthropods"), CreateKey("impaling"), CreateKey("density"), CreateKey("breach"));
        Tag(CreateTag("mining_exclusive")).Add(CreateKey("fortune"), CreateKey("silk_touch"));
        Tag(CreateTag("riptide_exclusive")).Add(CreateKey("loyalty"), CreateKey("channeling"));
        Tag(CreateTag("treasure")).Add(CreateKey("binding_curse"), CreateKey("vanishing_curse"), CreateKey("swift_sneak"), CreateKey("soul_speed"), CreateKey("frost_walker"), CreateKey("mending"), CreateKey("wind_burst"));
        Tag(CreateTag("non_treasure")).Add(CreateKey("protection"), CreateKey("fire_protection"), CreateKey("feather_falling"), CreateKey("blast_protection"), CreateKey("projectile_protection"), CreateKey("respiration"), CreateKey("aqua_affinity"), CreateKey("thorns"), CreateKey("depth_strider"), CreateKey("sharpness"), CreateKey("smite"), CreateKey("bane_of_arthropods"), CreateKey("knockback"), CreateKey("fire_aspect"), CreateKey("looting"), CreateKey("sweeping_edge"), CreateKey("efficiency"), CreateKey("silk_touch"), CreateKey("unbreaking"), CreateKey("fortune"), CreateKey("power"), CreateKey("punch"), CreateKey("flame"), CreateKey("infinity"), CreateKey("luck_of_the_sea"), CreateKey("lure"), CreateKey("loyalty"), CreateKey("impaling"), CreateKey("riptide"), CreateKey("channeling"), CreateKey("multishot"), CreateKey("quick_charge"), CreateKey("piercing"), CreateKey("density"), CreateKey("breach"), CreateKey("lunge"));
        Tag(CreateTag("double_trade_price")).AddTag(CreateTag("treasure"));
        Tag(CreateTag("in_enchanting_table")).AddTag(CreateTag("non_treasure"));
        Tag(CreateTag("on_mob_spawn_equipment")).AddTag(CreateTag("non_treasure"));
        Tag(CreateTag("on_traded_equipment")).AddTag(CreateTag("non_treasure"));
        Tag(CreateTag("on_random_loot")).AddTag(CreateTag("non_treasure")).Add(CreateKey("binding_curse"), CreateKey("vanishing_curse"), CreateKey("frost_walker"), CreateKey("mending"));
        Tag(CreateTag("tradeable")).AddTag(CreateTag("non_treasure")).Add(CreateKey("binding_curse"), CreateKey("vanishing_curse"), CreateKey("frost_walker"), CreateKey("mending"));
        Tag(CreateTag("curse")).Add(CreateKey("binding_curse"), CreateKey("vanishing_curse"));
        Tag(CreateTag("smelts_loot")).Add(CreateKey("fire_aspect"));
        Tag(CreateTag("prevents_bee_spawns_when_mining")).Add(CreateKey("silk_touch"));
        Tag(CreateTag("prevents_decorated_pot_shattering")).Add(CreateKey("silk_touch"));
        Tag(CreateTag("prevents_ice_melting")).Add(CreateKey("silk_touch"));
        Tag(CreateTag("prevents_infested_spawns")).Add(CreateKey("silk_touch"));
    }
}
