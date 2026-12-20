using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//EntityTypeTagsProvider generates vanilla EntityType<object> tags, maps to net.minecraft.data.tags.EntityTypeTagsProvider
public sealed class EntityTypeTagsProvider : TagsProvider<EntityType<object>>
{
    public EntityTypeTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.ENTITY_TYPE, lookupProvider)
    {
    }

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("skeletons")).Add(CreateKey("skeleton"), CreateKey("stray"), CreateKey("wither_skeleton"), CreateKey("skeleton_horse"), CreateKey("bogged"), CreateKey("parched"));
        Tag(CreateTag("zombies")).Add(CreateKey("zombie_horse"), CreateKey("camel_husk"), CreateKey("zombie"), CreateKey("zombie_villager"), CreateKey("zombified_piglin"), CreateKey("zoglin"), CreateKey("drowned"), CreateKey("husk"), CreateKey("zombie_nautilus"));
        Tag(CreateTag("raiders")).Add(CreateKey("evoker"), CreateKey("pillager"), CreateKey("ravager"), CreateKey("vindicator"), CreateKey("illusioner"), CreateKey("witch"));
        Tag(CreateTag("undead")).AddTag(CreateTag("skeletons")).AddTag(CreateTag("zombies")).Add(CreateKey("wither")).Add(CreateKey("phantom"));
        Tag(CreateTag("burn_in_daylight")).Add(CreateKey("skeleton"), CreateKey("stray"), CreateKey("wither_skeleton"), CreateKey("bogged")).Add(CreateKey("zombie"), CreateKey("zombie_horse"), CreateKey("zombie_villager"), CreateKey("drowned"), CreateKey("zombie_nautilus")).Add(CreateKey("phantom"));
        Tag(CreateTag("beehive_inhabitors")).Add(CreateKey("bee"));
        Tag(CreateTag("arrows")).Add(CreateKey("arrow"), CreateKey("spectral_arrow"));
        Tag(CreateTag("impact_projectiles")).AddTag(CreateTag("arrows")).Add(CreateKey("firework_rocket")).Add(CreateKey("snowball"), CreateKey("fireball"), CreateKey("small_fireball"), CreateKey("egg"), CreateKey("trident"), CreateKey("dragon_fireball"), CreateKey("wither_skull"), CreateKey("wind_charge"), CreateKey("breeze_wind_charge"));
        Tag(CreateTag("powder_snow_walkable_mobs")).Add(CreateKey("rabbit"), CreateKey("endermite"), CreateKey("silverfish"), CreateKey("fox"));
        Tag(CreateTag("axolotl_hunt_targets")).Add(CreateKey("tropical_fish"), CreateKey("pufferfish"), CreateKey("salmon"), CreateKey("cod"), CreateKey("squid"), CreateKey("glow_squid"), CreateKey("tadpole"));
        Tag(CreateTag("axolotl_always_hostiles")).Add(CreateKey("drowned"), CreateKey("guardian"), CreateKey("elder_guardian"));
        Tag(CreateTag("freeze_immune_entity_types")).Add(CreateKey("stray"), CreateKey("polar_bear"), CreateKey("snow_golem"), CreateKey("wither"));
        Tag(CreateTag("freeze_hurts_extra_types")).Add(CreateKey("strider"), CreateKey("blaze"), CreateKey("magma_cube"));
        Tag(CreateTag("can_breathe_under_water")).AddTag(CreateTag("undead")).Add(CreateKey("axolotl"), CreateKey("frog"), CreateKey("guardian"), CreateKey("elder_guardian"), CreateKey("turtle"), CreateKey("glow_squid"), CreateKey("cod"), CreateKey("pufferfish"), CreateKey("salmon"), CreateKey("squid"), CreateKey("tropical_fish"), CreateKey("tadpole"), CreateKey("armor_stand"), CreateKey("copper_golem"), CreateKey("nautilus"));
        Tag(CreateTag("frog_food")).Add(CreateKey("slime"), CreateKey("magma_cube"));
        Tag(CreateTag("fall_damage_immune")).Add(CreateKey("copper_golem"), CreateKey("iron_golem"), CreateKey("snow_golem"), CreateKey("shulker"), CreateKey("allay"), CreateKey("bat"), CreateKey("bee"), CreateKey("blaze"), CreateKey("cat"), CreateKey("chicken"), CreateKey("ghast"), CreateKey("happy_ghast"), CreateKey("phantom"), CreateKey("magma_cube"), CreateKey("ocelot"), CreateKey("parrot"), CreateKey("wither"), CreateKey("breeze"));
        Tag(CreateTag("dismounts_underwater")).Add(CreateKey("camel"), CreateKey("chicken"), CreateKey("donkey"), CreateKey("happy_ghast"), CreateKey("horse"), CreateKey("llama"), CreateKey("mule"), CreateKey("pig"), CreateKey("ravager"), CreateKey("spider"), CreateKey("strider"), CreateKey("trader_llama"), CreateKey("zombie_horse"));
        Tag(CreateTag("non_controlling_rider")).Add(CreateKey("slime"), CreateKey("magma_cube"), CreateKey("sulfur_cube"));
        Tag(CreateTag("illager")).Add(CreateKey("evoker")).Add(CreateKey("illusioner")).Add(CreateKey("pillager")).Add(CreateKey("vindicator"));
        Tag(CreateTag("aquatic")).Add(CreateKey("turtle")).Add(CreateKey("axolotl")).Add(CreateKey("guardian")).Add(CreateKey("elder_guardian")).Add(CreateKey("cod")).Add(CreateKey("pufferfish")).Add(CreateKey("salmon")).Add(CreateKey("tropical_fish")).Add(CreateKey("dolphin")).Add(CreateKey("squid")).Add(CreateKey("glow_squid")).Add(CreateKey("tadpole")).Add(CreateKey("nautilus")).Add(CreateKey("zombie_nautilus"));
        Tag(CreateTag("arthropod")).Add(CreateKey("bee")).Add(CreateKey("endermite")).Add(CreateKey("silverfish")).Add(CreateKey("spider")).Add(CreateKey("cave_spider"));
        Tag(CreateTag("ignores_poison_and_regen")).AddTag(CreateTag("undead"));
        Tag(CreateTag("inverted_healing_and_harm")).AddTag(CreateTag("undead"));
        Tag(CreateTag("wither_friends")).AddTag(CreateTag("undead"));
        Tag(CreateTag("illager_friends")).AddTag(CreateTag("illager"));
        Tag(CreateTag("not_scary_for_pufferfish")).Add(CreateKey("turtle")).Add(CreateKey("guardian")).Add(CreateKey("elder_guardian")).Add(CreateKey("cod")).Add(CreateKey("pufferfish")).Add(CreateKey("salmon")).Add(CreateKey("tropical_fish")).Add(CreateKey("dolphin")).Add(CreateKey("squid")).Add(CreateKey("glow_squid")).Add(CreateKey("tadpole")).Add(CreateKey("nautilus")).Add(CreateKey("zombie_nautilus")).Add(CreateKey("sulfur_cube"));
        Tag(CreateTag("sensitive_to_impaling")).AddTag(CreateTag("aquatic"));
        Tag(CreateTag("sensitive_to_bane_of_arthropods")).AddTag(CreateTag("arthropod"));
        Tag(CreateTag("sensitive_to_smite")).AddTag(CreateTag("undead"));
        Tag(CreateTag("redirectable_projectile")).Add(CreateKey("fireball"), CreateKey("wind_charge"), CreateKey("breeze_wind_charge"));
        Tag(CreateTag("deflects_projectiles")).Add(CreateKey("breeze"));
        Tag(CreateTag("can_turn_in_boats")).Add(CreateKey("breeze"));
        Tag(CreateTag("no_anger_from_wind_charge")).Add(CreateKey("breeze"), CreateKey("skeleton"), CreateKey("bogged"), CreateKey("stray"), CreateKey("zombie"), CreateKey("husk"), CreateKey("spider"), CreateKey("cave_spider"), CreateKey("slime"));
        Tag(CreateTag("immune_to_infested")).Add(CreateKey("silverfish"));
        Tag(CreateTag("immune_to_oozing")).Add(CreateKey("slime"));
        Tag(CreateTag("boat")).Add(CreateKey("oak_boat"), CreateKey("spruce_boat"), CreateKey("birch_boat"), CreateKey("jungle_boat"), CreateKey("acacia_boat"), CreateKey("cherry_boat"), CreateKey("dark_oak_boat"), CreateKey("pale_oak_boat"), CreateKey("mangrove_boat"), CreateKey("bamboo_raft"));
        Tag(CreateTag("can_equip_saddle")).Add(CreateKey("horse"), CreateKey("skeleton_horse"), CreateKey("zombie_horse"), CreateKey("donkey"), CreateKey("mule"), CreateKey("pig"), CreateKey("strider"), CreateKey("camel"), CreateKey("camel_husk"), CreateKey("nautilus"), CreateKey("zombie_nautilus"));
        Tag(CreateTag("can_equip_harness")).Add(CreateKey("happy_ghast"));
        Tag(CreateTag("can_wear_horse_armor")).Add(CreateKey("horse")).Add(CreateKey("zombie_horse"));
        Tag(CreateTag("can_wear_nautilus_armor")).Add(CreateKey("nautilus"), CreateKey("zombie_nautilus"));
        Tag(CreateTag("followable_friendly_mobs")).Add(CreateKey("armadillo"), CreateKey("bee"), CreateKey("camel"), CreateKey("cat"), CreateKey("chicken"), CreateKey("cow"), CreateKey("donkey"), CreateKey("fox"), CreateKey("goat"), CreateKey("happy_ghast"), CreateKey("horse"), CreateKey("skeleton_horse"), CreateKey("llama"), CreateKey("mule"), CreateKey("ocelot"), CreateKey("panda"), CreateKey("parrot"), CreateKey("pig"), CreateKey("polar_bear"), CreateKey("rabbit"), CreateKey("sheep"), CreateKey("sniffer"), CreateKey("strider"), CreateKey("villager"), CreateKey("wolf"));
        Tag(CreateTag("cannot_be_pushed_onto_boats")).Add(CreateKey("player")).Add(CreateKey("elder_guardian")).Add(CreateKey("cod")).Add(CreateKey("pufferfish")).Add(CreateKey("salmon")).Add(CreateKey("tropical_fish")).Add(CreateKey("dolphin")).Add(CreateKey("squid")).Add(CreateKey("glow_squid")).Add(CreateKey("tadpole")).Add(CreateKey("creaking")).Add(CreateKey("nautilus")).Add(CreateKey("zombie_nautilus")).Add(CreateKey("sulfur_cube"));
        Tag(CreateTag("accepts_iron_golem_gift")).Add(CreateKey("copper_golem"));
        Tag(CreateTag("candidate_for_iron_golem_gift")).Add(CreateKey("villager")).AddTag(CreateTag("accepts_iron_golem_gift"));
        Tag(CreateTag("nautilus_hostiles")).Add(CreateKey("pufferfish"));
        Tag(CreateTag("can_float_while_ridden")).Add(CreateKey("horse"), CreateKey("zombie_horse"), CreateKey("mule"), CreateKey("donkey"), CreateKey("camel"), CreateKey("camel_husk"));
        Tag(CreateTag("cannot_be_age_locked")).Add(CreateKey("zombie_horse"), CreateKey("skeleton_horse"), CreateKey("villager"));
        Tag(CreateTag("not_affected_by_geysers")).Add(CreateKey("ender_dragon"));
    }
}
