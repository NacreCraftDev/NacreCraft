using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//TimelineTagsProvider generates vanilla Timeline tags, maps to net.minecraft.data.tags.TimelineTagsProvider
public sealed class TimelineTagsProvider : TagsProvider<Timeline>
{
    public TimelineTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.TIMELINE, lookupProvider)
    {
    }

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("universal")).Add(CreateKey("villager_schedule"));
        Tag(CreateTag("in_overworld")).AddTag(CreateTag("universal")).Add(CreateKey("overworld_day"), CreateKey("moon"), CreateKey("early_game"));
        Tag(CreateTag("in_nether")).AddTag(CreateTag("universal"));
        Tag(CreateTag("in_end")).AddTag(CreateTag("universal"));
    }
}
