namespace NacreCraft.Registry;

//FlatLevelGeneratorPresetTags built-in tag keys, maps to vanilla net.minecraft.tags.FlatLevelGeneratorPresetTags
public static class FlatLevelGeneratorPresetTags
{
    public static readonly TagKey<FlatLevelGeneratorPreset> VISIBLE = TagKey<FlatLevelGeneratorPreset>.Create(Registries.FLAT_LEVEL_GENERATOR_PRESET, Identifier.WithDefaultNamespace("visible"));
}
