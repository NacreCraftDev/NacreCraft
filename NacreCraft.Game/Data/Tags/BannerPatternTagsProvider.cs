using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//BannerPatternTagsProvider generates vanilla BannerPattern tags, maps to net.minecraft.data.tags.BannerPatternTagsProvider
public sealed class BannerPatternTagsProvider : TagsProvider<BannerPattern>
{
    public BannerPatternTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.BANNER_PATTERN, lookupProvider)
    {
    }

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("no_item_required")).Add(CreateKey("square_bottom_left"), CreateKey("square_bottom_right"), CreateKey("square_top_left"), CreateKey("square_top_right"), CreateKey("stripe_bottom"), CreateKey("stripe_top"), CreateKey("stripe_left"), CreateKey("stripe_right"), CreateKey("stripe_center"), CreateKey("stripe_middle"), CreateKey("stripe_downright"), CreateKey("stripe_downleft"), CreateKey("stripe_small"), CreateKey("cross"), CreateKey("straight_cross"), CreateKey("triangle_bottom"), CreateKey("triangle_top"), CreateKey("triangles_bottom"), CreateKey("triangles_top"), CreateKey("diagonal_left"), CreateKey("diagonal_right"), CreateKey("diagonal_left_mirror"), CreateKey("diagonal_right_mirror"), CreateKey("circle_middle"), CreateKey("rhombus_middle"), CreateKey("half_vertical"), CreateKey("half_horizontal"), CreateKey("half_vertical_mirror"), CreateKey("half_horizontal_mirror"), CreateKey("border"), CreateKey("gradient"), CreateKey("gradient_up"));
        Tag(CreateTag("pattern_item_flower")).Add(CreateKey("flower"));
        Tag(CreateTag("pattern_item_creeper")).Add(CreateKey("creeper"));
        Tag(CreateTag("pattern_item_skull")).Add(CreateKey("skull"));
        Tag(CreateTag("pattern_item_mojang")).Add(CreateKey("mojang"));
        Tag(CreateTag("pattern_item_globe")).Add(CreateKey("globe"));
        Tag(CreateTag("pattern_item_piglin")).Add(CreateKey("piglin"));
        Tag(CreateTag("pattern_item_flow")).Add(CreateKey("flow"));
        Tag(CreateTag("pattern_item_guster")).Add(CreateKey("guster"));
        Tag(CreateTag("pattern_item_field_masoned")).Add(CreateKey("bricks"));
        Tag(CreateTag("pattern_item_bordure_indented")).Add(CreateKey("curly_border"));
    }
}
