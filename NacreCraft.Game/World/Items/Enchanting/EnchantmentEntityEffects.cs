using NacreCraft.Codec;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level.GameEvents;
using NacreCraft.Game.World.Particle;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;
using NacreCraft.Registry.State;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Items.Enchanting;

//EnchantmentEffectContext what an entity effect may read while it runs
//Level, item and entity stay loosely typed here: the concrete types live in the storage and entity layers, and the
//effect table only needs to decode before those layers exist
public readonly record struct EnchantmentEffectContext(
    object Level, int EnchantmentLevel, object? Item, object Entity, object Position);

//EnchantmentEntityEffect base for effects that run against an entity, maps to vanilla EnchantmentEntityEffect
public abstract record EnchantmentEntityEffect : EnchantmentLocationBasedEffect
{
    //Apply runs the effect, maps to vanilla apply
    public abstract void Apply(in EnchantmentEffectContext context);

    //Vanilla entity effects treat a block change as a plain apply, maps to the default onChangedBlock
    public override void OnChangedBlock(in EnchantmentEffectContext context, bool becameActive) => Apply(context);
}

//AllOfEntityEffects runs a list of entity effects in order, maps to vanilla AllOf.EntityEffects
public sealed record AllOfEntityEffects(IReadOnlyList<EnchantmentEntityEffect> Effects) : EnchantmentEntityEffect
{
    public static readonly MapCodec<AllOfEntityEffects> Codec =
        RecordCodecBuilder.Of1<AllOfEntityEffects, IReadOnlyList<EnchantmentEntityEffect>>(
            EnchantmentEntityEffectCodec.Instance.ListOf().FieldOf("effects")
                .ForGetter<AllOfEntityEffects, IReadOnlyList<EnchantmentEntityEffect>>(value => value.Effects),
            effects => new AllOfEntityEffects(effects));

    public override void Apply(in EnchantmentEffectContext context)
    {
        foreach (var effect in Effects) effect.Apply(context);
    }
}

//ApplyMobEffect applies one of a set of mob effects with a level based duration and amplifier
public sealed record ApplyMobEffect(HolderSet<NacreCraft.Registry.MobEffect> ToApply,
    NacreCraft.Registry.LevelBasedValue MinDuration, NacreCraft.Registry.LevelBasedValue MaxDuration,
    NacreCraft.Registry.LevelBasedValue MinAmplifier, NacreCraft.Registry.LevelBasedValue MaxAmplifier)
    : EnchantmentEntityEffect
{
    public static readonly MapCodec<ApplyMobEffect> Codec =
        RecordCodecBuilder.Of5<ApplyMobEffect, HolderSet<NacreCraft.Registry.MobEffect>,
            NacreCraft.Registry.LevelBasedValue, NacreCraft.Registry.LevelBasedValue,
            NacreCraft.Registry.LevelBasedValue, NacreCraft.Registry.LevelBasedValue>(
            HolderSetCodecs.MobEffectSet.FieldOf("to_apply")
                .ForGetter<ApplyMobEffect, HolderSet<NacreCraft.Registry.MobEffect>>(value => value.ToApply),
            LevelBasedValueCodec.Instance.FieldOf("min_duration")
                .ForGetter<ApplyMobEffect, NacreCraft.Registry.LevelBasedValue>(value => value.MinDuration),
            LevelBasedValueCodec.Instance.FieldOf("max_duration")
                .ForGetter<ApplyMobEffect, NacreCraft.Registry.LevelBasedValue>(value => value.MaxDuration),
            LevelBasedValueCodec.Instance.FieldOf("min_amplifier")
                .ForGetter<ApplyMobEffect, NacreCraft.Registry.LevelBasedValue>(value => value.MinAmplifier),
            LevelBasedValueCodec.Instance.FieldOf("max_amplifier")
                .ForGetter<ApplyMobEffect, NacreCraft.Registry.LevelBasedValue>(value => value.MaxAmplifier),
            (toApply, minDuration, maxDuration, minAmplifier, maxAmplifier) =>
                new ApplyMobEffect(toApply, minDuration, maxDuration, minAmplifier, maxAmplifier));

    public override void Apply(in EnchantmentEffectContext context)
    {
        //Needs the entity effect table, which arrives with the entity layer
    }
}

//ChangeItemDamage changes the durability of the item that carried the enchantment
public sealed record ChangeItemDamage(NacreCraft.Registry.LevelBasedValue Amount) : EnchantmentEntityEffect
{
    public static readonly MapCodec<ChangeItemDamage> Codec =
        RecordCodecBuilder.Of1<ChangeItemDamage, NacreCraft.Registry.LevelBasedValue>(
            LevelBasedValueCodec.Instance.FieldOf("amount")
                .ForGetter<ChangeItemDamage, NacreCraft.Registry.LevelBasedValue>(value => value.Amount),
            amount => new ChangeItemDamage(amount));

    public override void Apply(in EnchantmentEffectContext context)
    {
        //Needs item damage handling, which arrives with the item layer
    }
}

//DamageEntity hurts the target with a level based damage range
public sealed record DamageEntity(NacreCraft.Registry.LevelBasedValue MinDamage,
    NacreCraft.Registry.LevelBasedValue MaxDamage, string DamageType) : EnchantmentEntityEffect
{
    public static readonly MapCodec<DamageEntity> Codec =
        RecordCodecBuilder.Of3<DamageEntity, NacreCraft.Registry.LevelBasedValue, NacreCraft.Registry.LevelBasedValue,
            string>(
            LevelBasedValueCodec.Instance.FieldOf("min_damage")
                .ForGetter<DamageEntity, NacreCraft.Registry.LevelBasedValue>(value => value.MinDamage),
            LevelBasedValueCodec.Instance.FieldOf("max_damage")
                .ForGetter<DamageEntity, NacreCraft.Registry.LevelBasedValue>(value => value.MaxDamage),
            Codecs.String.FieldOf("damage_type").ForGetter<DamageEntity, string>(value => value.DamageType),
            (minDamage, maxDamage, damageType) => new DamageEntity(minDamage, maxDamage, damageType));

    public override void Apply(in EnchantmentEffectContext context)
    {
        //Needs the entity damage path, which arrives with the entity layer
    }
}

//Ignite sets the target on fire for a level based duration
public sealed record Ignite(NacreCraft.Registry.LevelBasedValue Duration) : EnchantmentEntityEffect
{
    public static readonly MapCodec<Ignite> Codec =
        RecordCodecBuilder.Of1<Ignite, NacreCraft.Registry.LevelBasedValue>(
            LevelBasedValueCodec.Instance.FieldOf("duration")
                .ForGetter<Ignite, NacreCraft.Registry.LevelBasedValue>(value => value.Duration),
            duration => new Ignite(duration));

    public override void Apply(in EnchantmentEffectContext context)
    {
        //Needs entity fire handling, which arrives with the entity layer
    }
}

//ApplyExhaustion adds exhaustion to a player
public sealed record ApplyExhaustion(NacreCraft.Registry.LevelBasedValue Amount) : EnchantmentEntityEffect
{
    public static readonly MapCodec<ApplyExhaustion> Codec =
        RecordCodecBuilder.Of1<ApplyExhaustion, NacreCraft.Registry.LevelBasedValue>(
            LevelBasedValueCodec.Instance.FieldOf("amount")
                .ForGetter<ApplyExhaustion, NacreCraft.Registry.LevelBasedValue>(value => value.Amount),
            amount => new ApplyExhaustion(amount));

    public override void Apply(in EnchantmentEffectContext context)
    {
        //Needs the player food path, which arrives with the player layer
    }
}

//PlaySound plays one of the listed sounds at the entity
public sealed record PlaySound(IReadOnlyList<Holder<SoundEvent>> SoundEvents,
    NacreCraft.Game.World.Level.LevelGen.FloatProvider Volume,
    NacreCraft.Game.World.Level.LevelGen.FloatProvider Pitch)
    : EnchantmentEntityEffect
{
    public static readonly MapCodec<PlaySound> Codec =
        RecordCodecBuilder.Of3<PlaySound, IReadOnlyList<Holder<SoundEvent>>,
            NacreCraft.Game.World.Level.LevelGen.FloatProvider,
            NacreCraft.Game.World.Level.LevelGen.FloatProvider>(
            SoundEventListCodec.Instance.FieldOf("sound")
                .ForGetter<PlaySound, IReadOnlyList<Holder<SoundEvent>>>(value => value.SoundEvents),
            NacreCraft.Game.World.Level.LevelGen.FloatProviders.Codec.FieldOf("volume")
                .ForGetter<PlaySound, NacreCraft.Game.World.Level.LevelGen.FloatProvider>(value => value.Volume),
            NacreCraft.Game.World.Level.LevelGen.FloatProviders.Codec.FieldOf("pitch")
                .ForGetter<PlaySound, NacreCraft.Game.World.Level.LevelGen.FloatProvider>(value => value.Pitch),
            (soundEvents, volume, pitch) => new PlaySound(soundEvents, volume, pitch));

    public override void Apply(in EnchantmentEffectContext context)
    {
        //Needs the level sound path, which arrives with the level layer
    }
}

//RunFunction runs a datapack function
public sealed record RunFunction(string Function) : EnchantmentEntityEffect
{
    public static readonly MapCodec<RunFunction> Codec =
        RecordCodecBuilder.Of1<RunFunction, string>(
            Codecs.String.FieldOf("function").ForGetter<RunFunction, string>(value => value.Function),
            function => new RunFunction(function));

    public override void Apply(in EnchantmentEffectContext context)
    {
        //Needs the function manager, which arrives with the command layer
    }
}

//SummonEntity spawns one of the listed entity types at the target
public sealed record SummonEntity(HolderSet<EntityType<object>> EntityTypes, bool JoinTeam)
    : EnchantmentEntityEffect
{
    public static readonly MapCodec<SummonEntity> Codec =
        RecordCodecBuilder.Of2<SummonEntity, HolderSet<EntityType<object>>, bool>(
            HolderSetCodecs.EntityTypeSet.FieldOf("entity")
                .ForGetter<SummonEntity, HolderSet<EntityType<object>>>(value => value.EntityTypes),
            Codecs.Bool.OptionalFieldOf("join_team", false).ForGetter<SummonEntity, bool>(value => value.JoinTeam),
            (entityTypes, joinTeam) => new SummonEntity(entityTypes, joinTeam));

    public override void Apply(in EnchantmentEffectContext context)
    {
        //Needs entity construction, which arrives with the entity layer
    }
}

//SpawnParticles spawns particles around the target
//The four position and velocity sources are not read yet: their types live in the particle and level layers, and the
//enchantment data only uses the default values so decoding them would add no behaviour
public sealed record SpawnParticles(NacreCraft.Game.World.Particle.ParticleOptions Particle,
    NacreCraft.Game.World.Level.LevelGen.FloatProvider Speed) : EnchantmentEntityEffect
{
    public static readonly MapCodec<SpawnParticles> Codec =
        RecordCodecBuilder.Of2<SpawnParticles, NacreCraft.Game.World.Particle.ParticleOptions,
            NacreCraft.Game.World.Level.LevelGen.FloatProvider>(
            ParticleOptionsCodec.Instance.FieldOf("particle")
                .ForGetter<SpawnParticles, NacreCraft.Game.World.Particle.ParticleOptions>(value => value.Particle),
            NacreCraft.Game.World.Level.LevelGen.FloatProviders.Codec.FieldOf("speed")
                .ForGetter<SpawnParticles, NacreCraft.Game.World.Level.LevelGen.FloatProvider>(value => value.Speed),
            (particle, speed) => new SpawnParticles(particle, speed));

    public override void Apply(in EnchantmentEffectContext context)
    {
        //Needs the level particle path, which arrives with the level layer
    }
}

//ParticleOptionsCodec data pack form of a particle, maps to vanilla ParticleTypes.CODEC
//Dispatches by the type field and carries every parameter of the built-in particle option classes
public sealed class ParticleOptionsCodec : AbstractMapCodec<NacreCraft.Game.World.Particle.ParticleOptions>
{
    public static readonly ParticleOptionsCodec Instance = new();

    //Parameter field codecs shared by decode and encode
    private static readonly MapCodec<int> ColorRgbField = RgbColorCodec.Instance.FieldOf("color");
    private static readonly MapCodec<int> ColorArgbField = ArgbColorCodec.Instance.FieldOf("color");
    private static readonly MapCodec<int> FromColorField = RgbColorCodec.Instance.FieldOf("from_color");
    private static readonly MapCodec<int> ToColorField = RgbColorCodec.Instance.FieldOf("to_color");
    private static readonly MapCodec<float> ScaleField = FloatRange(0.01f, 4.0f).FieldOf("scale");
    private static readonly MapCodec<float> PowerField = Codecs.Float.OptionalFieldOf("power", 1.0f);
    private static readonly MapCodec<int> SpellColorField = RgbColorCodec.Instance.OptionalFieldOf("color", -1);
    private static readonly MapCodec<float> SpellPowerField = Codecs.Float.OptionalFieldOf("power", 1.0f);
    private static readonly MapCodec<float> RollField = Codecs.Float.FieldOf("roll");
    private static readonly MapCodec<int> DelayField = Codecs.Int.FieldOf("delay");
    private static readonly MapCodec<PositionSource> DestinationField = PositionSourceJsonCodec.Instance.FieldOf("destination");
    private static readonly MapCodec<int> ArrivalInTicksField = Codecs.Int.FieldOf("arrival_in_ticks");
    private static readonly MapCodec<Vec3> TargetField = Vec3Codec.Instance.FieldOf("target");
    private static readonly Codec<int> PositiveIntCodec = Codecs.Int.Validate(value =>
        value > 0
            ? DataResult<int>.Success(value)
            : DataResult<int>.Error(() => $"Value must be positive: {value}"));
    private static readonly MapCodec<int> TrailColorField = RgbColorCodec.Instance.FieldOf("color");
    private static readonly MapCodec<int> DurationField = PositiveIntCodec.FieldOf("duration");
    private static readonly MapCodec<int> WaterBlocksField = PositiveIntCodec.FieldOf("water_blocks");
    private static readonly MapCodec<float> BurstImpulseBaseField = Codecs.Float.FieldOf("burst_impulse_base");
    private static readonly MapCodec<BlockState> BlockStateField = new BlockStateOrBlockCodec().FieldOf("block_state");
    private static readonly MapCodec<ItemStackTemplate> ItemField = ItemStackTemplate.PersistentCodec.FieldOf("item");

    private static Codec<float> FloatRange(float min, float max)
        => Codecs.Float.Validate(value =>
            value >= min && value <= max
                ? DataResult<float>.Success(value)
                : DataResult<float>.Error(() => $"Value out of range [{min}; {max}]: {value}"));

    public override DataResult<NacreCraft.Game.World.Particle.ParticleOptions> Decode<U>(DynamicOps<U> ops,
        MapLike<U> input)
    {
        var typeTag = input.Get("type");
        if (!typeTag.IsPresent)
            return DataResult<NacreCraft.Game.World.Particle.ParticleOptions>.Error(
                () => "particle is missing the type field");
        var typeResult = IdentifierCodec.Instance.Parse(ops, typeTag.Get());
        if (!typeResult.Result().IsPresent)
            return DataResult<NacreCraft.Game.World.Particle.ParticleOptions>.Error(
                () => "particle type is not an identifier");
        var typeId = typeResult.GetOrThrow();
        if (BuiltInRegistries.PARTICLE_TYPE.GetValue(typeId) is not ParticleType particleType)
            return DataResult<NacreCraft.Game.World.Particle.ParticleOptions>.Error(
                () => $"Unknown particle type: {typeId}");
        return DecodeByType(ops, input, particleType)
            .Map(options => (NacreCraft.Game.World.Particle.ParticleOptions)options);
    }

    private static DataResult<NacreCraft.Game.World.Particle.ParticleOptions> DecodeByType<U>(DynamicOps<U> ops,
        MapLike<U> input, ParticleType type)
    {
        switch (type)
        {
            case SimpleParticleType simple:
                return DataResult<NacreCraft.Game.World.Particle.ParticleOptions>.Success(simple.Options);
            case BlockParticleType blockType:
                return BlockStateField.Decode(ops, input)
                    .Map(state => (NacreCraft.Game.World.Particle.ParticleOptions)new BlockParticleOption(blockType, state));
            case ItemParticleType itemType:
                return ItemField.Decode(ops, input)
                    .Map(template => (NacreCraft.Game.World.Particle.ParticleOptions)new ItemParticleOption(itemType, template.Create()));
            case DustParticleType dustType:
                return ColorRgbField.Decode(ops, input).FlatMap(color =>
                    ScaleField.Decode(ops, input)
                        .Map(scale => (NacreCraft.Game.World.Particle.ParticleOptions)new DustParticleOptions(dustType, color, scale)));
            case DustColorTransitionParticleType transitionType:
                return FromColorField.Decode(ops, input).FlatMap(from =>
                    ToColorField.Decode(ops, input).FlatMap(to =>
                        ScaleField.Decode(ops, input)
                            .Map(scale => (NacreCraft.Game.World.Particle.ParticleOptions)new DustColorTransitionOptions(transitionType, from, to, scale))));
            case ColorParticleType colorType:
                return ColorArgbField.Decode(ops, input)
                    .Map(color => (NacreCraft.Game.World.Particle.ParticleOptions)new ColorParticleOption(colorType, color));
            case PowerParticleType powerType:
                return PowerField.Decode(ops, input)
                    .Map(power => (NacreCraft.Game.World.Particle.ParticleOptions)new PowerParticleOption(powerType, power));
            case SpellParticleType spellType:
                return SpellColorField.Decode(ops, input).FlatMap(color =>
                    SpellPowerField.Decode(ops, input)
                        .Map(power => (NacreCraft.Game.World.Particle.ParticleOptions)new SpellParticleOption(spellType, color, power)));
            case SculkChargeParticleType chargeType:
                return RollField.Decode(ops, input)
                    .Map(roll => (NacreCraft.Game.World.Particle.ParticleOptions)new SculkChargeParticleOptions(chargeType, roll));
            case ShriekParticleType shriekType:
                return DelayField.Decode(ops, input)
                    .Map(delay => (NacreCraft.Game.World.Particle.ParticleOptions)new ShriekParticleOption(shriekType, delay));
            case VibrationParticleType vibrationType:
                return DestinationField.Decode(ops, input).FlatMap(destination =>
                    ArrivalInTicksField.Decode(ops, input).Map(arrival =>
                        (NacreCraft.Game.World.Particle.ParticleOptions)new VibrationParticleOption(vibrationType, destination, arrival)));
            case TrailParticleType trailType:
                return TargetField.Decode(ops, input).FlatMap(target =>
                    TrailColorField.Decode(ops, input).FlatMap(color =>
                        DurationField.Decode(ops, input).Map(duration =>
                            (NacreCraft.Game.World.Particle.ParticleOptions)new TrailParticleOption(trailType, target, color, duration))));
            case GeyserParticleType geyserType:
                return WaterBlocksField.Decode(ops, input)
                    .Map(water => (NacreCraft.Game.World.Particle.ParticleOptions)new GeyserParticleOptions(geyserType, water));
            case GeyserBaseParticleType geyserBaseType:
                return WaterBlocksField.Decode(ops, input).FlatMap(water =>
                    BurstImpulseBaseField.Decode(ops, input).Map(burst =>
                        (NacreCraft.Game.World.Particle.ParticleOptions)new GeyserBaseParticleOptions(geyserBaseType, water, burst)));
            default:
                return DataResult<NacreCraft.Game.World.Particle.ParticleOptions>.Error(
                    () => $"Unsupported particle type: {type.GetType().Name}");
        }
    }

    public override RecordBuilder<U> EncodeTo<U>(DynamicOps<U> ops,
        NacreCraft.Game.World.Particle.ParticleOptions value, RecordBuilder<U> builder)
    {
        var typeId = BuiltInRegistries.PARTICLE_TYPE.GetKey(value.Type)
            ?? throw new InvalidOperationException($"Particle type is not registered: {value.Type}");
        builder.Add("type", ops.CreateString(typeId.ToString()));
        switch (value)
        {
            case SimpleParticleOption:
                break;
            case BlockParticleOption block:
                BlockStateField.EncodeTo(ops, block.State, builder);
                break;
            case ItemParticleOption item:
                ItemField.EncodeTo(ops, ItemStackTemplateExtensions.FromStack(item.Item), builder);
                break;
            case DustParticleOptions dust:
                ColorRgbField.EncodeTo(ops, dust.Color, builder);
                ScaleField.EncodeTo(ops, dust.Scale, builder);
                break;
            case DustColorTransitionOptions transition:
                FromColorField.EncodeTo(ops, transition.FromColor, builder);
                ToColorField.EncodeTo(ops, transition.ToColor, builder);
                ScaleField.EncodeTo(ops, transition.Scale, builder);
                break;
            case ColorParticleOption color:
                ColorArgbField.EncodeTo(ops, color.Color, builder);
                break;
            case PowerParticleOption power:
                PowerField.EncodeTo(ops, power.Power, builder);
                break;
            case SpellParticleOption spell:
                SpellColorField.EncodeTo(ops, spell.Color, builder);
                SpellPowerField.EncodeTo(ops, spell.Power, builder);
                break;
            case SculkChargeParticleOptions charge:
                RollField.EncodeTo(ops, charge.Roll, builder);
                break;
            case ShriekParticleOption shriek:
                DelayField.EncodeTo(ops, shriek.Delay, builder);
                break;
            case VibrationParticleOption vibration:
                DestinationField.EncodeTo(ops, vibration.Destination, builder);
                ArrivalInTicksField.EncodeTo(ops, vibration.ArrivalInTicks, builder);
                break;
            case TrailParticleOption trail:
                TargetField.EncodeTo(ops, trail.Target, builder);
                TrailColorField.EncodeTo(ops, trail.Color, builder);
                DurationField.EncodeTo(ops, trail.Duration, builder);
                break;
            case GeyserParticleOptions geyser:
                WaterBlocksField.EncodeTo(ops, geyser.WaterBlocks, builder);
                break;
            case GeyserBaseParticleOptions geyserBase:
                WaterBlocksField.EncodeTo(ops, geyserBase.WaterBlocks, builder);
                BurstImpulseBaseField.EncodeTo(ops, geyserBase.BurstImpulseBase, builder);
                break;
            default:
                throw new InvalidOperationException($"Unsupported particle option: {value.GetType().Name}");
        }
        return builder;
    }
}

//RgbColorCodec color as an RGB int or three floats in [0,1], maps to ExtraCodecs.RGB_COLOR_CODEC
internal sealed class RgbColorCodec : ScalarCodec<int>
{
    public static readonly RgbColorCodec Instance = new();

    public override DataResult<int> Parse<U>(DynamicOps<U> ops, U input)
    {
        var number = ops.GetNumberValue(input);
        if (number.Result().IsPresent) return DataResult<int>.Success((int)number.GetOrThrow());
        return ParticleColorHelpers.ParseFloats(ops, input, 3).Map(values =>
            unchecked((int)0xFF000000 | (ToByte(values[0]) << 16) | (ToByte(values[1]) << 8) | ToByte(values[2])));
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, int value)
        => DataResult<U>.Success(ops.CreateInt(value));

    private static int ToByte(double value) => (int)MathF.Round(Math.Clamp((float)value, 0f, 1f) * 255f);
}

//ArgbColorCodec color as an ARGB int or four floats in [0,1], maps to ExtraCodecs.ARGB_COLOR_CODEC
internal sealed class ArgbColorCodec : ScalarCodec<int>
{
    public static readonly ArgbColorCodec Instance = new();

    public override DataResult<int> Parse<U>(DynamicOps<U> ops, U input)
    {
        var number = ops.GetNumberValue(input);
        if (number.Result().IsPresent) return DataResult<int>.Success((int)number.GetOrThrow());
        return ParticleColorHelpers.ParseFloats(ops, input, 4).Map(values =>
        {
            static int ToByte(double value) => (int)MathF.Round(Math.Clamp((float)value, 0f, 1f) * 255f);
            return unchecked((ToByte(values[3]) << 24) | (ToByte(values[0]) << 16) | (ToByte(values[1]) << 8) | ToByte(values[2]));
        });
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, int value)
        => DataResult<U>.Success(ops.CreateInt(value));
}

//ParticleColorHelpers parses a fixed-length floating point vector for the RGB/ARGB color codecs
internal static class ParticleColorHelpers
{
    public static DataResult<double[]> ParseFloats<U>(DynamicOps<U> ops, U input, int count)
        => ops.GetStream(input).FlatMap(stream =>
        {
            var values = new List<double>(count);
            foreach (var element in stream)
            {
                var number = ops.GetNumberValue(element);
                if (!number.Result().IsPresent)
                    return DataResult<double[]>.Error(() => "color components must be numbers");
                values.Add(number.GetOrThrow());
            }
            return values.Count == count
                ? DataResult<double[]>.Success(values.ToArray())
                : DataResult<double[]>.Error(() => $"color needs {count} components, got {values.Count}");
        });
}

//BlockStateOrBlockCodec reads a block state or a bare block identifier, maps to BlockParticleOption.BLOCK_STATE_CODEC
internal sealed class BlockStateOrBlockCodec : ScalarCodec<BlockState>
{
    public override DataResult<BlockState> Parse<U>(DynamicOps<U> ops, U input)
    {
        var stateResult = BlockStateCodec.Instance.Parse(ops, input);
        if (stateResult.Result().IsPresent) return stateResult;
        return IdentifierCodec.Instance.Parse(ops, input).FlatMap(id =>
        {
            if (BuiltInRegistries.BLOCK.ContainsKey(id) && BuiltInRegistries.BLOCK.GetValue(id) is { } block)
                return DataResult<BlockState>.Success(block.DefaultBlockState);
            return DataResult<BlockState>.Error(() => $"Unknown block: {id}");
        });
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, BlockState value)
        => BlockStateCodec.Instance.EncodeStart(ops, value);
}

//PositionSourceJsonCodec position source data form, maps to vanilla PositionSource.CODEC
internal sealed class PositionSourceJsonCodec : ScalarCodec<PositionSource>
{
    public static readonly PositionSourceJsonCodec Instance = new();

    private static readonly MapCodec<BlockPos> PosField = new BlockPosJsonCodec().FieldOf("pos");
    private static readonly MapCodec<Guid> SourceEntityField = new UuidJsonCodec().FieldOf("source_entity");
    private static readonly MapCodec<float> YOffsetField = Codecs.Float.OptionalFieldOf("y_offset", 0f);

    public override DataResult<PositionSource> Parse<U>(DynamicOps<U> ops, U input)
        => ops.GetMap(input).FlatMap(map =>
        {
            var typeTag = map.Get("type");
            if (!typeTag.IsPresent)
                return DataResult<PositionSource>.Error(() => "position source is missing the type field");
            var typeIdResult = IdentifierCodec.Instance.Parse(ops, typeTag.Get());
            if (!typeIdResult.Result().IsPresent)
                return DataResult<PositionSource>.Error(() => "position source type is not an identifier");
            var id = typeIdResult.GetOrThrow();
            if (id == Identifier.WithDefaultNamespace("block"))
                return PosField.Decode(ops, map).Map(pos => (PositionSource)new BlockPositionSource(pos));
            if (id == Identifier.WithDefaultNamespace("entity"))
                return SourceEntityField.Decode(ops, map).FlatMap(uuid =>
                    YOffsetField.Decode(ops, map).Map(offset => (PositionSource)new EntityPositionSource(uuid, offset)));
            return DataResult<PositionSource>.Error(() => $"Unknown position source type: {id}");
        });

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, PositionSource value)
    {
        var typeId = BuiltInRegistries.POSITION_SOURCE_TYPE.GetKey(value.Type)
            ?? throw new InvalidOperationException($"Position source type is not registered: {value.Type}");
        var builder = ops.MapBuilder();
        builder.Add("type", ops.CreateString(typeId.ToString()));
        if (value is BlockPositionSource block)
        {
            PosField.EncodeTo(ops, block.Pos, builder);
        }
        else if (value is EntityPositionSource entity)
        {
            SourceEntityField.EncodeTo(ops, entity.Uuid, builder);
            YOffsetField.EncodeTo(ops, entity.YOffset, builder);
        }
        else
        {
            throw new InvalidOperationException($"Unsupported position source: {value.GetType().Name}");
        }
        return builder.Build(ops.Empty());
    }
}

//BlockPosJsonCodec block position as three ints [x, y, z], maps to BlockPos.CODEC
internal sealed class BlockPosJsonCodec : ScalarCodec<BlockPos>
{
    public override DataResult<BlockPos> Parse<U>(DynamicOps<U> ops, U input)
        => ops.GetStream(input).FlatMap(stream =>
        {
            var values = new List<int>(3);
            foreach (var element in stream)
            {
                var number = ops.GetNumberValue(element);
                if (!number.Result().IsPresent)
                    return DataResult<BlockPos>.Error(() => "block position components must be numbers");
                values.Add((int)number.GetOrThrow());
            }
            return values.Count == 3
                ? DataResult<BlockPos>.Success(new BlockPos(values[0], values[1], values[2]))
                : DataResult<BlockPos>.Error(() => $"block position needs 3 components, got {values.Count}");
        });

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, BlockPos value)
        => DataResult<U>.Success(ops.CreateIntList(new[] { value.X, value.Y, value.Z }));
}

//UuidJsonCodec UUID as four ints, maps to vanilla UUIDUtil.CODEC
internal sealed class UuidJsonCodec : ScalarCodec<Guid>
{
    public override DataResult<Guid> Parse<U>(DynamicOps<U> ops, U input)
        => ops.GetStream(input).FlatMap(stream =>
        {
            var ints = new List<int>(4);
            foreach (var element in stream)
            {
                var number = ops.GetNumberValue(element);
                if (!number.Result().IsPresent)
                    return DataResult<Guid>.Error(() => "UUID components must be integers");
                ints.Add((int)number.GetOrThrow());
            }
            if (ints.Count != 4) return DataResult<Guid>.Error(() => $"UUID needs 4 integers, got {ints.Count}");
            var hex = string.Concat(ints.Select(value => value.ToString("X8")));
            return DataResult<Guid>.Success(Guid.ParseExact(hex, "N"));
        });

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, Guid value)
    {
        var hex = value.ToString("N");
        var ints = new int[4];
        for (var i = 0; i < 4; i++)
            ints[i] = Convert.ToInt32(hex.Substring(i * 8, 8), 16);
        return DataResult<U>.Success(ops.CreateIntList(ints));
    }
}

//Vec3Codec double vector codec, json form is three numbers [x, y, z]
internal sealed class Vec3Codec : ScalarCodec<Vec3>
{
    public static readonly Vec3Codec Instance = new();

    public override DataResult<Vec3> Parse<U>(DynamicOps<U> ops, U input)
    {
        var streamResult = ops.GetStream(input);
        if (!streamResult.Result().IsPresent)
            return DataResult<Vec3>.Error(() => "vector must be an [x, y, z] array");
        var components = new List<double>();
        foreach (var element in streamResult.GetOrThrow())
        {
            var numberResult = ops.GetNumberValue(element);
            if (!numberResult.Result().IsPresent)
                return DataResult<Vec3>.Error(() => "vector components must be numbers");
            components.Add(numberResult.GetOrThrow());
        }
        if (components.Count != 3)
            return DataResult<Vec3>.Error(() => $"vector needs 3 components, got {components.Count}");
        return DataResult<Vec3>.Success(new Vec3(components[0], components[1], components[2]));
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, Vec3 value)
        => throw new NotSupportedException("encoding vectors is not supported yet");
}

//ApplyImpulse pushes the target along a direction with a level based magnitude
public sealed record ApplyImpulse(Vec3 Direction, Vec3 CoordinateScale, NacreCraft.Registry.LevelBasedValue Magnitude)
    : EnchantmentEntityEffect
{
    public static readonly MapCodec<ApplyImpulse> Codec =
        RecordCodecBuilder.Of3<ApplyImpulse, Vec3, Vec3, NacreCraft.Registry.LevelBasedValue>(
            Vec3Codec.Instance.FieldOf("direction").ForGetter<ApplyImpulse, Vec3>(value => value.Direction),
            Vec3Codec.Instance.FieldOf("coordinate_scale").ForGetter<ApplyImpulse, Vec3>(value => value.CoordinateScale),
            LevelBasedValueCodec.Instance.FieldOf("magnitude")
                .ForGetter<ApplyImpulse, NacreCraft.Registry.LevelBasedValue>(value => value.Magnitude),
            (direction, scale, magnitude) => new ApplyImpulse(direction, scale, magnitude));

    public override void Apply(in EnchantmentEffectContext context)
    {
        //Needs entity motion handling, which arrives with the entity layer
    }
}

//Explode creates an explosion at the target
//Damage type, knockback multiplier, immune blocks, block particles and sound are not read: their codecs need the
//damage, block tag and weighted list layers, and the enchantment data never sets them
public sealed record Explode(bool AttributeToUser, Vec3 Offset, NacreCraft.Registry.LevelBasedValue Radius,
    bool CreateFire, string BlockInteraction, NacreCraft.Game.World.Particle.ParticleOptions SmallParticle,
    NacreCraft.Game.World.Particle.ParticleOptions LargeParticle) : EnchantmentEntityEffect
{
    //BlockInteractionCodec keeps the five vanilla explosion interaction names
    private static readonly Codec<string> BlockInteractionCodec = Codecs.String.ComapFlatMap(
        value => value is "none" or "block" or "mob" or "tnt" or "trigger"
            ? DataResult<string>.Success(value)
            : DataResult<string>.Error(() => $"unknown block interaction {value}"),
        value => value);

    public static readonly MapCodec<Explode> Codec =
        RecordCodecBuilder.Of7<Explode, bool, Vec3, NacreCraft.Registry.LevelBasedValue, bool, string,
            NacreCraft.Game.World.Particle.ParticleOptions, NacreCraft.Game.World.Particle.ParticleOptions>(
            Codecs.Bool.OptionalFieldOf("attribute_to_user", false)
                .ForGetter<Explode, bool>(value => value.AttributeToUser),
            Vec3Codec.Instance.OptionalFieldOf("offset", Vec3.Zero).ForGetter<Explode, Vec3>(value => value.Offset),
            LevelBasedValueCodec.Instance.FieldOf("radius")
                .ForGetter<Explode, NacreCraft.Registry.LevelBasedValue>(value => value.Radius),
            Codecs.Bool.OptionalFieldOf("create_fire", false).ForGetter<Explode, bool>(value => value.CreateFire),
            BlockInteractionCodec.FieldOf("block_interaction")
                .ForGetter<Explode, string>(value => value.BlockInteraction),
            ParticleOptionsCodec.Instance.FieldOf("small_particle")
                .ForGetter<Explode, NacreCraft.Game.World.Particle.ParticleOptions>(value => value.SmallParticle),
            ParticleOptionsCodec.Instance.FieldOf("large_particle")
                .ForGetter<Explode, NacreCraft.Game.World.Particle.ParticleOptions>(value => value.LargeParticle),
            (attributeToUser, offset, radius, createFire, blockInteraction, smallParticle, largeParticle) =>
                new Explode(attributeToUser, offset, radius, createFire, blockInteraction, smallParticle,
                    largeParticle));

    public override void Apply(in EnchantmentEffectContext context)
    {
        //Needs the level explosion path, which arrives with the level layer
    }
}

//ReplaceBlock replaces one block near the target
//trigger_game_event is not read, the game event table is filled but the holder codec needs the event layer
public sealed record ReplaceBlock(Vec3i Offset,
    NacreCraft.Game.World.Level.LevelGen.BlockPredicates.BlockPredicate? Predicate,
    NacreCraft.Game.World.Level.LevelGen.Features.Impl.BlockStateProvider BlockState) : EnchantmentEntityEffect
{
    public static readonly MapCodec<ReplaceBlock> Codec =
        RecordCodecBuilder.Of3<ReplaceBlock, Vec3i,
            NacreCraft.Game.World.Level.LevelGen.BlockPredicates.BlockPredicate?,
            NacreCraft.Game.World.Level.LevelGen.Features.Impl.BlockStateProvider>(
            NacreCraft.Game.World.Level.LevelGen.BlockPredicates.Vec3iCodec.Unbounded
                .OptionalFieldOf("offset", Vec3i.Zero).ForGetter<ReplaceBlock, Vec3i>(value => value.Offset),
            NacreCraft.Game.World.Level.LevelGen.BlockPredicates.BlockPredicate.Codec
                .OptionalFieldOf("predicate", (NacreCraft.Game.World.Level.LevelGen.BlockPredicates.BlockPredicate?)null)
                .ForGetter<ReplaceBlock, NacreCraft.Game.World.Level.LevelGen.BlockPredicates.BlockPredicate?>(
                    value => value.Predicate),
            NacreCraft.Game.World.Level.LevelGen.Features.Impl.BlockStateProvider.Codec.FieldOf("block_state")
                .ForGetter<ReplaceBlock, NacreCraft.Game.World.Level.LevelGen.Features.Impl.BlockStateProvider>(
                    value => value.BlockState),
            (offset, predicate, blockState) => new ReplaceBlock(offset, predicate, blockState));

    public override void Apply(in EnchantmentEffectContext context)
    {
        //Needs level block writes, which arrive with the level layer
    }
}

//ReplaceDisk replaces a flat disc of blocks around the target
public sealed record ReplaceDisk(NacreCraft.Registry.LevelBasedValue Radius,
    NacreCraft.Registry.LevelBasedValue Height, Vec3i Offset,
    NacreCraft.Game.World.Level.LevelGen.BlockPredicates.BlockPredicate? Predicate,
    NacreCraft.Game.World.Level.LevelGen.Features.Impl.BlockStateProvider BlockState) : EnchantmentEntityEffect
{
    public static readonly MapCodec<ReplaceDisk> Codec =
        RecordCodecBuilder.Of5<ReplaceDisk, NacreCraft.Registry.LevelBasedValue, NacreCraft.Registry.LevelBasedValue,
            Vec3i, NacreCraft.Game.World.Level.LevelGen.BlockPredicates.BlockPredicate?,
            NacreCraft.Game.World.Level.LevelGen.Features.Impl.BlockStateProvider>(
            LevelBasedValueCodec.Instance.FieldOf("radius")
                .ForGetter<ReplaceDisk, NacreCraft.Registry.LevelBasedValue>(value => value.Radius),
            LevelBasedValueCodec.Instance.FieldOf("height")
                .ForGetter<ReplaceDisk, NacreCraft.Registry.LevelBasedValue>(value => value.Height),
            NacreCraft.Game.World.Level.LevelGen.BlockPredicates.Vec3iCodec.Unbounded
                .OptionalFieldOf("offset", Vec3i.Zero).ForGetter<ReplaceDisk, Vec3i>(value => value.Offset),
            NacreCraft.Game.World.Level.LevelGen.BlockPredicates.BlockPredicate.Codec
                .OptionalFieldOf("predicate", (NacreCraft.Game.World.Level.LevelGen.BlockPredicates.BlockPredicate?)null)
                .ForGetter<ReplaceDisk, NacreCraft.Game.World.Level.LevelGen.BlockPredicates.BlockPredicate?>(
                    value => value.Predicate),
            NacreCraft.Game.World.Level.LevelGen.Features.Impl.BlockStateProvider.Codec.FieldOf("block_state")
                .ForGetter<ReplaceDisk, NacreCraft.Game.World.Level.LevelGen.Features.Impl.BlockStateProvider>(
                    value => value.BlockState),
            (radius, height, offset, predicate, blockState) =>
                new ReplaceDisk(radius, height, offset, predicate, blockState));

    public override void Apply(in EnchantmentEffectContext context)
    {
        //Needs level block writes, which arrive with the level layer
    }
}

//SetBlockProperties rewrites block state properties near the target
//trigger_game_event is not read, the game event table is filled but the holder codec needs the event layer
public sealed record SetBlockProperties(Dictionary<string, string> Properties, Vec3i Offset)
    : EnchantmentEntityEffect
{
    public static readonly MapCodec<SetBlockProperties> Codec =
        RecordCodecBuilder.Of2<SetBlockProperties, Dictionary<string, string>, Vec3i>(
            Codecs.UnboundedMap(Codecs.String, Codecs.String).FieldOf("properties")
                .ForGetter<SetBlockProperties, Dictionary<string, string>>(value => value.Properties),
            NacreCraft.Game.World.Level.LevelGen.BlockPredicates.Vec3iCodec.Unbounded
                .OptionalFieldOf("offset", Vec3i.Zero).ForGetter<SetBlockProperties, Vec3i>(value => value.Offset),
            (properties, offset) => new SetBlockProperties(properties, offset));

    public override void Apply(in EnchantmentEffectContext context)
    {
        //Needs level block writes, which arrive with the level layer
    }
}

//EnchantmentEntityEffectCodec dispatch codec, maps to vanilla EnchantmentEntityEffect.CODEC
//The table stores boxed map codecs, so the value is cast back to the effect codec before decoding
public sealed class EnchantmentEntityEffectCodec : AbstractMapCodec<EnchantmentEntityEffect>
{
    public static readonly EnchantmentEntityEffectCodec Instance = new();

    public override DataResult<EnchantmentEntityEffect> Decode<U>(DynamicOps<U> ops, MapLike<U> input)
    {
        var typeTag = input.Get("type");
        if (!typeTag.IsPresent)
            return DataResult<EnchantmentEntityEffect>.Error(() => "entity effect is missing the type field");
        var typeText = ops.GetStringValue(typeTag.Get());
        if (!typeText.Result().IsPresent)
            return DataResult<EnchantmentEntityEffect>.Error(() => "entity effect type is not a string");
        var id = Identifier.TryParse(typeText.GetOrThrow());
        if (id is null)
            return DataResult<EnchantmentEntityEffect>.Error(
                () => $"invalid entity effect type {typeText.GetOrThrow()}");
        var boxed = BuiltInRegistries.ENCHANTMENT_ENTITY_EFFECT_TYPE.GetValue(id.Value);
        if (boxed is not MapCodec<EnchantmentEntityEffect> codec)
            return DataResult<EnchantmentEntityEffect>.Error(
                () => $"unknown entity effect type {typeText.GetOrThrow()}");
        return codec.Decode(ops, input);
    }

    public override RecordBuilder<U> EncodeTo<U>(DynamicOps<U> ops, EnchantmentEntityEffect value, RecordBuilder<U> builder)
        => throw new NotSupportedException("encoding entity effects is not supported yet");
}

//SoundEventListCodec accepts a single sound event or a list, maps to vanilla ExtraCodecs.compactListCodec
internal sealed class SoundEventListCodec : ScalarCodec<IReadOnlyList<Holder<SoundEvent>>>
{
    public static readonly SoundEventListCodec Instance = new();

    public override DataResult<IReadOnlyList<Holder<SoundEvent>>> Parse<U>(DynamicOps<U> ops, U input)
    {
        var single = HolderSetCodecs.SoundEventRef.Parse(ops, input);
        if (single.Result().IsPresent)
            return DataResult<IReadOnlyList<Holder<SoundEvent>>>.Success(new[] { single.GetOrThrow() });
        return HolderSetCodecs.SoundEventRef.ListOf().Parse(ops, input);
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, IReadOnlyList<Holder<SoundEvent>> value)
        => DataResult<U>.Error(() => "sound event lists are not encodable");
}

//EnchantmentEntityEffects registers every entity effect, maps to vanilla EnchantmentEntityEffect.bootstrap
public static class EnchantmentEntityEffects
{
    private static bool _registered;

    public static void Bootstrap()
    {
        if (_registered) return;
        _registered = true;
        Register("all_of", Box(AllOfEntityEffects.Codec));
        Register("apply_mob_effect", Box(ApplyMobEffect.Codec));
        Register("change_item_damage", Box(ChangeItemDamage.Codec));
        Register("damage_entity", Box(DamageEntity.Codec));
        Register("explode", Box(Explode.Codec));
        Register("ignite", Box(Ignite.Codec));
        Register("apply_impulse", Box(ApplyImpulse.Codec));
        Register("apply_exhaustion", Box(ApplyExhaustion.Codec));
        Register("play_sound", Box(PlaySound.Codec));
        Register("replace_block", Box(ReplaceBlock.Codec));
        Register("replace_disk", Box(ReplaceDisk.Codec));
        Register("run_function", Box(RunFunction.Codec));
        Register("set_block_properties", Box(SetBlockProperties.Codec));
        Register("spawn_particles", Box(SpawnParticles.Codec));
        Register("summon_entity", Box(SummonEntity.Codec));
    }

    //Box widens a concrete map codec to the effect codec type the dispatch path casts back to
    private static MapCodec<EnchantmentEntityEffect> Box<T>(MapCodec<T> codec) where T : EnchantmentEntityEffect
        => codec.Xmap<T, EnchantmentEntityEffect>(value => value, value => (T)value);

    private static void Register(string id, MapCodec<EnchantmentEntityEffect> codec)
        => Registry<object>.Register(BuiltInRegistries.ENCHANTMENT_ENTITY_EFFECT_TYPE,
            ResourceKey<object>.Create(Registries.ENCHANTMENT_ENTITY_EFFECT_TYPE, Identifier.WithDefaultNamespace(id)),
            codec);
}
