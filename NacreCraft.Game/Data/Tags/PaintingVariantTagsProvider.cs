using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//PaintingVariantTagsProvider generates vanilla PaintingVariant tags, maps to net.minecraft.data.tags.PaintingVariantTagsProvider
public sealed class PaintingVariantTagsProvider : TagsProvider<PaintingVariant>
{
    public PaintingVariantTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.PAINTING_VARIANT, lookupProvider)
    {
    }

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("placeable")).Add(CreateKey("kebab"), CreateKey("aztec"), CreateKey("alban"), CreateKey("aztec2"), CreateKey("bomb"), CreateKey("plant"), CreateKey("wasteland"), CreateKey("pool"), CreateKey("courbet"), CreateKey("sea"), CreateKey("sunset"), CreateKey("creebet"), CreateKey("wanderer"), CreateKey("graham"), CreateKey("match"), CreateKey("bust"), CreateKey("stage"), CreateKey("void"), CreateKey("skull_and_roses"), CreateKey("wither"), CreateKey("fighters"), CreateKey("pointer"), CreateKey("pigscene"), CreateKey("burning_skull"), CreateKey("skeleton"), CreateKey("donkey_kong"), CreateKey("baroque"), CreateKey("humble"), CreateKey("meditative"), CreateKey("prairie_ride"), CreateKey("unpacked"), CreateKey("backyard"), CreateKey("bouquet"), CreateKey("cavebird"), CreateKey("changing"), CreateKey("cotan"), CreateKey("endboss"), CreateKey("fern"), CreateKey("finding"), CreateKey("lowmist"), CreateKey("orb"), CreateKey("owlemons"), CreateKey("passage"), CreateKey("pond"), CreateKey("sunflowers"), CreateKey("tides"), CreateKey("dennis"));
    }
}
