using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//DamageTypeTagsProvider generates vanilla DamageType tags, maps to net.minecraft.data.tags.DamageTypeTagsProvider
public sealed class DamageTypeTagsProvider : TagsProvider<DamageType>
{
    public DamageTypeTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.DAMAGE_TYPE, lookupProvider)
    {
    }

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("damages_helmet")).Add(CreateKey("falling_anvil"), CreateKey("falling_block"), CreateKey("falling_stalactite"));
        Tag(CreateTag("bypasses_armor")).Add(CreateKey("on_fire"), CreateKey("in_wall"), CreateKey("cramming"), CreateKey("drown"), CreateKey("fly_into_wall"), CreateKey("generic"), CreateKey("wither"), CreateKey("dragon_breath"), CreateKey("starve"), CreateKey("fall"), CreateKey("ender_pearl"), CreateKey("freeze"), CreateKey("stalagmite"), CreateKey("magic"), CreateKey("indirect_magic"), CreateKey("fell_out_of_world"), CreateKey("generic_kill"), CreateKey("sonic_boom"), CreateKey("outside_border"));
        Tag(CreateTag("bypasses_shield")).AddTag(CreateTag("bypasses_armor")).Add(CreateKey("cactus"), CreateKey("campfire"), CreateKey("dry_out"), CreateKey("falling_anvil"), CreateKey("falling_stalactite"), CreateKey("hot_floor"), CreateKey("sulfur_cube_hot"), CreateKey("in_fire"), CreateKey("lava"), CreateKey("lightning_bolt"), CreateKey("sweet_berry_bush"));
        Tag(CreateTag("bypasses_invulnerability")).Add(CreateKey("fell_out_of_world"), CreateKey("generic_kill"));
        Tag(CreateTag("bypasses_effects")).Add(CreateKey("starve"));
        Tag(CreateTag("bypasses_resistance")).Add(CreateKey("fell_out_of_world"), CreateKey("generic_kill"));
        Tag(CreateTag("bypasses_enchantments")).Add(CreateKey("sonic_boom"));
        Tag(CreateTag("is_fire")).Add(CreateKey("in_fire"), CreateKey("campfire"), CreateKey("on_fire"), CreateKey("lava"), CreateKey("hot_floor"), CreateKey("sulfur_cube_hot"), CreateKey("unattributed_fireball"), CreateKey("fireball"));
        Tag(CreateTag("is_projectile")).Add(CreateKey("arrow"), CreateKey("trident"), CreateKey("mob_projectile"), CreateKey("unattributed_fireball"), CreateKey("fireball"), CreateKey("wither_skull"), CreateKey("thrown"), CreateKey("wind_charge"));
        Tag(CreateTag("witch_resistant_to")).Add(CreateKey("magic"), CreateKey("indirect_magic"), CreateKey("sonic_boom"), CreateKey("thorns"));
        Tag(CreateTag("is_explosion")).Add(CreateKey("fireworks"), CreateKey("explosion"), CreateKey("player_explosion"), CreateKey("bad_respawn_point"));
        Tag(CreateTag("is_fall")).Add(CreateKey("fall"), CreateKey("ender_pearl"), CreateKey("stalagmite"));
        Tag(CreateTag("is_drowning")).Add(CreateKey("drown"));
        Tag(CreateTag("is_freezing")).Add(CreateKey("freeze"));
        Tag(CreateTag("is_lightning")).Add(CreateKey("lightning_bolt"));
        Tag(CreateTag("no_anger")).Add(CreateKey("mob_attack_no_aggro"));
        Tag(CreateTag("no_impact")).Add(CreateKey("drown"));
        Tag(CreateTag("always_most_significant_fall")).Add(CreateKey("fell_out_of_world"));
        Tag(CreateTag("wither_immune_to")).Add(CreateKey("drown"));
        Tag(CreateTag("sulfur_cube_with_block_immune_to")).Add(CreateKey("arrow"), CreateKey("cactus"), CreateKey("dry_out"), CreateKey("fall"), CreateKey("falling_anvil"), CreateKey("falling_block"), CreateKey("falling_stalactite"), CreateKey("freeze"), CreateKey("mace_smash"), CreateKey("hot_floor"), CreateKey("mob_attack"), CreateKey("mob_attack_no_aggro"), CreateKey("mob_projectile"), CreateKey("player_attack"), CreateKey("spear"), CreateKey("spit"), CreateKey("stalagmite"), CreateKey("sting"), CreateKey("sulfur_cube_hot"), CreateKey("sweet_berry_bush"), CreateKey("thrown"), CreateKey("trident"), CreateKey("wind_charge")).AddTag(CreateTag("is_explosion"));
        Tag(CreateTag("ignites_armor_stands")).Add(CreateKey("in_fire"), CreateKey("campfire"));
        Tag(CreateTag("burns_armor_stands")).Add(CreateKey("on_fire"));
        Tag(CreateTag("avoids_guardian_thorns")).Add(CreateKey("magic"), CreateKey("thorns")).AddTag(CreateTag("is_explosion"));
        Tag(CreateTag("always_triggers_silverfish")).Add(CreateKey("magic"));
        Tag(CreateTag("always_hurts_ender_dragons")).AddTag(CreateTag("is_explosion"));
        Tag(CreateTag("no_knockback")).Add(CreateKey("explosion"), CreateKey("player_explosion"), CreateKey("bad_respawn_point"), CreateKey("in_fire"), CreateKey("lightning_bolt"), CreateKey("on_fire"), CreateKey("lava"), CreateKey("hot_floor"), CreateKey("sulfur_cube_hot"), CreateKey("in_wall"), CreateKey("cramming"), CreateKey("drown"), CreateKey("starve"), CreateKey("cactus"), CreateKey("fall"), CreateKey("ender_pearl"), CreateKey("fly_into_wall"), CreateKey("fell_out_of_world"), CreateKey("generic"), CreateKey("magic"), CreateKey("wither"), CreateKey("dragon_breath"), CreateKey("dry_out"), CreateKey("sweet_berry_bush"), CreateKey("freeze"), CreateKey("stalagmite"), CreateKey("outside_border"), CreateKey("generic_kill"), CreateKey("campfire"), CreateKey("spear"));
        Tag(CreateTag("always_kills_armor_stands")).Add(CreateKey("arrow"), CreateKey("trident"), CreateKey("fireball"), CreateKey("wither_skull"), CreateKey("wind_charge"));
        Tag(CreateTag("can_break_armor_stand")).Add(CreateKey("player_explosion")).AddTag(CreateTag("is_player_attack"));
        Tag(CreateTag("bypasses_wolf_armor")).AddTag(CreateTag("bypasses_invulnerability")).Add(CreateKey("cramming"), CreateKey("drown"), CreateKey("dry_out"), CreateKey("freeze"), CreateKey("in_wall"), CreateKey("indirect_magic"), CreateKey("magic"), CreateKey("outside_border"), CreateKey("starve"), CreateKey("thorns"), CreateKey("wither"));
        Tag(CreateTag("is_player_attack")).Add(CreateKey("player_attack"), CreateKey("spear"), CreateKey("mace_smash"));
        Tag(CreateTag("burn_from_stepping")).Add(CreateKey("campfire"), CreateKey("hot_floor"), CreateKey("sulfur_cube_hot"));
        Tag(CreateTag("panic_environmental_causes")).Add(CreateKey("cactus"), CreateKey("freeze"), CreateKey("hot_floor"), CreateKey("sulfur_cube_hot"), CreateKey("in_fire"), CreateKey("lava"), CreateKey("lightning_bolt"), CreateKey("on_fire"));
        Tag(CreateTag("panic_causes")).AddTag(CreateTag("panic_environmental_causes")).Add(CreateKey("arrow"), CreateKey("dragon_breath"), CreateKey("explosion"), CreateKey("fireball"), CreateKey("fireworks"), CreateKey("indirect_magic"), CreateKey("magic"), CreateKey("mob_attack"), CreateKey("mob_projectile"), CreateKey("player_explosion"), CreateKey("sonic_boom"), CreateKey("sting"), CreateKey("thrown"), CreateKey("trident"), CreateKey("unattributed_fireball"), CreateKey("wind_charge"), CreateKey("wither"), CreateKey("wither_skull")).AddTag(CreateTag("is_player_attack"));
        Tag(CreateTag("is_mace_smash")).Add(CreateKey("mace_smash"));
    }
}
