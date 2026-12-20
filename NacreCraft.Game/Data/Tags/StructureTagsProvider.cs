using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//StructureTagsProvider generates vanilla Structure tags, maps to net.minecraft.data.tags.StructureTagsProvider
public sealed class StructureTagsProvider : TagsProvider<Structure>
{
    public StructureTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.STRUCTURE, lookupProvider)
    {
    }

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("village")).Add(CreateKey("village_plains")).Add(CreateKey("village_desert")).Add(CreateKey("village_savanna")).Add(CreateKey("village_snowy")).Add(CreateKey("village_taiga"));
        Tag(CreateTag("mineshaft")).Add(CreateKey("mineshaft")).Add(CreateKey("mineshaft_mesa"));
        Tag(CreateTag("ocean_ruin")).Add(CreateKey("ocean_ruin_cold")).Add(CreateKey("ocean_ruin_warm"));
        Tag(CreateTag("shipwreck")).Add(CreateKey("shipwreck")).Add(CreateKey("shipwreck_beached"));
        Tag(CreateTag("ruined_portal")).Add(CreateKey("ruined_portal_desert")).Add(CreateKey("ruined_portal_jungle")).Add(CreateKey("ruined_portal_mountain")).Add(CreateKey("ruined_portal_nether")).Add(CreateKey("ruined_portal_ocean")).Add(CreateKey("ruined_portal_standard")).Add(CreateKey("ruined_portal_swamp"));
        Tag(CreateTag("cats_spawn_in")).Add(CreateKey("swamp_hut"));
        Tag(CreateTag("cats_spawn_as_black")).Add(CreateKey("swamp_hut"));
        Tag(CreateTag("eye_of_ender_located")).Add(CreateKey("stronghold"));
        Tag(CreateTag("dolphin_located")).AddTag(CreateTag("ocean_ruin")).AddTag(CreateTag("shipwreck"));
        Tag(CreateTag("on_woodland_explorer_maps")).Add(CreateKey("woodland_mansion"));
        Tag(CreateTag("on_ocean_explorer_maps")).Add(CreateKey("ocean_monument"));
        Tag(CreateTag("on_treasure_maps")).Add(CreateKey("buried_treasure"));
        Tag(CreateTag("on_trial_chambers_maps")).Add(CreateKey("trial_chambers"));
        Tag(CreateTag("on_savanna_village_maps")).Add(CreateKey("village_savanna"));
        Tag(CreateTag("on_desert_village_maps")).Add(CreateKey("village_desert"));
        Tag(CreateTag("on_plains_village_maps")).Add(CreateKey("village_plains"));
        Tag(CreateTag("on_taiga_village_maps")).Add(CreateKey("village_taiga"));
        Tag(CreateTag("on_snowy_village_maps")).Add(CreateKey("village_snowy"));
        Tag(CreateTag("on_swamp_explorer_maps")).Add(CreateKey("swamp_hut"));
        Tag(CreateTag("on_jungle_explorer_maps")).Add(CreateKey("jungle_temple"));
    }
}
