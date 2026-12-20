using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//FlatLevelGeneratorPresetTagsProvider generates vanilla FlatLevelGeneratorPreset tags, maps to net.minecraft.data.tags.FlatLevelGeneratorPresetTagsProvider
public sealed class FlatLevelGeneratorPresetTagsProvider : TagsProvider<FlatLevelGeneratorPreset>
{
    public FlatLevelGeneratorPresetTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.FLAT_LEVEL_GENERATOR_PRESET, lookupProvider)
    {
    }

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("visible")).Add(CreateKey("classic_flat")).Add(CreateKey("tunnelers_dream")).Add(CreateKey("water_world")).Add(CreateKey("overworld")).Add(CreateKey("snowy_kingdom")).Add(CreateKey("bottomless_pit")).Add(CreateKey("desert")).Add(CreateKey("redstone_ready")).Add(CreateKey("the_void"));
    }
}
