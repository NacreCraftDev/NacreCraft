namespace NacreCraft.Registry;

//PoiTypeTags built-in point of interest type tags, maps to vanilla net.minecraft.tags.PoiTypeTags
public static class PoiTypeTags
{
    public static readonly TagKey<PoiType> ACQUIRABLE_JOB_SITE = Create("acquirable_job_site");
    public static readonly TagKey<PoiType> VILLAGE = Create("village");
    public static readonly TagKey<PoiType> BEE_HOME = Create("bee_home");

    private static TagKey<PoiType> Create(string name)
        => TagKey<PoiType>.Create(Registries.POINT_OF_INTEREST_TYPE, Identifier.WithDefaultNamespace(name));
}
