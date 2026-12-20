using NacreCraft.Codec;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Registry;
using EntityAttributeType = NacreCraft.Registry.EntityAttribute.Attribute;
using EntityAttributeModifier = NacreCraft.Registry.EntityAttribute.AttributeModifier;
using EntityAttributeOperation = NacreCraft.Registry.EntityAttribute.AttributeOperation;
using GameFloatProvider = NacreCraft.Game.World.Level.LevelGen.FloatProvider;

namespace NacreCraft.Game.World.Entity;

//SulfurCubeArchetype a data-driven sulfur cube behaviour preset, maps to vanilla net.minecraft.world.entity.SulfurCubeArchetype
//Carries the swallowable items, attribute modifiers, buoyancy, explosion/contact damage and knockback/sound settings
public sealed record SulfurCubeArchetype(
    HolderSet<Item> items,
    IReadOnlyList<SulfurCubeArchetype.AttributeEntry> attributeModifiers,
    bool buoyant,
    Optional<SulfurCubeArchetype.ExplosionData> explosion,
    Optional<SulfurCubeArchetype.ContactDamage> contactDamage,
    SulfurCubeArchetype.KnockbackModifiers knockbackModifiers,
    SulfurCubeArchetype.SoundSettings soundSettings) : NacreCraft.Registry.SulfurCubeArchetype
{
    //DirectCodec persistence codec, maps to vanilla SulfurCubeArchetype.DIRECT_CODEC
    public static readonly Codec<SulfurCubeArchetype> DirectCodec =
        RecordCodecBuilder.Of7<SulfurCubeArchetype, HolderSet<Item>, IReadOnlyList<AttributeEntry>, bool,
            Optional<ExplosionData>, Optional<ContactDamage>, KnockbackModifiers, SoundSettings>(
            HolderSetCodecs.ItemSet.FieldOf("items")
                .ForGetter<SulfurCubeArchetype, HolderSet<Item>>(archetype => archetype.items),
            AttributeEntry.Codec.ListOf().FieldOf("attribute_modifiers")
                .ForGetter<SulfurCubeArchetype, IReadOnlyList<AttributeEntry>>(archetype => archetype.attributeModifiers),
            Codecs.Bool.OptionalFieldOf("buoyant", false)
                .ForGetter<SulfurCubeArchetype, bool>(archetype => archetype.buoyant),
            ExplosionData.Codec.OptionalFieldOf("explosion")
                .ForGetter<SulfurCubeArchetype, Optional<ExplosionData>>(archetype => archetype.explosion),
            ContactDamage.Codec.OptionalFieldOf("contact_damage")
                .ForGetter<SulfurCubeArchetype, Optional<ContactDamage>>(archetype => archetype.contactDamage),
            KnockbackModifiers.Codec.FieldOf("knockback_modifiers")
                .ForGetter<SulfurCubeArchetype, KnockbackModifiers>(archetype => archetype.knockbackModifiers),
            SoundSettings.Codec.FieldOf("sound_settings")
                .ForGetter<SulfurCubeArchetype, SoundSettings>(archetype => archetype.soundSettings),
            (items, modifiers, buoyant, explosion, contactDamage, knockback, soundSettings) =>
                new SulfurCubeArchetype(items, modifiers, buoyant, explosion, contactDamage, knockback, soundSettings));

    //DefaultKnockbackModifiers fallback knockback when an archetype omits values, maps to vanilla DEFAULT_KNOCKBACK_MODIFIERS
    public static readonly KnockbackModifiers DefaultKnockbackModifiers = new(0.33f, 0.06f);

    //DefaultSoundSettings fallback regular cube hit/push sounds, maps to vanilla DEFAULT_SOUND_SETTINGS
    public static readonly SoundSettings DefaultSoundSettings = new(
        SoundHolder("entity.sulfur_cube.regular.hit"),
        SoundHolder("entity.sulfur_cube.regular.push"), 0.2f, 0.5f);

    private static Holder<SoundEvent> SoundHolder(string path)
        => BuiltInRegistries.SOUND_EVENT.GetOrCreateHolder(Identifier.WithDefaultNamespace(path));

    //KnockbackModifiers knockback powers, maps to vanilla SulfurCubeArchetype.KnockbackModifiers
    public sealed record KnockbackModifiers(float HorizontalPower, float VerticalPower)
    {
        public static readonly Codec<KnockbackModifiers> Codec =
            RecordCodecBuilder.Of2<KnockbackModifiers, float, float>(
                Codecs.Float.FieldOf("horizontal_power")
                    .ForGetter<KnockbackModifiers, float>(value => value.HorizontalPower),
                Codecs.Float.FieldOf("vertical_power")
                    .ForGetter<KnockbackModifiers, float>(value => value.VerticalPower),
                (horizontalPower, verticalPower) => new KnockbackModifiers(horizontalPower, verticalPower));
    }

    //SoundSettings push/hit sounds and thresholds, maps to vanilla SulfurCubeArchetype.SoundSettings
    public sealed record SoundSettings(Holder<SoundEvent> HitSound, Holder<SoundEvent> PushSound,
        float PushSoundImpulseThreshold, float PushSoundCooldown)
    {
        public static readonly Codec<SoundSettings> Codec =
            RecordCodecBuilder.Of4<SoundSettings, Holder<SoundEvent>, Holder<SoundEvent>, float, float>(
                HolderSetCodecs.SoundEventRef.FieldOf("hit_sound")
                    .ForGetter<SoundSettings, Holder<SoundEvent>>(value => value.HitSound),
                HolderSetCodecs.SoundEventRef.FieldOf("push_sound")
                    .ForGetter<SoundSettings, Holder<SoundEvent>>(value => value.PushSound),
                Codecs.Float.FieldOf("push_sound_impulse_threshold")
                    .ForGetter<SoundSettings, float>(value => value.PushSoundImpulseThreshold),
                Codecs.Float.FieldOf("push_sound_cooldown")
                    .ForGetter<SoundSettings, float>(value => value.PushSoundCooldown),
                (hitSound, pushSound, threshold, cooldown) =>
                    new SoundSettings(hitSound, pushSound, threshold, cooldown));
    }

    //AttributeEntry one attribute modifier applied by the archetype, maps to vanilla SulfurCubeArchetype.AttributeEntry
    public sealed record AttributeEntry(Holder<EntityAttributeType> Attribute, EntityAttributeModifier Modifier)
    {
        public static readonly Codec<AttributeEntry> Codec =
            RecordCodecBuilder.Of2<AttributeEntry, Holder<EntityAttributeType>, EntityAttributeModifier>(
                HolderSetCodecs.AttributeRef.FieldOf("attribute")
                    .ForGetter<AttributeEntry, Holder<EntityAttributeType>>(entry => entry.Attribute),
                EntityAttributeModifier.MapCodec.FieldOf("modifier")
                    .ForGetter<AttributeEntry, EntityAttributeModifier>(entry => entry.Modifier),
                (attribute, modifier) => new AttributeEntry(attribute, modifier));

        //Add builds a modifier that adds the amount, maps to vanilla AttributeEntry.add
        public static AttributeEntry Add(Holder<EntityAttributeType> attribute, double amount,
            ResourceKey<NacreCraft.Registry.SulfurCubeArchetype> archetype)
        {
            var attributePath = attribute.UnwrapKey()?.Identifier.Path ?? "unknown";
            return new AttributeEntry(attribute, new EntityAttributeModifier(
                Identifier.WithDefaultNamespace($"{archetype.Identifier.Path}_add_{attributePath}"), amount,
                EntityAttributeOperation.AddValue));
        }

        //Multiply builds a modifier that multiplies the total by amount, maps to vanilla AttributeEntry.multiply
        public static AttributeEntry Multiply(Holder<EntityAttributeType> attribute, double amount,
            ResourceKey<NacreCraft.Registry.SulfurCubeArchetype> archetype)
        {
            var attributePath = attribute.UnwrapKey()?.Identifier.Path ?? "unknown";
            return new AttributeEntry(attribute, new EntityAttributeModifier(
                Identifier.WithDefaultNamespace($"{archetype.Identifier.Path}_mul_{attributePath}"), amount - 1.0,
                EntityAttributeOperation.AddMultipliedTotal));
        }
    }

    //ExplosionData explosion parameters for explosive archetypes, maps to vanilla SulfurCubeArchetype.ExplosionData
    public sealed record ExplosionData(int Power, bool CausesFire, int Fuse)
    {
        public static readonly Codec<ExplosionData> Codec =
            RecordCodecBuilder.Of3<ExplosionData, int, bool, int>(
                Codecs.Int.FieldOf("power").ForGetter<ExplosionData, int>(value => value.Power),
                Codecs.Bool.FieldOf("causes_fire").ForGetter<ExplosionData, bool>(value => value.CausesFire),
                Codecs.Int.FieldOf("fuse").ForGetter<ExplosionData, int>(value => value.Fuse),
                (power, causesFire, fuse) => new ExplosionData(power, causesFire, fuse));
    }

    //ContactDamage damage applied when the cube contacts an entity, maps to vanilla SulfurCubeArchetype.ContactDamage
    public sealed record ContactDamage(Holder<DamageType> DamageType, GameFloatProvider Amount, bool AttributeToSource)
    {
        public static readonly Codec<ContactDamage> Codec =
            RecordCodecBuilder.Of3<ContactDamage, Holder<DamageType>, GameFloatProvider, bool>(
                HolderSetCodecs.DamageTypeRef.FieldOf("damage_type")
                    .ForGetter<ContactDamage, Holder<DamageType>>(value => value.DamageType),
                FloatProviders.ValidatedCodec(0.0f).FieldOf("amount")
                    .ForGetter<ContactDamage, GameFloatProvider>(value => value.Amount),
                Codecs.Bool.FieldOf("attribute_to_source")
                    .ForGetter<ContactDamage, bool>(value => value.AttributeToSource),
                (damageType, amount, attributeToSource) => new ContactDamage(damageType, amount, attributeToSource));
    }
}
