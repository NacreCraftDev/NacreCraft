namespace NacreCraft.Registry;

//TimelineTags built-in tag keys, maps to vanilla net.minecraft.tags.TimelineTags
public static class TimelineTags
{
    public static readonly TagKey<Timeline> UNIVERSAL = TagKey<Timeline>.Create(Registries.TIMELINE, Identifier.WithDefaultNamespace("universal"));
    public static readonly TagKey<Timeline> IN_OVERWORLD = TagKey<Timeline>.Create(Registries.TIMELINE, Identifier.WithDefaultNamespace("in_overworld"));
    public static readonly TagKey<Timeline> IN_NETHER = TagKey<Timeline>.Create(Registries.TIMELINE, Identifier.WithDefaultNamespace("in_nether"));
    public static readonly TagKey<Timeline> IN_END = TagKey<Timeline>.Create(Registries.TIMELINE, Identifier.WithDefaultNamespace("in_end"));
}
