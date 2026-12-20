using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//WorldPresetTagsProvider generates vanilla WorldPreset tags, maps to net.minecraft.data.tags.WorldPresetTagsProvider
public sealed class WorldPresetTagsProvider : TagsProvider<WorldPreset>
{
    public WorldPresetTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.WORLD_PRESET, lookupProvider)
    {
    }

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("normal")).Add(CreateKey("normal")).Add(CreateKey("flat")).Add(CreateKey("large_biomes")).Add(CreateKey("amplified")).Add(CreateKey("single_biome_surface"));
        Tag(CreateTag("extended")).AddTag(CreateTag("normal")).Add(CreateKey("debug"));
    }
}
