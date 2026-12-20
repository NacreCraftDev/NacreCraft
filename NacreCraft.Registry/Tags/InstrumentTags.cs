namespace NacreCraft.Registry;

//InstrumentTags built-in tag keys, maps to vanilla net.minecraft.tags.InstrumentTags
public static class InstrumentTags
{
    public static readonly TagKey<Instrument> REGULAR_GOAT_HORNS = TagKey<Instrument>.Create(Registries.INSTRUMENT, Identifier.WithDefaultNamespace("regular_goat_horns"));
    public static readonly TagKey<Instrument> SCREAMING_GOAT_HORNS = TagKey<Instrument>.Create(Registries.INSTRUMENT, Identifier.WithDefaultNamespace("screaming_goat_horns"));
    public static readonly TagKey<Instrument> GOAT_HORNS = TagKey<Instrument>.Create(Registries.INSTRUMENT, Identifier.WithDefaultNamespace("goat_horns"));
}
