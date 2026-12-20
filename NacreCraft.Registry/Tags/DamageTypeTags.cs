namespace NacreCraft.Registry;

//DamageTypeTags built-in tag keys, maps to vanilla net.minecraft.tags.DamageTypeTags
public static class DamageTypeTags
{
    public static readonly TagKey<DamageType> DAMAGES_HELMET = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("damages_helmet"));
    public static readonly TagKey<DamageType> BYPASSES_ARMOR = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("bypasses_armor"));
    public static readonly TagKey<DamageType> BYPASSES_SHIELD = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("bypasses_shield"));
    public static readonly TagKey<DamageType> BYPASSES_INVULNERABILITY = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("bypasses_invulnerability"));
    public static readonly TagKey<DamageType> BYPASSES_COOLDOWN = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("bypasses_cooldown"));
    public static readonly TagKey<DamageType> BYPASSES_EFFECTS = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("bypasses_effects"));
    public static readonly TagKey<DamageType> BYPASSES_RESISTANCE = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("bypasses_resistance"));
    public static readonly TagKey<DamageType> BYPASSES_ENCHANTMENTS = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("bypasses_enchantments"));
    public static readonly TagKey<DamageType> IS_FIRE = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("is_fire"));
    public static readonly TagKey<DamageType> IS_PROJECTILE = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("is_projectile"));
    public static readonly TagKey<DamageType> WITCH_RESISTANT_TO = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("witch_resistant_to"));
    public static readonly TagKey<DamageType> IS_EXPLOSION = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("is_explosion"));
    public static readonly TagKey<DamageType> IS_FALL = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("is_fall"));
    public static readonly TagKey<DamageType> IS_DROWNING = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("is_drowning"));
    public static readonly TagKey<DamageType> IS_FREEZING = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("is_freezing"));
    public static readonly TagKey<DamageType> IS_LIGHTNING = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("is_lightning"));
    public static readonly TagKey<DamageType> NO_ANGER = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("no_anger"));
    public static readonly TagKey<DamageType> NO_IMPACT = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("no_impact"));
    public static readonly TagKey<DamageType> ALWAYS_MOST_SIGNIFICANT_FALL = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("always_most_significant_fall"));
    public static readonly TagKey<DamageType> WITHER_IMMUNE_TO = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("wither_immune_to"));
    public static readonly TagKey<DamageType> SULFUR_CUBE_WITH_BLOCK_IMMUNE_TO = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("sulfur_cube_with_block_immune_to"));
    public static readonly TagKey<DamageType> IGNITES_ARMOR_STANDS = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("ignites_armor_stands"));
    public static readonly TagKey<DamageType> BURNS_ARMOR_STANDS = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("burns_armor_stands"));
    public static readonly TagKey<DamageType> AVOIDS_GUARDIAN_THORNS = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("avoids_guardian_thorns"));
    public static readonly TagKey<DamageType> ALWAYS_TRIGGERS_SILVERFISH = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("always_triggers_silverfish"));
    public static readonly TagKey<DamageType> ALWAYS_HURTS_ENDER_DRAGONS = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("always_hurts_ender_dragons"));
    public static readonly TagKey<DamageType> NO_KNOCKBACK = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("no_knockback"));
    public static readonly TagKey<DamageType> ALWAYS_KILLS_ARMOR_STANDS = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("always_kills_armor_stands"));
    public static readonly TagKey<DamageType> CAN_BREAK_ARMOR_STAND = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("can_break_armor_stand"));
    public static readonly TagKey<DamageType> BYPASSES_WOLF_ARMOR = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("bypasses_wolf_armor"));
    public static readonly TagKey<DamageType> IS_PLAYER_ATTACK = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("is_player_attack"));
    public static readonly TagKey<DamageType> BURN_FROM_STEPPING = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("burn_from_stepping"));
    public static readonly TagKey<DamageType> PANIC_CAUSES = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("panic_causes"));
    public static readonly TagKey<DamageType> PANIC_ENVIRONMENTAL_CAUSES = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("panic_environmental_causes"));
    public static readonly TagKey<DamageType> IS_MACE_SMASH = TagKey<DamageType>.Create(Registries.DAMAGE_TYPE, Identifier.WithDefaultNamespace("mace_smash"));
}
