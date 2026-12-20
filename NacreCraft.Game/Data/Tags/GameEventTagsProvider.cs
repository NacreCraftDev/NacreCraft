using NacreCraft.Game.Data;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//GameEventTagsProvider generates the vanilla game event tags, maps to net.minecraft.data.tags.GameEventTagsProvider
public sealed class GameEventTagsProvider : TagsProvider<GameEvent>
{
    private static readonly ResourceKey<GameEvent>[] VibrationsExceptFlap =
    {
        Key("block_attach"), Key("block_change"), Key("block_close"), Key("block_destroy"), Key("block_detach"),
        Key("block_open"), Key("block_place"), Key("block_activate"), Key("block_deactivate"), Key("bounce"),
        Key("container_close"), Key("container_open"), Key("drink"), Key("eat"), Key("elytra_glide"),
        Key("entity_damage"), Key("entity_die"), Key("entity_dismount"), Key("entity_interact"),
        Key("entity_mount"), Key("entity_place"), Key("entity_action"), Key("equip"), Key("explode"),
        Key("fluid_pickup"), Key("fluid_place"), Key("hit_ground"), Key("instrument_play"),
        Key("item_interact_finish"), Key("lightning_strike"), Key("note_block_play"), Key("prime_fuse"),
        Key("projectile_land"), Key("projectile_shoot"), Key("shear"), Key("splash"), Key("step"),
        Key("swim"), Key("teleport"), Key("unequip"),
    };

    private static readonly ResourceKey<GameEvent>[] ResonanceKeys =
        Enumerable.Range(1, 15).Select(index => Key("resonate_" + index)).ToArray();

    public GameEventTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.GAME_EVENT, lookupProvider)
    {
    }

    private static ResourceKey<GameEvent> Key(string path)
        => ResourceKey<GameEvent>.Create(Registries.GAME_EVENT, Identifier.WithDefaultNamespace(path));

    protected override void AddTags(HolderLookupProvider registries)
    {
        Tag(CreateTag("vibrations")).AddAll(VibrationsExceptFlap).AddAll(ResonanceKeys).Add(Key("flap"));
        Tag(CreateTag("shrieker_can_listen")).Add(Key("sculk_sensor_tendrils_clicking"));
        Tag(CreateTag("warden_can_listen")).AddAll(VibrationsExceptFlap).AddAll(ResonanceKeys)
            .Add(Key("shriek")).AddTag(CreateTag("shrieker_can_listen"));
        Tag(CreateTag("ignore_vibrations_sneaking"))
            .Add(Key("hit_ground"), Key("projectile_shoot"), Key("step"), Key("swim"),
                Key("item_interact_start"), Key("item_interact_finish"));
        Tag(CreateTag("allay_can_listen")).Add(Key("note_block_play"));
    }
}
