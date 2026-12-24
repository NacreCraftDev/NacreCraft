using NacreCraft.Codec;
using NacreCraft.Game.World.Damage;
using NacreCraft.Network;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Items.Component;

//CustomModelData values passed to the item model: float, flag, string and RGB color lists, maps to vanilla CustomModelData
public sealed record CustomModelData(
    IReadOnlyList<float> Floats, IReadOnlyList<bool> Flags, IReadOnlyList<string> Strings, IReadOnlyList<int> Colors)
{
    public static readonly CustomModelData Empty = new(
        Array.Empty<float>(), Array.Empty<bool>(), Array.Empty<string>(), Array.Empty<int>());

    //Compatibility constructor for callers that only carry floats
    public CustomModelData(IReadOnlyList<float> floats)
        : this(floats, Array.Empty<bool>(), Array.Empty<string>(), Array.Empty<int>()) { }

    public static readonly Codec<CustomModelData> Codec = RecordCodecBuilder.Of4(
        Codecs.Float.ListOf().OptionalFieldOf("floats", Array.Empty<float>())
            .ForGetter((CustomModelData value) => value.Floats),
        Codecs.Bool.ListOf().OptionalFieldOf("flags", Array.Empty<bool>())
            .ForGetter((CustomModelData value) => value.Flags),
        Codecs.String.ListOf().OptionalFieldOf("strings", Array.Empty<string>())
            .ForGetter((CustomModelData value) => value.Strings),
        ExtraCodecs.RgbColorCodec.ListOf().OptionalFieldOf("colors", Array.Empty<int>())
            .ForGetter((CustomModelData value) => value.Colors),
        (floats, flags, strings, colors) => new CustomModelData(floats, flags, strings, colors));

    public static readonly StreamCodec<FriendlyByteBuf, CustomModelData> StreamCodec = StreamCodecs.Composite(
        ByteBufCodecs.ListOf(ByteBufCodecs.Float), (CustomModelData value) => value.Floats.ToList(),
        ByteBufCodecs.ListOf(ByteBufCodecs.Bool), (CustomModelData value) => value.Flags.ToList(),
        ByteBufCodecs.ListOf(ByteBufCodecs.StringUtf8()), (CustomModelData value) => value.Strings.ToList(),
        ByteBufCodecs.ListOf(ByteBufCodecs.Int), (CustomModelData value) => value.Colors.ToList(),
        (floats, flags, strings, colors) => new CustomModelData(floats, flags, strings, colors));

    //Indexed getters return null when the index is outside the corresponding list, maps to vanilla getFloat/getBoolean/getString/getColor
    public float? GetFloat(int index) => index >= 0 && index < Floats.Count ? Floats[index] : null;
    public bool? GetBoolean(int index) => index >= 0 && index < Flags.Count ? Flags[index] : null;
    public string? GetString(int index) => index >= 0 && index < Strings.Count ? Strings[index] : null;
    public int? GetColor(int index) => index >= 0 && index < Colors.Count ? Colors[index] : null;
}

//DamageResistant a set of damage types the holder ignores, maps to vanilla net.minecraft.world.item.component.DamageResistant
public sealed record DamageResistant(HolderSet<DamageType> Types)
{
    public static readonly Codec<DamageResistant> Codec =
        HolderSetCodecs.DamageTypeSet.Xmap(types => new DamageResistant(types), value => value.Types);

    public bool IsResistantTo(DamageSource source) => Types.Contains(source.TypeHolder);
}

//ProvidesTrimMaterial the trim material an item contributes, maps to vanilla net.minecraft.world.item.component.ProvidesTrimMaterial
public sealed record ProvidesTrimMaterial(Holder<TrimMaterial> Material)
{
    public static readonly Codec<ProvidesTrimMaterial> Codec =
        HolderSetCodecs.TrimMaterialRef.Xmap(material => new ProvidesTrimMaterial(material), value => value.Material);

    public static readonly StreamCodec<RegistryFriendlyByteBuf, ProvidesTrimMaterial> StreamCodec =
        ByteBufCodecs.Holder(Registries.TRIM_MATERIAL).Map(material => new ProvidesTrimMaterial(material),
            value => value.Material);
}

//InstrumentComponent the instrument a goat horn plays, maps to vanilla net.minecraft.world.item.component.InstrumentComponent
public sealed record InstrumentComponent(Holder<Instrument> Instrument)
{
    public static readonly Codec<InstrumentComponent> Codec =
        HolderSetCodecs.InstrumentRef.Xmap(instrument => new InstrumentComponent(instrument), value => value.Instrument);

    public static readonly StreamCodec<RegistryFriendlyByteBuf, InstrumentComponent> StreamCodec =
        ByteBufCodecs.Holder(Registries.INSTRUMENT).Map(instrument => new InstrumentComponent(instrument),
            value => value.Instrument);
}
