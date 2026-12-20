namespace NacreCraft.Registry;

//WorldPresetTags built-in tag keys, maps to vanilla net.minecraft.tags.WorldPresetTags
public static class WorldPresetTags
{
    public static readonly TagKey<WorldPreset> NORMAL = TagKey<WorldPreset>.Create(Registries.WORLD_PRESET, Identifier.WithDefaultNamespace("normal"));
    public static readonly TagKey<WorldPreset> EXTENDED = TagKey<WorldPreset>.Create(Registries.WORLD_PRESET, Identifier.WithDefaultNamespace("extended"));
}
