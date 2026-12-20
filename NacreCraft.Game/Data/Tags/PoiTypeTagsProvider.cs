using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//PoiTypeTagsProvider generates vanilla PoiType tags, maps to net.minecraft.data.tags.PoiTypeTagsProvider
public sealed class PoiTypeTagsProvider : TagsProvider<PoiType>
{
    public PoiTypeTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.POINT_OF_INTEREST_TYPE, lookupProvider)
    {
    }

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("acquirable_job_site")).Add(CreateKey("armorer"), CreateKey("butcher"), CreateKey("cartographer"), CreateKey("cleric"), CreateKey("farmer"), CreateKey("fisherman"), CreateKey("fletcher"), CreateKey("leatherworker"), CreateKey("librarian"), CreateKey("mason"), CreateKey("shepherd"), CreateKey("toolsmith"), CreateKey("weaponsmith"));
        Tag(CreateTag("village")).AddTag(CreateTag("acquirable_job_site")).Add(CreateKey("home"), CreateKey("meeting"));
        Tag(CreateTag("bee_home")).Add(CreateKey("beehive"), CreateKey("bee_nest"));
    }
}
