namespace NacreCraft.Registry;

//EntityTypeTags built-in tag keys, maps to vanilla net.minecraft.tags.EntityTypeTags
public static class EntityTypeTags
{
    public static readonly TagKey<EntityType<object>> SKELETONS = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("skeletons"));
    public static readonly TagKey<EntityType<object>> ZOMBIES = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("zombies"));
    public static readonly TagKey<EntityType<object>> RAIDERS = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("raiders"));
    public static readonly TagKey<EntityType<object>> UNDEAD = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("undead"));
    public static readonly TagKey<EntityType<object>> BURN_IN_DAYLIGHT = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("burn_in_daylight"));
    public static readonly TagKey<EntityType<object>> BEEHIVE_INHABITORS = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("beehive_inhabitors"));
    public static readonly TagKey<EntityType<object>> ARROWS = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("arrows"));
    public static readonly TagKey<EntityType<object>> IMPACT_PROJECTILES = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("impact_projectiles"));
    public static readonly TagKey<EntityType<object>> POWDER_SNOW_WALKABLE_MOBS = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("powder_snow_walkable_mobs"));
    public static readonly TagKey<EntityType<object>> AXOLOTL_ALWAYS_HOSTILES = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("axolotl_always_hostiles"));
    public static readonly TagKey<EntityType<object>> AXOLOTL_HUNT_TARGETS = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("axolotl_hunt_targets"));
    public static readonly TagKey<EntityType<object>> FREEZE_IMMUNE_ENTITY_TYPES = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("freeze_immune_entity_types"));
    public static readonly TagKey<EntityType<object>> FREEZE_HURTS_EXTRA_TYPES = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("freeze_hurts_extra_types"));
    public static readonly TagKey<EntityType<object>> CAN_BREATHE_UNDER_WATER = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("can_breathe_under_water"));
    public static readonly TagKey<EntityType<object>> FROG_FOOD = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("frog_food"));
    public static readonly TagKey<EntityType<object>> FALL_DAMAGE_IMMUNE = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("fall_damage_immune"));
    public static readonly TagKey<EntityType<object>> DISMOUNTS_UNDERWATER = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("dismounts_underwater"));
    public static readonly TagKey<EntityType<object>> NON_CONTROLLING_RIDER = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("non_controlling_rider"));
    public static readonly TagKey<EntityType<object>> DEFLECTS_PROJECTILES = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("deflects_projectiles"));
    public static readonly TagKey<EntityType<object>> CAN_TURN_IN_BOATS = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("can_turn_in_boats"));
    public static readonly TagKey<EntityType<object>> ILLAGER = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("illager"));
    public static readonly TagKey<EntityType<object>> AQUATIC = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("aquatic"));
    public static readonly TagKey<EntityType<object>> ARTHROPOD = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("arthropod"));
    public static readonly TagKey<EntityType<object>> IGNORES_POISON_AND_REGEN = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("ignores_poison_and_regen"));
    public static readonly TagKey<EntityType<object>> INVERTED_HEALING_AND_HARM = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("inverted_healing_and_harm"));
    public static readonly TagKey<EntityType<object>> WITHER_FRIENDS = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("wither_friends"));
    public static readonly TagKey<EntityType<object>> ILLAGER_FRIENDS = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("illager_friends"));
    public static readonly TagKey<EntityType<object>> NOT_SCARY_FOR_PUFFERFISH = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("not_scary_for_pufferfish"));
    public static readonly TagKey<EntityType<object>> SENSITIVE_TO_IMPALING = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("sensitive_to_impaling"));
    public static readonly TagKey<EntityType<object>> SENSITIVE_TO_BANE_OF_ARTHROPODS = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("sensitive_to_bane_of_arthropods"));
    public static readonly TagKey<EntityType<object>> SENSITIVE_TO_SMITE = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("sensitive_to_smite"));
    public static readonly TagKey<EntityType<object>> NO_ANGER_FROM_WIND_CHARGE = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("no_anger_from_wind_charge"));
    public static readonly TagKey<EntityType<object>> IMMUNE_TO_OOZING = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("immune_to_oozing"));
    public static readonly TagKey<EntityType<object>> IMMUNE_TO_INFESTED = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("immune_to_infested"));
    public static readonly TagKey<EntityType<object>> REDIRECTABLE_PROJECTILE = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("redirectable_projectile"));
    public static readonly TagKey<EntityType<object>> BOAT = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("boat"));
    public static readonly TagKey<EntityType<object>> CAN_EQUIP_SADDLE = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("can_equip_saddle"));
    public static readonly TagKey<EntityType<object>> CAN_EQUIP_HARNESS = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("can_equip_harness"));
    public static readonly TagKey<EntityType<object>> CAN_WEAR_HORSE_ARMOR = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("can_wear_horse_armor"));
    public static readonly TagKey<EntityType<object>> CAN_WEAR_NAUTILUS_ARMOR = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("can_wear_nautilus_armor"));
    public static readonly TagKey<EntityType<object>> FOLLOWABLE_FRIENDLY_MOBS = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("followable_friendly_mobs"));
    public static readonly TagKey<EntityType<object>> CANNOT_BE_PUSHED_ONTO_BOATS = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("cannot_be_pushed_onto_boats"));
    public static readonly TagKey<EntityType<object>> ACCEPTS_IRON_GOLEM_GIFT = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("accepts_iron_golem_gift"));
    public static readonly TagKey<EntityType<object>> CANDIDATE_FOR_IRON_GOLEM_GIFT = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("candidate_for_iron_golem_gift"));
    public static readonly TagKey<EntityType<object>> NAUTILUS_HOSTILES = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("nautilus_hostiles"));
    public static readonly TagKey<EntityType<object>> CAN_FLOAT_WHILE_RIDDEN = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("can_float_while_ridden"));
    public static readonly TagKey<EntityType<object>> CANNOT_BE_AGE_LOCKED = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("cannot_be_age_locked"));
    public static readonly TagKey<EntityType<object>> NOT_AFFECTED_BY_GEYSERS = TagKey<EntityType<object>>.Create(Registries.ENTITY_TYPE, Identifier.WithDefaultNamespace("not_affected_by_geysers"));
}
