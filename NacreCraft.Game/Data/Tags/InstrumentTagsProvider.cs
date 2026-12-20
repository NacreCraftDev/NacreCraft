using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//InstrumentTagsProvider generates vanilla Instrument tags, maps to net.minecraft.data.tags.InstrumentTagsProvider
public sealed class InstrumentTagsProvider : TagsProvider<Instrument>
{
    public InstrumentTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.INSTRUMENT, lookupProvider)
    {
    }

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("regular_goat_horns")).Add(CreateKey("ponder_goat_horn")).Add(CreateKey("sing_goat_horn")).Add(CreateKey("seek_goat_horn")).Add(CreateKey("feel_goat_horn"));
        Tag(CreateTag("screaming_goat_horns")).Add(CreateKey("admire_goat_horn")).Add(CreateKey("call_goat_horn")).Add(CreateKey("yearn_goat_horn")).Add(CreateKey("dream_goat_horn"));
        Tag(CreateTag("goat_horns")).AddTag(CreateTag("regular_goat_horns")).AddTag(CreateTag("screaming_goat_horns"));
    }
}
