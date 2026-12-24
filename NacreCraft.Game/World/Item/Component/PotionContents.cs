using NacreCraft.Codec;
using NacreCraft.Game.World.Effect;
using NacreCraft.Network;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items.Component;

//PotionContents potion contents: base potion plus custom color plus custom effects plus custom name
//Maps to vanilla net.minecraft.world.item.component.PotionContents
public sealed class PotionContents : IEquatable<PotionContents>
{
    //Codec persistence codec, all four fields are optional, maps to vanilla CODEC
    public static readonly Codec<PotionContents> Codec = RecordCodecBuilder.Of4(
        HolderSetCodecs.PotionRef.OptionalFieldOf("potion").ForGetter((PotionContents contents) => contents.Potion),
        Codecs.Int.OptionalFieldOf("custom_color").ForGetter((PotionContents contents) => contents.CustomColor),
        MobEffectInstance.Codec.ListOf().OptionalFieldOf("custom_effects", Array.Empty<MobEffectInstance>())
            .ForGetter((PotionContents contents) => contents.CustomEffects),
        Codecs.String.OptionalFieldOf("custom_name").ForGetter((PotionContents contents) => contents.CustomName),
        (potion, customColor, customEffects, customName)
            => new PotionContents(potion, customColor, customEffects, customName));

    //StreamCodec network codec, each field is optional, maps to vanilla STREAM_CODEC
    public static readonly StreamCodec<RegistryFriendlyByteBuf, PotionContents> StreamCodec =
        new PotionContentsStreamCodec();

    //BasePotionColor fallback color when no visible effect contributes, maps to vanilla BASE_POTION_COLOR
    public const int BasePotionColor = -13083194;

    //Empty empty potion contents, maps to vanilla EMPTY
    public static readonly PotionContents Empty = new(
        Optional<Holder<NacreCraft.Registry.Potion>>.Empty(), Optional<int>.Empty(),
        Array.Empty<MobEffectInstance>(), Optional<string>.Empty());

    public PotionContents(
        Optional<Holder<NacreCraft.Registry.Potion>> potion, Optional<int> customColor,
        IReadOnlyList<MobEffectInstance> customEffects, Optional<string> customName)
    {
        Potion = potion;
        CustomColor = customColor;
        CustomEffects = customEffects;
        CustomName = customName;
    }

    public Optional<Holder<NacreCraft.Registry.Potion>> Potion { get; }
    public Optional<int> CustomColor { get; }
    public IReadOnlyList<MobEffectInstance> CustomEffects { get; }
    public Optional<string> CustomName { get; }

    //Is whether the base potion is the given one, maps to vanilla is(Potion)
    public bool Is(Holder<NacreCraft.Registry.Potion> potion)
        => Potion.IsPresent && ReferenceEquals(Potion.Get().Value, potion.Value);

    //GetAllEffects base potion effects followed by custom effects, maps to vanilla getAllEffects
    public IReadOnlyList<MobEffectInstance> GetAllEffects()
    {
        var result = new List<MobEffectInstance>();
        if (Potion.IsPresent && Potion.Get().Value is NacreCraft.Game.World.Effect.Potion potion)
            result.AddRange(potion.Effects);
        result.AddRange(CustomEffects);
        return result;
    }

    //HasEffects whether any effect would be applied
    public bool HasEffects => GetAllEffects().Count > 0;

    //ForEachEffect visits every effect with the duration scaled, maps to vanilla forEachEffect
    public void ForEachEffect(Action<MobEffectInstance> consumer, float durationScale)
    {
        foreach (var effect in GetAllEffects()) consumer(effect.WithScaledDuration(durationScale));
    }

    //WithPotion replaces the base potion, maps to vanilla withPotion
    public PotionContents WithPotion(Holder<NacreCraft.Registry.Potion> potion)
        => new(Optional<Holder<NacreCraft.Registry.Potion>>.Of(potion), CustomColor, CustomEffects, CustomName);

    //WithEffectAdded appends a custom effect, maps to vanilla withEffectAdded
    public PotionContents WithEffectAdded(MobEffectInstance effect)
    {
        var effects = new List<MobEffectInstance>(CustomEffects) { effect };
        return new PotionContents(Potion, CustomColor, effects, CustomName);
    }

    //GetColor resolves the display color, maps to vanilla getColor
    public int GetColor() => GetColorOr(BasePotionColor);

    //GetColorOr resolves custom color or the weighted effect color, maps to vanilla getColorOr
    public int GetColorOr(int defaultColor)
        => CustomColor.IsPresent ? CustomColor.Get() : GetColorOptional(GetAllEffects()).OrElse(defaultColor);

    //GetColorOptional weighted average color of visible effects, maps to vanilla getColorOptional
    public static Optional<int> GetColorOptional(IReadOnlyList<MobEffectInstance> effects)
    {
        var red = 0;
        var green = 0;
        var blue = 0;
        var totalWeight = 0;
        foreach (var effect in effects)
        {
            if (!effect.IsVisible) continue;
            if (effect.Effect.Value is not NacreCraft.Game.World.Effect.MobEffect mobEffect) continue;
            var color = mobEffect.Color;
            var amplifier = effect.Amplifier + 1;
            red += amplifier * NacreCraft.Util.ARGB.Red(color);
            green += amplifier * NacreCraft.Util.ARGB.Green(color);
            blue += amplifier * NacreCraft.Util.ARGB.Blue(color);
            totalWeight += amplifier;
        }
        if (totalWeight == 0) return Optional<int>.Empty();
        return Optional<int>.Of(NacreCraft.Util.ARGB.Color(red / totalWeight, green / totalWeight, blue / totalWeight));
    }

    //ApplyToLivingEntity applies all effects to the living entity, maps to vanilla applyToLivingEntity
    public void ApplyToLivingEntity(NacreCraft.Game.World.Entity.LivingEntity entity, float durationScale)
    {
        if (entity.Level is not NacreCraft.Storage.ServerLevel level) return;
        var player = entity as NacreCraft.Game.World.Entity.Player;
        ForEachEffect(effect =>
        {
            if (effect.Effect.Value is NacreCraft.Game.World.Effect.MobEffect mobEffect && mobEffect.IsInstantaneous)
                mobEffect.ApplyInstantaneousEffect(level, player, player, entity, effect.Amplifier, 1.0);
            else
                entity.AddEffect(effect);
        }, durationScale);
    }

    //CreateItemStack builds a stack of the given item carrying the potion, maps to vanilla createItemStack
    public static ItemStack CreateItemStack(Item item, Holder<NacreCraft.Registry.Potion> potion)
    {
        var stack = new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
        stack.Set(DataComponents.POTION_CONTENTS, new PotionContents(
            Optional<Holder<NacreCraft.Registry.Potion>>.Of(potion), Optional<int>.Empty(),
            Array.Empty<MobEffectInstance>(), Optional<string>.Empty()));
        return stack;
    }

    public bool Equals(PotionContents? other)
        => other is not null
           && Potion.IsPresent == other.Potion.IsPresent
           && (!Potion.IsPresent || ReferenceEquals(Potion.Get(), other.Potion.Get()))
           && CustomColor.IsPresent == other.CustomColor.IsPresent
           && (!CustomColor.IsPresent || CustomColor.Get() == other.CustomColor.Get())
           && CustomEffects.SequenceEqual(other.CustomEffects)
           && CustomName.OrElse(string.Empty) == other.CustomName.OrElse(string.Empty);

    public override bool Equals(object? obj) => Equals(obj as PotionContents);

    public override int GetHashCode() => HashCode.Combine(Potion.IsPresent, CustomColor.IsPresent, CustomEffects.Count);

    public override string ToString() => $"PotionContents[effects={CustomEffects.Count}]";
}

//PotionContentsStreamCodec optional potion plus optional color plus effect list plus optional name, maps to vanilla STREAM_CODEC
internal sealed class PotionContentsStreamCodec : StreamCodec<RegistryFriendlyByteBuf, PotionContents>
{
    private static readonly StreamCodec<RegistryFriendlyByteBuf, Holder<NacreCraft.Registry.Potion>> PotionStream =
        ByteBufCodecs.Holder(Registries.POTION);

    public PotionContents Decode(RegistryFriendlyByteBuf buf)
    {
        var potion = buf.ReadBoolean()
            ? Optional<Holder<NacreCraft.Registry.Potion>>.Of(PotionStream.Decode(buf))
            : Optional<Holder<NacreCraft.Registry.Potion>>.Empty();
        var customColor = buf.ReadBoolean() ? Optional<int>.Of(buf.ReadInt()) : Optional<int>.Empty();
        var size = buf.ReadVarInt();
        var customEffects = new List<MobEffectInstance>(Math.Min(size, ByteBufCodecs.MaxInitialCollectionSize));
        for (var i = 0; i < size; i++) customEffects.Add(MobEffectInstance.StreamCodec.Decode(buf));
        var customName = buf.ReadBoolean() ? Optional<string>.Of(buf.ReadString()) : Optional<string>.Empty();
        return new PotionContents(potion, customColor, customEffects, customName);
    }

    public void Encode(RegistryFriendlyByteBuf buf, PotionContents value)
    {
        buf.WriteBoolean(value.Potion.IsPresent);
        if (value.Potion.IsPresent) PotionStream.Encode(buf, value.Potion.Get());
        buf.WriteBoolean(value.CustomColor.IsPresent);
        if (value.CustomColor.IsPresent) buf.WriteInt(value.CustomColor.Get());
        buf.WriteVarInt(value.CustomEffects.Count);
        foreach (var effect in value.CustomEffects) MobEffectInstance.StreamCodec.Encode(buf, effect);
        buf.WriteBoolean(value.CustomName.IsPresent);
        if (value.CustomName.IsPresent) buf.WriteString(value.CustomName.Get());
    }
}
