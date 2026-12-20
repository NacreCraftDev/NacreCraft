namespace NacreCraft.Registry;

//PotionTags built-in tag keys, maps to vanilla net.minecraft.tags.PotionTags
public static class PotionTags
{
    public static readonly TagKey<Potion> TRADEABLE = TagKey<Potion>.Create(Registries.POTION, Identifier.WithDefaultNamespace("tradeable"));
}
