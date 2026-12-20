namespace NacreCraft.Registry;

//FeatureTags built-in tag keys, maps to vanilla net.minecraft.tags.FeatureTags
public static class FeatureTags
{
    public static readonly TagKey<ConfiguredFeature> CAN_SPAWN_FROM_BONE_MEAL = TagKey<ConfiguredFeature>.Create(Registries.CONFIGURED_FEATURE, Identifier.WithDefaultNamespace("can_spawn_from_bone_meal"));
}
