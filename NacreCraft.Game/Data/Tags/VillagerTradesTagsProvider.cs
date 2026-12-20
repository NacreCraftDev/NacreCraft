using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Game.World.Items;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//VillagerTradesTagsProvider generates the vanilla villager trade tags, maps to net.minecraft.data.tags.VillagerTradesTagsProvider
public sealed class VillagerTradesTagsProvider : TagsProvider<VillagerTrade>
{
    public VillagerTradesTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.VILLAGER_TRADE, lookupProvider)
    {
    }

    private IEnumerable<ResourceKey<VillagerTrade>> ColorTradeKeys(string prefix, string suffix)
        => DyeColor.Values.Select(color => CreateKey(prefix + color.Name + suffix));

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("farmer_level_1")).Add(CreateKey("farmer/1/wheat_emerald"), CreateKey("farmer/1/potato_emerald"), CreateKey("farmer/1/carrot_emerald"), CreateKey("farmer/1/beetroot_emerald"), CreateKey("farmer/1/emerald_bread"));
        Tag(CreateTag("farmer_level_2")).Add(CreateKey("farmer/2/pumpkin_emerald"), CreateKey("farmer/2/emerald_pumpkin_pie"), CreateKey("farmer/2/emerald_apple"));
        Tag(CreateTag("farmer_level_3")).Add(CreateKey("farmer/3/emerald_cookie"), CreateKey("farmer/3/melon_emerald"));
        Tag(CreateTag("farmer_level_4")).Add(CreateKey("farmer/4/emerald_cake"), CreateKey("farmer/4/emerald_suspicious_stew"));
        Tag(CreateTag("farmer_level_5")).Add(CreateKey("farmer/5/emerald_golden_carrot"), CreateKey("farmer/5/emerald_glistening_melon_slice"));
        Tag(CreateTag("fisherman_level_1")).Add(CreateKey("fisherman/1/string_emerald"), CreateKey("fisherman/1/coal_emerald"), CreateKey("fisherman/1/raw_cod_and_emerald_cooked_cod"), CreateKey("fisherman/1/emerald_cod_bucket"));
        Tag(CreateTag("fisherman_level_2")).Add(CreateKey("fisherman/2/cod_emerald"), CreateKey("fisherman/2/salmon_and_emerald_cooked_salmon"), CreateKey("fisherman/2/emerald_campfire"));
        Tag(CreateTag("fisherman_level_3")).Add(CreateKey("fisherman/3/salmon_emerald"), CreateKey("fisherman/3/emerald_enchanted_fishing_rod"));
        Tag(CreateTag("fisherman_level_4")).Add(CreateKey("fisherman/4/tropical_fish_emerald"));
        Tag(CreateTag("fisherman_level_5")).Add(CreateKey("fisherman/5/pufferfish_emerald"), CreateKey("fisherman/5/oak_boat_emerald"), CreateKey("fisherman/5/spruce_boat_emerald"), CreateKey("fisherman/5/jungle_boat_emerald"), CreateKey("fisherman/5/acacia_boat_emerald"), CreateKey("fisherman/5/dark_oak_boat_emerald"));
        Tag(CreateTag("shepherd_level_1")).Add(CreateKey("shepherd/1/white_wool_emerald"), CreateKey("shepherd/1/brown_wool_emerald"), CreateKey("shepherd/1/gray_wool_emerald"), CreateKey("shepherd/1/black_wool_emerald"), CreateKey("shepherd/1/emerald_shears"));
        Tag(CreateTag("shepherd_level_2")).Add(CreateKey("shepherd/2/white_dye_emerald"), CreateKey("shepherd/2/gray_dye_emerald"), CreateKey("shepherd/2/black_dye_emerald"), CreateKey("shepherd/2/light_blue_dye_emerald"), CreateKey("shepherd/2/lime_dye_emerald")).AddAll(ColorTradeKeys("shepherd/2/emerald_", "_wool")).AddAll(ColorTradeKeys("shepherd/2/emerald_", "_carpet"));
        Tag(CreateTag("shepherd_level_3")).Add(CreateKey("shepherd/3/yellow_dye_emerald"), CreateKey("shepherd/3/light_gray_dye_emerald"), CreateKey("shepherd/3/orange_dye_emerald"), CreateKey("shepherd/3/red_dye_emerald"), CreateKey("shepherd/3/pink_dye_emerald")).AddAll(ColorTradeKeys("shepherd/3/emerald_", "_bed"));
        Tag(CreateTag("shepherd_level_4")).Add(CreateKey("shepherd/4/brown_dye_emerald"), CreateKey("shepherd/4/purple_dye_emerald"), CreateKey("shepherd/4/blue_dye_emerald"), CreateKey("shepherd/4/green_dye_emerald"), CreateKey("shepherd/4/magenta_dye_emerald"), CreateKey("shepherd/4/cyan_dye_emerald")).AddAll(ColorTradeKeys("shepherd/4/emerald_", "_banner"));
        Tag(CreateTag("shepherd_level_5")).Add(CreateKey("shepherd/5/emerald_painting"));
        Tag(CreateTag("fletcher_level_1")).Add(CreateKey("fletcher/1/stick_emerald"), CreateKey("fletcher/1/emerald_arrow"), CreateKey("fletcher/1/gravel_and_emerald_flint"));
        Tag(CreateTag("fletcher_level_2")).Add(CreateKey("fletcher/2/flint_emerald"), CreateKey("fletcher/2/emerald_bow"));
        Tag(CreateTag("fletcher_level_3")).Add(CreateKey("fletcher/3/string_emerald"), CreateKey("fletcher/3/emerald_crossbow"));
        Tag(CreateTag("fletcher_level_4")).Add(CreateKey("fletcher/4/feather_emerald"), CreateKey("fletcher/4/emerald_enchanted_bow"));
        Tag(CreateTag("fletcher_level_5")).Add(CreateKey("fletcher/5/tripwire_hook_emerald"), CreateKey("fletcher/5/emerald_enchanted_crossbow"), CreateKey("fletcher/5/arrow_and_emerald_tipped_arrow"));
        Tag(CreateTag("librarian_level_1")).Add(CreateKey("librarian/1/paper_emerald"), CreateKey("librarian/1/emerald_and_book_enchanted_book"), CreateKey("librarian/1/emerald_bookshelf"));
        Tag(CreateTag("librarian_level_2")).Add(CreateKey("librarian/2/book_emerald"), CreateKey("librarian/2/emerald_and_book_enchanted_book"), CreateKey("librarian/2/emerald_lantern"));
        Tag(CreateTag("librarian_level_3")).Add(CreateKey("librarian/3/ink_sac_emerald"), CreateKey("librarian/3/emerald_and_book_enchanted_book"), CreateKey("librarian/3/emerald_glass"));
        Tag(CreateTag("librarian_level_4")).Add(CreateKey("librarian/4/writable_book_emerald"), CreateKey("librarian/4/emerald_book_and_enchanted_book"), CreateKey("librarian/4/emerald_clock"), CreateKey("librarian/4/emerald_compass"));
        Tag(CreateTag("librarian_level_5")).Add(CreateKey("librarian/5/emerald_yellow_candle"), CreateKey("librarian/5/emerald_red_candle"));
        Tag(CreateTag("cartographer_level_1")).Add(CreateKey("cartographer/1/paper_emerald"), CreateKey("cartographer/1/emerald_map"));
        Tag(CreateTag("cartographer_level_2")).Add(CreateKey("cartographer/2/glass_pane_emerald"), CreateKey("cartographer/2/emerald_and_compass_village_taiga_map"), CreateKey("cartographer/2/emerald_and_compass_explorer_swamp_map"), CreateKey("cartographer/2/emerald_and_compass_village_snowy_map"), CreateKey("cartographer/2/emerald_and_compass_village_savanna_map"), CreateKey("cartographer/2/emerald_and_compass_village_plains_map"), CreateKey("cartographer/2/emerald_and_compass_explorer_jungle_map"), CreateKey("cartographer/2/emerald_and_compass_village_desert_map"));
        Tag(CreateTag("cartographer_level_3")).Add(CreateKey("cartographer/3/compass_emerald"), CreateKey("cartographer/3/emerald_and_compass_ocean_explorer_map"), CreateKey("cartographer/3/emerald_and_compass_trial_chamber_map"));
        Tag(CreateTag("cartographer_level_4")).Add(CreateKey("cartographer/4/emerald_item_frame"), CreateKey("cartographer/4/emerald_white_banner"), CreateKey("cartographer/4/emerald_orange_banner"), CreateKey("cartographer/4/emerald_magenta_banner"), CreateKey("cartographer/4/emerald_blue_banner"), CreateKey("cartographer/4/emerald_light_blue_banner"), CreateKey("cartographer/4/emerald_yellow_banner"), CreateKey("cartographer/4/emerald_lime_banner"), CreateKey("cartographer/4/emerald_pink_banner"), CreateKey("cartographer/4/emerald_gray_banner"), CreateKey("cartographer/4/emerald_cyan_banner"), CreateKey("cartographer/4/emerald_purple_banner"), CreateKey("cartographer/4/emerald_brown_banner"), CreateKey("cartographer/4/emerald_green_banner"), CreateKey("cartographer/4/emerald_red_banner"), CreateKey("cartographer/4/emerald_black_banner"));
        Tag(CreateTag("cartographer_level_5")).Add(CreateKey("cartographer/5/emerald_globe_banner_pattern"), CreateKey("cartographer/5/emerald_and_compass_woodland_mansion_map"));
        Tag(CreateTag("cleric_level_1")).Add(CreateKey("cleric/1/rotten_flesh_emerald"), CreateKey("cleric/1/emerald_redstone"));
        Tag(CreateTag("cleric_level_2")).Add(CreateKey("cleric/2/gold_ingot_emerald"), CreateKey("cleric/2/emerald_lapis_lazuli"));
        Tag(CreateTag("cleric_level_3")).Add(CreateKey("cleric/3/rabbit_foot_emerald"), CreateKey("cleric/3/emerald_glowstone"));
        Tag(CreateTag("cleric_level_4")).Add(CreateKey("cleric/4/turtle_scute_emerald"), CreateKey("cleric/4/glass_bottle_emerald"), CreateKey("cleric/4/emerald_ender_pearl"));
        Tag(CreateTag("cleric_level_5")).Add(CreateKey("cleric/5/nether_wart_emerald"), CreateKey("cleric/5/emerald_experience_bottle"));
        Tag(CreateTag("common_smith_level_1")).Add(CreateKey("smith/1/coal_emerald"));
        Tag(CreateTag("common_smith_level_2")).Add(CreateKey("smith/2/iron_ingot_emerald"), CreateKey("smith/2/emerald_bell"));
        Tag(CreateTag("common_smith_level_3"));
        Tag(CreateTag("common_smith_level_4"));
        Tag(CreateTag("common_smith_level_5"));
        Tag(CreateTag("armorer_level_1")).AddTag(CreateTag("common_smith_level_1")).Add(CreateKey("armorer/1/emerald_iron_leggings"), CreateKey("armorer/1/emerald_iron_boots"), CreateKey("armorer/1/emerald_iron_helmet"), CreateKey("armorer/1/emerald_iron_chestplate"));
        Tag(CreateTag("armorer_level_2")).AddTag(CreateTag("common_smith_level_2")).Add(CreateKey("armorer/2/emerald_chainmail_boots"), CreateKey("armorer/2/emerald_chainmail_leggings"));
        Tag(CreateTag("armorer_level_3")).AddTag(CreateTag("common_smith_level_3")).Add(CreateKey("armorer/3/lava_bucket_emerald"), CreateKey("armorer/3/emerald_chainmail_helmet"), CreateKey("armorer/3/emerald_chainmail_chestplate"), CreateKey("armorer/3/emerald_shield"), CreateKey("armorer/3/diamond_emerald"));
        Tag(CreateTag("armorer_level_4")).AddTag(CreateTag("common_smith_level_4")).Add(CreateKey("armorer/4/emerald_enchanted_diamond_leggings"), CreateKey("armorer/4/emerald_enchanted_diamond_boots"));
        Tag(CreateTag("armorer_level_5")).AddTag(CreateTag("common_smith_level_5")).Add(CreateKey("armorer/5/emerald_enchanted_diamond_helmet"), CreateKey("armorer/5/emerald_enchanted_diamond_chestplate"));
        Tag(CreateTag("weaponsmith_level_1")).AddTag(CreateTag("common_smith_level_1")).Add(CreateKey("weaponsmith/1/emerald_iron_axe"), CreateKey("weaponsmith/1/emerald_enchanted_iron_sword"));
        Tag(CreateTag("weaponsmith_level_2")).AddTag(CreateTag("common_smith_level_2"));
        Tag(CreateTag("weaponsmith_level_3")).AddTag(CreateTag("common_smith_level_3")).Add(CreateKey("weaponsmith/3/flint_emerald"));
        Tag(CreateTag("weaponsmith_level_4")).AddTag(CreateTag("common_smith_level_4")).Add(CreateKey("weaponsmith/4/emerald_enchanted_diamond_axe"), CreateKey("weaponsmith/4/diamond_emerald"));
        Tag(CreateTag("weaponsmith_level_5")).AddTag(CreateTag("common_smith_level_5")).Add(CreateKey("weaponsmith/5/emerald_enchanted_diamond_sword"));
        Tag(CreateTag("toolsmith_level_1")).AddTag(CreateTag("common_smith_level_1")).Add(CreateKey("toolsmith/1/emerald_stone_axe"), CreateKey("toolsmith/1/emerald_stone_shovel"), CreateKey("toolsmith/1/emerald_stone_pickaxe"), CreateKey("toolsmith/1/emerald_stone_hoe"));
        Tag(CreateTag("toolsmith_level_2")).AddTag(CreateTag("common_smith_level_2"));
        Tag(CreateTag("toolsmith_level_3")).AddTag(CreateTag("common_smith_level_3")).Add(CreateKey("toolsmith/3/flint_emerald"), CreateKey("toolsmith/3/emerald_enchanted_iron_axe"), CreateKey("toolsmith/3/emerald_enchanted_iron_shovel"), CreateKey("toolsmith/3/emerald_enchanted_iron_pickaxe"), CreateKey("toolsmith/3/emerald_diamond_hoe"));
        Tag(CreateTag("toolsmith_level_4")).AddTag(CreateTag("common_smith_level_4")).Add(CreateKey("toolsmith/4/emerald_enchanted_diamond_axe"), CreateKey("toolsmith/4/emerald_enchanted_diamond_shovel"), CreateKey("toolsmith/4/diamond_emerald"));
        Tag(CreateTag("toolsmith_level_5")).AddTag(CreateTag("common_smith_level_5")).Add(CreateKey("toolsmith/5/emerald_enchanted_diamond_pickaxe"));
        Tag(CreateTag("butcher_level_1")).Add(CreateKey("butcher/1/chicken_emerald"), CreateKey("butcher/1/porkchop_emerald"), CreateKey("butcher/1/rabbit_emerald"), CreateKey("butcher/1/emerald_rabbit_stew"));
        Tag(CreateTag("butcher_level_2")).Add(CreateKey("butcher/2/coal_emerald"), CreateKey("butcher/2/emerald_cooked_porkchop"), CreateKey("butcher/2/emerald_cooked_chicken"));
        Tag(CreateTag("butcher_level_3")).Add(CreateKey("butcher/3/mutton_emerald"), CreateKey("butcher/3/beef_emerald"));
        Tag(CreateTag("butcher_level_4")).Add(CreateKey("butcher/4/dried_kelp_block_emerald"));
        Tag(CreateTag("butcher_level_5")).Add(CreateKey("butcher/5/sweet_berries_emerald"));
        Tag(CreateTag("leatherworker_level_1")).Add(CreateKey("leatherworker/1/leather_emerald"), CreateKey("leatherworker/1/emerald_dyed_leather_leggings"), CreateKey("leatherworker/1/emerald_dyed_leather_chestplate"));
        Tag(CreateTag("leatherworker_level_2")).Add(CreateKey("leatherworker/2/flint_emerald"), CreateKey("leatherworker/2/emerald_dyed_leather_helmet"), CreateKey("leatherworker/2/emerald_dyed_leather_boots"));
        Tag(CreateTag("leatherworker_level_3")).Add(CreateKey("leatherworker/3/rabbit_hide_emerald"), CreateKey("leatherworker/3/emerald_dyed_leather_chestplate"));
        Tag(CreateTag("leatherworker_level_4")).Add(CreateKey("leatherworker/4/turtle_scute_emerald"), CreateKey("leatherworker/4/emerald_dyed_leather_horse_armor"));
        Tag(CreateTag("leatherworker_level_5")).Add(CreateKey("leatherworker/5/emerald_saddle"), CreateKey("leatherworker/5/emerald_dyed_leather_helmet"));
        Tag(CreateTag("mason_level_1")).Add(CreateKey("mason/1/clay_ball_emerald"), CreateKey("mason/1/emerald_brick"));
        Tag(CreateTag("mason_level_2")).Add(CreateKey("mason/2/stone_emerald"), CreateKey("mason/2/emerald_chiseled_stone_bricks"));
        Tag(CreateTag("mason_level_3")).Add(CreateKey("mason/3/granite_emerald"), CreateKey("mason/3/andesite_emerald"), CreateKey("mason/3/diorite_emerald"), CreateKey("mason/3/emerald_dripstone_block"), CreateKey("mason/3/emerald_polished_andesite"), CreateKey("mason/3/emerald_polished_diorite"), CreateKey("mason/3/emerald_polished_granite"));
        Tag(CreateTag("mason_level_4")).Add(CreateKey("mason/4/quartz_emerald")).AddAll(ColorTradeKeys("mason/4/emerald_", "_terracotta")).AddAll(ColorTradeKeys("mason/4/emerald_", "_glazed_terracotta"));
        Tag(CreateTag("mason_level_5")).Add(CreateKey("mason/5/emerald_quartz_pillar"), CreateKey("mason/5/emerald_quartz_block"));
        Tag(CreateTag("wandering_trader_buying")).Add(CreateKey("wandering_trader/water_bottle_emerald"), CreateKey("wandering_trader/water_bucket_emerald"), CreateKey("wandering_trader/milk_bucket_emerald"), CreateKey("wandering_trader/fermented_spider_eye_emerald"), CreateKey("wandering_trader/baked_potato_emerald"), CreateKey("wandering_trader/hay_block_emerald"));
        Tag(CreateTag("wandering_trader_uncommon")).Add(CreateKey("wandering_trader/emerald_packed_ice"), CreateKey("wandering_trader/emerald_blue_ice"), CreateKey("wandering_trader/emerald_gunpowder"), CreateKey("wandering_trader/emerald_podzol"), CreateKey("wandering_trader/emerald_acacia_log"), CreateKey("wandering_trader/emerald_birch_log"), CreateKey("wandering_trader/emerald_dark_oak_log"), CreateKey("wandering_trader/emerald_jungle_log"), CreateKey("wandering_trader/emerald_oak_log"), CreateKey("wandering_trader/emerald_spruce_log"), CreateKey("wandering_trader/emerald_cherry_log"), CreateKey("wandering_trader/emerald_mangrove_log"), CreateKey("wandering_trader/emerald_pale_oak_log"), CreateKey("wandering_trader/emerald_enchanted_iron_pickaxe"), CreateKey("wandering_trader/emerald_long_invisibility_potion"));
        Tag(CreateTag("wandering_trader_common")).AddAll(ColorTradeKeys("wandering_trader/emerald_", "_dye")).Add(CreateKey("wandering_trader/emerald_fish_bucket"), CreateKey("wandering_trader/emerald_pufferfish_bucket"), CreateKey("wandering_trader/emerald_sea_pickle"), CreateKey("wandering_trader/emerald_slime_ball"), CreateKey("wandering_trader/emerald_glowstone"), CreateKey("wandering_trader/emerald_nautilus_shell"), CreateKey("wandering_trader/emerald_fern"), CreateKey("wandering_trader/emerald_sugar_cane"), CreateKey("wandering_trader/emerald_pumpkin"), CreateKey("wandering_trader/emerald_kelp"), CreateKey("wandering_trader/emerald_cactus"), CreateKey("wandering_trader/emerald_dandelion"), CreateKey("wandering_trader/emerald_poppy"), CreateKey("wandering_trader/emerald_blue_orchid"), CreateKey("wandering_trader/emerald_allium"), CreateKey("wandering_trader/emerald_azure_bluet"), CreateKey("wandering_trader/emerald_red_tulip"), CreateKey("wandering_trader/emerald_orange_tulip"), CreateKey("wandering_trader/emerald_white_tulip"), CreateKey("wandering_trader/emerald_pink_tulip"), CreateKey("wandering_trader/emerald_oxeye_daisy"), CreateKey("wandering_trader/emerald_cornflower"), CreateKey("wandering_trader/emerald_lily_of_the_valley"), CreateKey("wandering_trader/emerald_open_eyeblossom"), CreateKey("wandering_trader/emerald_wheat_seeds"), CreateKey("wandering_trader/emerald_beetroot_seeds"), CreateKey("wandering_trader/emerald_pumpkin_seeds"), CreateKey("wandering_trader/emerald_melon_seeds"), CreateKey("wandering_trader/emerald_acacia_sapling"), CreateKey("wandering_trader/emerald_birch_sapling"), CreateKey("wandering_trader/emerald_dark_oak_sapling"), CreateKey("wandering_trader/emerald_jungle_sapling"), CreateKey("wandering_trader/emerald_oak_sapling"), CreateKey("wandering_trader/emerald_spruce_sapling"), CreateKey("wandering_trader/emerald_cherry_sapling"), CreateKey("wandering_trader/emerald_pale_oak_sapling"), CreateKey("wandering_trader/emerald_mangrove_propagule"), CreateKey("wandering_trader/emerald_brain_coral_block"), CreateKey("wandering_trader/emerald_bubble_coral_block"), CreateKey("wandering_trader/emerald_fire_coral_block"), CreateKey("wandering_trader/emerald_horn_coral_block"), CreateKey("wandering_trader/emerald_tube_coral_block"), CreateKey("wandering_trader/emerald_vine"), CreateKey("wandering_trader/emerald_pale_hanging_moss"), CreateKey("wandering_trader/emerald_brown_mushroom"), CreateKey("wandering_trader/emerald_red_mushroom"), CreateKey("wandering_trader/emerald_lily_pad"), CreateKey("wandering_trader/emerald_small_dripleaf"), CreateKey("wandering_trader/emerald_sand"), CreateKey("wandering_trader/emerald_red_sand"), CreateKey("wandering_trader/emerald_pointed_dripstone"), CreateKey("wandering_trader/emerald_sulfur_spike"), CreateKey("wandering_trader/emerald_rooted_dirt"), CreateKey("wandering_trader/emerald_moss_block"), CreateKey("wandering_trader/emerald_pale_moss_block"), CreateKey("wandering_trader/emerald_wildflowers"), CreateKey("wandering_trader/emerald_dry_tall_grass"), CreateKey("wandering_trader/emerald_firefly_bush"), CreateKey("wandering_trader/emerald_golden_dandelion"), CreateKey("wandering_trader/emerald_name_tag"));
    }
}
