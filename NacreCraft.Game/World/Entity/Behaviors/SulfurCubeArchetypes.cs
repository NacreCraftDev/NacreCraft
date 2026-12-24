using NacreCraft.Codec;
using NacreCraft.Game.Data.WorldGen;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using EntityAttributeType = NacreCraft.Registry.EntityAttribute.Attribute;

namespace NacreCraft.Game.World.Entity;

//SulfurCubeArchetypes the built-in sulfur cube archetype presets, maps to vanilla net.minecraft.world.entity.SulfurCubeArchetypes
//Each preset carries its swallowable item tag, movement attribute modifiers, buoyancy and the default knockback/sound settings
public static class SulfurCubeArchetypes
{
    public static readonly ResourceKey<NacreCraft.Registry.SulfurCubeArchetype> Regular = CreateKey("regular");
    public static readonly ResourceKey<NacreCraft.Registry.SulfurCubeArchetype> Bouncy = CreateKey("bouncy");
    public static readonly ResourceKey<NacreCraft.Registry.SulfurCubeArchetype> SlowBouncy = CreateKey("slow_bouncy");
    public static readonly ResourceKey<NacreCraft.Registry.SulfurCubeArchetype> SlowFlat = CreateKey("slow_flat");
    public static readonly ResourceKey<NacreCraft.Registry.SulfurCubeArchetype> FastFlat = CreateKey("fast_flat");
    public static readonly ResourceKey<NacreCraft.Registry.SulfurCubeArchetype> Light = CreateKey("light");
    public static readonly ResourceKey<NacreCraft.Registry.SulfurCubeArchetype> FastSliding = CreateKey("fast_sliding");
    public static readonly ResourceKey<NacreCraft.Registry.SulfurCubeArchetype> SlowSliding = CreateKey("slow_sliding");
    public static readonly ResourceKey<NacreCraft.Registry.SulfurCubeArchetype> HighResistance = CreateKey("high_resistance");
    public static readonly ResourceKey<NacreCraft.Registry.SulfurCubeArchetype> Sticky = CreateKey("sticky");
    public static readonly ResourceKey<NacreCraft.Registry.SulfurCubeArchetype> Explosive = CreateKey("explosive");
    public static readonly ResourceKey<NacreCraft.Registry.SulfurCubeArchetype> Hot = CreateKey("hot");

    private static readonly ResourceKey<NacreCraft.Registry.SulfurCubeArchetype>[] All =
    {
        Regular, Bouncy, SlowBouncy, SlowFlat, FastFlat, Light, FastSliding, SlowSliding, HighResistance, Sticky,
        Explosive, Hot,
    };

    //Bootstrap registers every archetype, maps to vanilla bootstrap
    public static void Bootstrap(BootstrapContext<NacreCraft.Registry.SulfurCubeArchetype> context)
    {
        Register(context, Regular, "sulfur_cube_archetype_regular", 1f, 0.5f, 0.3f, 0.1f, true,
            Optional<SulfurCubeArchetype.ExplosionData>.Empty(),
            Optional<SulfurCubeArchetype.ContactDamage>.Empty(),
            0.4125f, 0.09f, "regular", 0.2f, 0.5f);
        Register(context, Bouncy, "sulfur_cube_archetype_bouncy", 2f, 0.9f, 0.3f, 0.01f, true,
            Optional<SulfurCubeArchetype.ExplosionData>.Empty(),
            Optional<SulfurCubeArchetype.ContactDamage>.Empty(),
            0.4125f, 0.105f, "bouncy", 0.3f, 0.7f);
        Register(context, SlowBouncy, "sulfur_cube_archetype_slow_bouncy", -0.4f, 0.6f, 0.3f, 0.05f, false,
            Optional<SulfurCubeArchetype.ExplosionData>.Empty(),
            Optional<SulfurCubeArchetype.ContactDamage>.Empty(),
            0.4125f, 0.24f, "slow_bouncy", 0.05f, 0.5f);
        Register(context, SlowFlat, "sulfur_cube_archetype_slow_flat", -0.5f, 0.4f, 0.4f, 0.1f, false,
            Optional<SulfurCubeArchetype.ExplosionData>.Empty(),
            Optional<SulfurCubeArchetype.ContactDamage>.Empty(),
            0.4125f, 0.105f, "slow_flat", 0.03f, 0.9f);
        Register(context, FastFlat, "sulfur_cube_archetype_fast_flat", 1f, 0.5f, 0.2f, 0.01f, false,
            Optional<SulfurCubeArchetype.ExplosionData>.Empty(),
            Optional<SulfurCubeArchetype.ContactDamage>.Empty(),
            0.9125f, 0.09f, "fast_flat", 0.03f, 0.9f);
        Register(context, Light, "sulfur_cube_archetype_light", 1f, 1f, 0.3f, 1.8f, true,
            Optional<SulfurCubeArchetype.ExplosionData>.Empty(),
            Optional<SulfurCubeArchetype.ContactDamage>.Empty(),
            0.4125f, 0.18f, "light", 0.2f, 0.7f);
        Register(context, FastSliding, "sulfur_cube_archetype_fast_sliding", -0.5f, 0.1f, 0.05f, 0.01f, false,
            Optional<SulfurCubeArchetype.ExplosionData>.Empty(),
            Optional<SulfurCubeArchetype.ContactDamage>.Empty(),
            0.6625f, 0.09f, "fast_sliding", 0.05f, 1.0f);
        Register(context, SlowSliding, "sulfur_cube_archetype_slow_sliding", -0.8f, 0.1f, 0.05f, 0.01f, false,
            Optional<SulfurCubeArchetype.ExplosionData>.Empty(),
            Optional<SulfurCubeArchetype.ContactDamage>.Empty(),
            0.4125f, 0.09f, "slow_sliding", 0.02f, 1.0f);
        Register(context, Sticky, "sulfur_cube_archetype_sticky", 2f, 0f, 2f, 0.01f, false,
            Optional<SulfurCubeArchetype.ExplosionData>.Empty(),
            Optional<SulfurCubeArchetype.ContactDamage>.Empty(),
            0.4125f, 0.09f, "sticky", 0.05f, 0.5f);
        Register(context, HighResistance, "sulfur_cube_archetype_high_resistance", -0.7f, 0.2f, 1f, 0.01f, false,
            Optional<SulfurCubeArchetype.ExplosionData>.Empty(),
            Optional<SulfurCubeArchetype.ContactDamage>.Empty(),
            0.4125f, 0.09f, "high_resistance", 0.03f, 0.7f);
        Register(context, Explosive, "sulfur_cube_archetype_explosive", 1f, 0.5f, 0.3f, 0.3f, true,
            Optional<SulfurCubeArchetype.ExplosionData>.Of(new SulfurCubeArchetype.ExplosionData(3, false, 120)),
            Optional<SulfurCubeArchetype.ContactDamage>.Empty(),
            0.4125f, 0.09f, "explosive", 0.1f, 0.7f);
        var hotDamage = BuiltInRegistries.DAMAGE_TYPE.GetOrCreateHolder(
            DamageTypes.SULFUR_CUBE_HOT.Identifier);
        Register(context, Hot, "sulfur_cube_archetype_hot", 1f, 0.5f, 0.3f, 0.1f, true,
            Optional<SulfurCubeArchetype.ExplosionData>.Empty(),
            Optional<SulfurCubeArchetype.ContactDamage>.Of(new SulfurCubeArchetype.ContactDamage(
                hotDamage, NacreCraft.Game.World.Level.LevelGen.ConstantFloat.Of(1f), false)),
            0.4125f, 0.09f, "hot", 0.2f, 0.7f);
    }

    private static void Register(BootstrapContext<NacreCraft.Registry.SulfurCubeArchetype> context,
        ResourceKey<NacreCraft.Registry.SulfurCubeArchetype> key, string tagName, float speed, float bounce,
        float friction, float drag, bool floats,
        Optional<SulfurCubeArchetype.ExplosionData> explosion,
        Optional<SulfurCubeArchetype.ContactDamage> contactDamage,
        float horizontalKnockback, float verticalKnockback, string soundName,
        float pushSoundThreshold, float pushSoundCooldown)
    {
        var tag = TagKey<Item>.Create(Registries.ITEM,
            Identifier.WithDefaultNamespace("sulfur_cube_archetype/" + key.Identifier.Path));
        var items = BuiltInRegistries.ITEM.GetOrCreate(tag);
        var attributes = new List<SulfurCubeArchetype.AttributeEntry>
        {
            SulfurCubeArchetype.AttributeEntry.Add(Attribute("knockback_resistance"), -speed, key),
            SulfurCubeArchetype.AttributeEntry.Add(Attribute("explosion_knockback_resistance"), -speed, key),
            SulfurCubeArchetype.AttributeEntry.Add(Attribute("bounciness"), bounce, key),
            SulfurCubeArchetype.AttributeEntry.Multiply(Attribute("friction_modifier"), friction, key),
            SulfurCubeArchetype.AttributeEntry.Multiply(Attribute("air_drag_modifier"), drag, key),
        };
        var soundSettings = new SulfurCubeArchetype.SoundSettings(
            SoundHolder($"entity.sulfur_cube.{soundName}.hit"),
            SoundHolder($"entity.sulfur_cube.{soundName}.push"),
            pushSoundThreshold, pushSoundCooldown);
        context.Register(key, new SulfurCubeArchetype(items, attributes, floats,
            explosion, contactDamage,
            new SulfurCubeArchetype.KnockbackModifiers(horizontalKnockback, verticalKnockback),
            soundSettings));
    }

    private static Holder<SoundEvent> SoundHolder(string path)
        => BuiltInRegistries.SOUND_EVENT.GetOrCreateHolder(Identifier.WithDefaultNamespace(path));

    private static Holder<EntityAttributeType> Attribute(string path)
        => BuiltInRegistries.ATTRIBUTE.GetOrCreateHolder(Identifier.WithDefaultNamespace(path));

    private static ResourceKey<NacreCraft.Registry.SulfurCubeArchetype> CreateKey(string name)
        => ResourceKey<NacreCraft.Registry.SulfurCubeArchetype>.Create(Registries.SULFUR_CUBE_ARCHETYPE,
            Identifier.WithDefaultNamespace(name));
}
