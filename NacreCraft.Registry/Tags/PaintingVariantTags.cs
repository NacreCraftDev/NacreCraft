namespace NacreCraft.Registry;

//PaintingVariantTags built-in tag keys, maps to vanilla net.minecraft.tags.PaintingVariantTags
public static class PaintingVariantTags
{
    public static readonly TagKey<PaintingVariant> PLACEABLE = TagKey<PaintingVariant>.Create(Registries.PAINTING_VARIANT, Identifier.WithDefaultNamespace("placeable"));
}
