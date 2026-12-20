using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//FluidTagsProvider generates vanilla Fluid tags, maps to net.minecraft.data.tags.FluidTagsProvider
public sealed class FluidTagsProvider : TagsProvider<Fluid>
{
    public FluidTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.FLUID, lookupProvider)
    {
    }

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("water")).Add(CreateKey("water"), CreateKey("flowing_water"));
        Tag(CreateTag("lava")).Add(CreateKey("lava"), CreateKey("flowing_lava"));
        Tag(CreateTag("supports_sugar_cane_adjacently")).AddTag(CreateTag("water"));
        Tag(CreateTag("supports_lily_pad")).Add(CreateKey("water"));
        Tag(CreateTag("supports_frogspawn")).Add(CreateKey("water"));
        Tag(CreateTag("bubble_column_can_occupy")).Add(CreateKey("water"));
    }
}
