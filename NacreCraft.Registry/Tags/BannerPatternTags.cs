namespace NacreCraft.Registry;

//BannerPatternTags built-in tag keys, maps to vanilla net.minecraft.tags.BannerPatternTags
public static class BannerPatternTags
{
    public static readonly TagKey<BannerPattern> NO_ITEM_REQUIRED = TagKey<BannerPattern>.Create(Registries.BANNER_PATTERN, Identifier.WithDefaultNamespace("no_item_required"));
    public static readonly TagKey<BannerPattern> PATTERN_ITEM_FLOWER = TagKey<BannerPattern>.Create(Registries.BANNER_PATTERN, Identifier.WithDefaultNamespace("pattern_item/flower"));
    public static readonly TagKey<BannerPattern> PATTERN_ITEM_CREEPER = TagKey<BannerPattern>.Create(Registries.BANNER_PATTERN, Identifier.WithDefaultNamespace("pattern_item/creeper"));
    public static readonly TagKey<BannerPattern> PATTERN_ITEM_SKULL = TagKey<BannerPattern>.Create(Registries.BANNER_PATTERN, Identifier.WithDefaultNamespace("pattern_item/skull"));
    public static readonly TagKey<BannerPattern> PATTERN_ITEM_MOJANG = TagKey<BannerPattern>.Create(Registries.BANNER_PATTERN, Identifier.WithDefaultNamespace("pattern_item/mojang"));
    public static readonly TagKey<BannerPattern> PATTERN_ITEM_GLOBE = TagKey<BannerPattern>.Create(Registries.BANNER_PATTERN, Identifier.WithDefaultNamespace("pattern_item/globe"));
    public static readonly TagKey<BannerPattern> PATTERN_ITEM_PIGLIN = TagKey<BannerPattern>.Create(Registries.BANNER_PATTERN, Identifier.WithDefaultNamespace("pattern_item/piglin"));
    public static readonly TagKey<BannerPattern> PATTERN_ITEM_FLOW = TagKey<BannerPattern>.Create(Registries.BANNER_PATTERN, Identifier.WithDefaultNamespace("pattern_item/flow"));
    public static readonly TagKey<BannerPattern> PATTERN_ITEM_GUSTER = TagKey<BannerPattern>.Create(Registries.BANNER_PATTERN, Identifier.WithDefaultNamespace("pattern_item/guster"));
    public static readonly TagKey<BannerPattern> PATTERN_ITEM_FIELD_MASONED = TagKey<BannerPattern>.Create(Registries.BANNER_PATTERN, Identifier.WithDefaultNamespace("pattern_item/field_masoned"));
    public static readonly TagKey<BannerPattern> PATTERN_ITEM_BORDURE_INDENTED = TagKey<BannerPattern>.Create(Registries.BANNER_PATTERN, Identifier.WithDefaultNamespace("pattern_item/bordure_indented"));
}
