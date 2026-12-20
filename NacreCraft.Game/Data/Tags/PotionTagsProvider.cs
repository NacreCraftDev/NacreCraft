using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//PotionTagsProvider generates vanilla Potion tags, maps to net.minecraft.data.tags.PotionTagsProvider
public sealed class PotionTagsProvider : TagsProvider<Potion>
{
    public PotionTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.POTION, lookupProvider)
    {
    }

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("tradeable")).Add(CreateKey("wind_charged"), CreateKey("oozing"), CreateKey("infested"), CreateKey("weaving"), CreateKey("night_vision"), CreateKey("long_night_vision"), CreateKey("invisibility"), CreateKey("long_invisibility"), CreateKey("fire_resistance"), CreateKey("long_fire_resistance"), CreateKey("leaping"), CreateKey("long_leaping"), CreateKey("strong_leaping"), CreateKey("slowness"), CreateKey("long_slowness"), CreateKey("strong_slowness"), CreateKey("turtle_master"), CreateKey("long_turtle_master"), CreateKey("strong_turtle_master"), CreateKey("swiftness"), CreateKey("long_swiftness"), CreateKey("strong_swiftness"), CreateKey("water_breathing"), CreateKey("long_water_breathing"), CreateKey("healing"), CreateKey("strong_healing"), CreateKey("harming"), CreateKey("strong_harming"), CreateKey("poison"), CreateKey("long_poison"), CreateKey("strong_poison"), CreateKey("regeneration"), CreateKey("long_regeneration"), CreateKey("strong_regeneration"), CreateKey("strength"), CreateKey("long_strength"), CreateKey("strong_strength"), CreateKey("weakness"), CreateKey("long_weakness"), CreateKey("slow_falling"), CreateKey("long_slow_falling"));
    }
}
