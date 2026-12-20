using NacreCraft.Game.Data;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//BiomeTagsProvider generates the vanilla biome tags, maps to net.minecraft.data.tags.BiomeTagsProvider
public sealed class BiomeTagsProvider : TagsProvider<Biome>
{
    public BiomeTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.BIOME, lookupProvider)
    {
    }

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("is_deep_ocean")).Add(CreateKey("deep_frozen_ocean")).Add(CreateKey("deep_cold_ocean")).Add(CreateKey("deep_ocean")).Add(CreateKey("deep_lukewarm_ocean"));
        Tag(CreateTag("is_ocean")).AddTag(CreateTag("is_deep_ocean")).Add(CreateKey("frozen_ocean")).Add(CreateKey("ocean")).Add(CreateKey("cold_ocean")).Add(CreateKey("lukewarm_ocean")).Add(CreateKey("warm_ocean"));
        Tag(CreateTag("is_beach")).Add(CreateKey("beach")).Add(CreateKey("snowy_beach"));
        Tag(CreateTag("is_river")).Add(CreateKey("river")).Add(CreateKey("frozen_river"));
        Tag(CreateTag("is_mountain")).Add(CreateKey("meadow")).Add(CreateKey("frozen_peaks")).Add(CreateKey("jagged_peaks")).Add(CreateKey("stony_peaks")).Add(CreateKey("snowy_slopes")).Add(CreateKey("cherry_grove"));
        Tag(CreateTag("is_badlands")).Add(CreateKey("badlands")).Add(CreateKey("eroded_badlands")).Add(CreateKey("wooded_badlands"));
        Tag(CreateTag("is_hill")).Add(CreateKey("windswept_hills")).Add(CreateKey("windswept_forest")).Add(CreateKey("windswept_gravelly_hills"));
        Tag(CreateTag("is_taiga")).Add(CreateKey("taiga")).Add(CreateKey("snowy_taiga")).Add(CreateKey("old_growth_pine_taiga")).Add(CreateKey("old_growth_spruce_taiga"));
        Tag(CreateTag("is_jungle")).Add(CreateKey("bamboo_jungle")).Add(CreateKey("jungle")).Add(CreateKey("sparse_jungle"));
        Tag(CreateTag("is_forest")).Add(CreateKey("forest")).Add(CreateKey("flower_forest")).Add(CreateKey("birch_forest")).Add(CreateKey("old_growth_birch_forest")).Add(CreateKey("dark_forest")).Add(CreateKey("pale_garden")).Add(CreateKey("grove"));
        Tag(CreateTag("is_savanna")).Add(CreateKey("savanna")).Add(CreateKey("savanna_plateau")).Add(CreateKey("windswept_savanna"));
        Tag(CreateTag("is_nether")).AddAll(MultiNoisePreset.Nether.BiomeKeys);
        var overworldBiomes = MultiNoisePreset.Overworld.BiomeKeys;
        Tag(CreateTag("is_overworld")).AddAll(overworldBiomes);
        Tag(CreateTag("is_end")).Add(CreateKey("the_end")).Add(CreateKey("end_highlands")).Add(CreateKey("end_midlands")).Add(CreateKey("small_end_islands")).Add(CreateKey("end_barrens"));
        Tag(CreateTag("has_buried_treasure")).AddTag(CreateTag("is_beach"));
        Tag(CreateTag("has_desert_pyramid")).Add(CreateKey("desert"));
        Tag(CreateTag("has_igloo")).Add(CreateKey("snowy_taiga")).Add(CreateKey("snowy_plains")).Add(CreateKey("snowy_slopes"));
        Tag(CreateTag("has_jungle_temple")).Add(CreateKey("bamboo_jungle")).Add(CreateKey("jungle"));
        Tag(CreateTag("has_mineshaft")).AddTag(CreateTag("is_ocean")).AddTag(CreateTag("is_river")).AddTag(CreateTag("is_beach")).AddTag(CreateTag("is_mountain")).AddTag(CreateTag("is_hill")).AddTag(CreateTag("is_taiga")).AddTag(CreateTag("is_jungle")).AddTag(CreateTag("is_forest")).Add(CreateKey("stony_shore")).Add(CreateKey("mushroom_fields")).Add(CreateKey("ice_spikes")).Add(CreateKey("windswept_savanna")).Add(CreateKey("desert")).Add(CreateKey("savanna")).Add(CreateKey("snowy_plains")).Add(CreateKey("plains")).Add(CreateKey("sunflower_plains")).Add(CreateKey("swamp")).Add(CreateKey("mangrove_swamp")).Add(CreateKey("savanna_plateau")).Add(CreateKey("dripstone_caves")).Add(CreateKey("lush_caves")).Add(CreateKey("sulfur_caves"));
        Tag(CreateTag("has_mineshaft_mesa")).AddTag(CreateTag("is_badlands"));
        Tag(CreateTag("mineshaft_blocking")).Add(CreateKey("deep_dark"));
        Tag(CreateTag("has_ocean_monument")).AddTag(CreateTag("is_deep_ocean"));
        Tag(CreateTag("required_ocean_monument_surrounding")).AddTag(CreateTag("is_ocean")).AddTag(CreateTag("is_river"));
        Tag(CreateTag("has_ocean_ruin_cold")).Add(CreateKey("frozen_ocean")).Add(CreateKey("cold_ocean")).Add(CreateKey("ocean")).Add(CreateKey("deep_frozen_ocean")).Add(CreateKey("deep_cold_ocean")).Add(CreateKey("deep_ocean"));
        Tag(CreateTag("has_ocean_ruin_warm")).Add(CreateKey("lukewarm_ocean")).Add(CreateKey("warm_ocean")).Add(CreateKey("deep_lukewarm_ocean"));
        Tag(CreateTag("has_pillager_outpost")).Add(CreateKey("desert")).Add(CreateKey("plains")).Add(CreateKey("savanna")).Add(CreateKey("snowy_plains")).Add(CreateKey("taiga")).AddTag(CreateTag("is_mountain")).Add(CreateKey("grove"));
        Tag(CreateTag("has_ruined_portal_desert")).Add(CreateKey("desert"));
        Tag(CreateTag("has_ruined_portal_jungle")).AddTag(CreateTag("is_jungle"));
        Tag(CreateTag("has_ruined_portal_ocean")).AddTag(CreateTag("is_ocean"));
        Tag(CreateTag("has_ruined_portal_swamp")).Add(CreateKey("swamp")).Add(CreateKey("mangrove_swamp"));
        Tag(CreateTag("has_ruined_portal_mountain")).AddTag(CreateTag("is_badlands")).AddTag(CreateTag("is_hill")).Add(CreateKey("savanna_plateau")).Add(CreateKey("windswept_savanna")).Add(CreateKey("stony_shore")).AddTag(CreateTag("is_mountain"));
        Tag(CreateTag("has_ruined_portal_standard")).AddTag(CreateTag("is_beach")).AddTag(CreateTag("is_river")).AddTag(CreateTag("is_taiga")).AddTag(CreateTag("is_forest")).Add(CreateKey("mushroom_fields")).Add(CreateKey("ice_spikes")).Add(CreateKey("dripstone_caves")).Add(CreateKey("lush_caves")).Add(CreateKey("sulfur_caves")).Add(CreateKey("savanna")).Add(CreateKey("snowy_plains")).Add(CreateKey("plains")).Add(CreateKey("sunflower_plains"));
        Tag(CreateTag("has_shipwreck_beached")).AddTag(CreateTag("is_beach"));
        Tag(CreateTag("has_shipwreck")).AddTag(CreateTag("is_ocean"));
        Tag(CreateTag("has_swamp_hut")).Add(CreateKey("swamp"));
        Tag(CreateTag("has_village_desert")).Add(CreateKey("desert"));
        Tag(CreateTag("has_village_plains")).Add(CreateKey("plains")).Add(CreateKey("meadow"));
        Tag(CreateTag("has_village_savanna")).Add(CreateKey("savanna"));
        Tag(CreateTag("has_village_snowy")).Add(CreateKey("snowy_plains"));
        Tag(CreateTag("has_village_taiga")).Add(CreateKey("taiga"));
        Tag(CreateTag("has_trail_ruins")).Add(CreateKey("taiga")).Add(CreateKey("snowy_taiga")).Add(CreateKey("old_growth_pine_taiga")).Add(CreateKey("old_growth_spruce_taiga")).Add(CreateKey("old_growth_birch_forest")).Add(CreateKey("jungle"));
        Tag(CreateTag("has_woodland_mansion")).Add(CreateKey("dark_forest")).Add(CreateKey("pale_garden"));
        Tag(CreateTag("stronghold_biased_to")).Add(CreateKey("plains")).Add(CreateKey("sunflower_plains")).Add(CreateKey("snowy_plains")).Add(CreateKey("ice_spikes")).Add(CreateKey("desert")).Add(CreateKey("forest")).Add(CreateKey("flower_forest")).Add(CreateKey("birch_forest")).Add(CreateKey("dark_forest")).Add(CreateKey("pale_garden")).Add(CreateKey("old_growth_birch_forest")).Add(CreateKey("old_growth_pine_taiga")).Add(CreateKey("old_growth_spruce_taiga")).Add(CreateKey("taiga")).Add(CreateKey("snowy_taiga")).Add(CreateKey("savanna")).Add(CreateKey("savanna_plateau")).Add(CreateKey("windswept_hills")).Add(CreateKey("windswept_gravelly_hills")).Add(CreateKey("windswept_forest")).Add(CreateKey("windswept_savanna")).Add(CreateKey("jungle")).Add(CreateKey("sparse_jungle")).Add(CreateKey("bamboo_jungle")).Add(CreateKey("badlands")).Add(CreateKey("eroded_badlands")).Add(CreateKey("wooded_badlands")).Add(CreateKey("meadow")).Add(CreateKey("cherry_grove")).Add(CreateKey("grove")).Add(CreateKey("snowy_slopes")).Add(CreateKey("frozen_peaks")).Add(CreateKey("jagged_peaks")).Add(CreateKey("stony_peaks")).Add(CreateKey("mushroom_fields")).Add(CreateKey("dripstone_caves")).Add(CreateKey("lush_caves")).Add(CreateKey("sulfur_caves"));
        Tag(CreateTag("has_stronghold")).AddTag(CreateTag("is_overworld"));
        Tag(CreateTag("has_trial_chambers")).AddAll(overworldBiomes.Where(biomeKey => biomeKey != CreateKey("deep_dark")));
        Tag(CreateTag("has_nether_fortress")).AddTag(CreateTag("is_nether"));
        Tag(CreateTag("has_nether_fossil")).Add(CreateKey("soul_sand_valley"));
        Tag(CreateTag("has_bastion_remnant")).Add(CreateKey("crimson_forest")).Add(CreateKey("nether_wastes")).Add(CreateKey("soul_sand_valley")).Add(CreateKey("warped_forest"));
        Tag(CreateTag("has_ancient_city")).Add(CreateKey("deep_dark"));
        Tag(CreateTag("has_ruined_portal_nether")).AddTag(CreateTag("is_nether"));
        Tag(CreateTag("has_end_city")).Add(CreateKey("end_highlands")).Add(CreateKey("end_midlands"));
        Tag(CreateTag("produces_corals_from_bonemeal")).Add(CreateKey("warm_ocean"));
        Tag(CreateTag("water_on_map_outlines")).AddTag(CreateTag("is_ocean")).AddTag(CreateTag("is_river")).Add(CreateKey("swamp")).Add(CreateKey("mangrove_swamp"));
        Tag(CreateTag("without_zombie_sieges")).Add(CreateKey("mushroom_fields"));
        Tag(CreateTag("without_wandering_trader_spawns")).Add(CreateKey("the_void"));
        Tag(CreateTag("spawns_cold_variant_frogs")).Add(CreateKey("snowy_plains")).Add(CreateKey("ice_spikes")).Add(CreateKey("frozen_peaks")).Add(CreateKey("jagged_peaks")).Add(CreateKey("snowy_slopes")).Add(CreateKey("frozen_ocean")).Add(CreateKey("deep_frozen_ocean")).Add(CreateKey("grove")).Add(CreateKey("deep_dark")).Add(CreateKey("frozen_river")).Add(CreateKey("snowy_taiga")).Add(CreateKey("snowy_beach")).AddTag(CreateTag("is_end"));
        Tag(CreateTag("spawns_warm_variant_frogs")).Add(CreateKey("desert")).Add(CreateKey("warm_ocean")).AddTag(CreateTag("is_jungle")).AddTag(CreateTag("is_savanna")).AddTag(CreateTag("is_nether")).AddTag(CreateTag("is_badlands")).Add(CreateKey("mangrove_swamp"));
        Tag(CreateTag("spawns_cold_variant_farm_animals")).Add(CreateKey("snowy_plains")).Add(CreateKey("ice_spikes")).Add(CreateKey("frozen_peaks")).Add(CreateKey("jagged_peaks")).Add(CreateKey("snowy_slopes")).Add(CreateKey("frozen_ocean")).Add(CreateKey("deep_frozen_ocean")).Add(CreateKey("grove")).Add(CreateKey("deep_dark")).Add(CreateKey("frozen_river")).Add(CreateKey("snowy_taiga")).Add(CreateKey("snowy_beach")).AddTag(CreateTag("is_end")).Add(CreateKey("cold_ocean")).Add(CreateKey("deep_cold_ocean")).Add(CreateKey("old_growth_pine_taiga")).Add(CreateKey("old_growth_spruce_taiga")).Add(CreateKey("taiga")).Add(CreateKey("windswept_forest")).Add(CreateKey("windswept_gravelly_hills")).Add(CreateKey("windswept_hills")).Add(CreateKey("stony_peaks"));
        Tag(CreateTag("spawns_warm_variant_farm_animals")).Add(CreateKey("desert")).Add(CreateKey("warm_ocean")).AddTag(CreateTag("is_jungle")).AddTag(CreateTag("is_savanna")).AddTag(CreateTag("is_nether")).AddTag(CreateTag("is_badlands")).Add(CreateKey("mangrove_swamp")).Add(CreateKey("deep_lukewarm_ocean")).Add(CreateKey("lukewarm_ocean"));
        Tag(CreateTag("spawns_gold_rabbits")).Add(CreateKey("desert"));
        Tag(CreateTag("spawns_white_rabbits")).Add(CreateKey("snowy_plains")).Add(CreateKey("ice_spikes")).Add(CreateKey("frozen_ocean")).Add(CreateKey("snowy_taiga")).Add(CreateKey("frozen_river")).Add(CreateKey("snowy_beach")).Add(CreateKey("frozen_peaks")).Add(CreateKey("jagged_peaks")).Add(CreateKey("snowy_slopes")).Add(CreateKey("grove"));
        Tag(CreateTag("reduce_water_ambient_spawns")).AddTag(CreateTag("is_river"));
        Tag(CreateTag("allows_tropical_fish_spawns_at_any_height")).Add(CreateKey("lush_caves"));
        Tag(CreateTag("polar_bears_spawn_on_alternate_blocks")).Add(CreateKey("frozen_ocean")).Add(CreateKey("deep_frozen_ocean"));
        Tag(CreateTag("more_frequent_drowned_spawns")).AddTag(CreateTag("is_river"));
        Tag(CreateTag("allows_surface_slime_spawns")).Add(CreateKey("swamp")).Add(CreateKey("mangrove_swamp"));
        Tag(CreateTag("spawns_snow_foxes")).Add(CreateKey("snowy_plains")).Add(CreateKey("ice_spikes")).Add(CreateKey("frozen_ocean")).Add(CreateKey("snowy_taiga")).Add(CreateKey("frozen_river")).Add(CreateKey("snowy_beach")).Add(CreateKey("frozen_peaks")).Add(CreateKey("jagged_peaks")).Add(CreateKey("snowy_slopes")).Add(CreateKey("grove"));
        Tag(CreateTag("spawns_coral_variant_zombie_nautilus")).Add(CreateKey("warm_ocean"));
    }
}
