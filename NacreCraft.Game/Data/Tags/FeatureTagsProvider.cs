using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//FeatureTagsProvider generates vanilla ConfiguredFeature tags, maps to net.minecraft.data.tags.FeatureTagsProvider
public sealed class FeatureTagsProvider : TagsProvider<ConfiguredFeature>
{
    public FeatureTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.CONFIGURED_FEATURE, lookupProvider)
    {
    }

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("can_spawn_from_bone_meal")).Add(CreateKey("flower_default"), CreateKey("flower_flower_forest"), CreateKey("flower_swamp"), CreateKey("flower_plain"), CreateKey("flower_meadow"), CreateKey("flower_cherry"), CreateKey("wildflower"), CreateKey("flower_pale_garden"));
    }
}
