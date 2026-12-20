using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//DialogTagsProvider generates vanilla Dialog tags, maps to net.minecraft.data.tags.DialogTagsProvider
public sealed class DialogTagsProvider : TagsProvider<Dialog>
{
    public DialogTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.DIALOG, lookupProvider)
    {
    }

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("pause_screen_additions"));
        Tag(CreateTag("quick_actions"));
    }
}
