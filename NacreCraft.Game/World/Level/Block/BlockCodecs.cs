using NacreCraft.Codec;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Particle;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;
using NacreCraft.Registry.Environment;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//BlockPropertiesUnit dummy value for the empty properties map in block type codecs, maps to vanilla BlockBehaviour.Properties.CODEC (unit codec)
//NC builds block properties from the embedded block table after construction, so the codec only carries the empty map shape
public sealed class BlockPropertiesUnit
{
    public static readonly BlockPropertiesUnit Instance = new();

    private BlockPropertiesUnit() { }
}

//BlockCodecs shared codec helpers for block type codecs, maps to the vanilla codec constants used by block classes
public static class BlockCodecs
{
    //PropertiesCodec unit codec that always outputs an empty map, maps to vanilla BlockBehaviour.Properties.CODEC
    public static readonly Codec<BlockPropertiesUnit> PropertiesCodec =
        Codecs.AsCodec(Codecs.Unit(BlockPropertiesUnit.Instance));

    //PropertiesField the "properties" record field every block codec carries, maps to BlockBehaviour.propertiesCodec()
    public static FieldCodec<T, BlockPropertiesUnit> PropertiesField<T>()
        => PropertiesCodec.FieldOf("properties")
            .ForGetter<T, BlockPropertiesUnit>(_ => BlockPropertiesUnit.Instance);

    //Wrap lifts a typed block codec into the registry block codec type used by BuiltInRegistries.BLOCK_TYPE
    public static MapCodec<RegBlock> Wrap<T>(MapCodec<T> codec) where T : BlockBehaviour
        => new TypedBlockMapCodec<T>(codec);

    //ColorRgbaCodec ColorRGBA as hex/int/vector4, maps to vanilla ColorRGBA.CODEC (ExtraCodecs.STRING_ARGB_COLOR)
    public static readonly Codec<int> ColorRgbaCodec =
        Codecs.WithAlternative(HexColorCodec.StringArgb, new RgbaVectorCodec());

    //BlockRefCodec a block value by registry name, maps to BuiltInRegistries.BLOCK.byNameCodec()
    public static readonly Codec<RegBlock> BlockRefCodec = new BlockValueCodec();

    //BlockKeyCodec ResourceKey<Block> encoded as an identifier, maps to ResourceKey.codec(Registries.BLOCK)
    public static readonly Codec<ResourceKey<RegBlock>> BlockKeyCodec =
        new BlockResourceKeyCodec<RegBlock>(Registries.BLOCK);

    //ItemKeyCodec ResourceKey<Item> encoded as an identifier, maps to ResourceKey.codec(Registries.ITEM)
    public static readonly Codec<ResourceKey<Item>> ItemKeyCodec =
        new BlockResourceKeyCodec<Item>(Registries.ITEM);

    //ConfiguredFeatureKeyCodec configured feature key encoded as an identifier, maps to ResourceKey.codec(Registries.CONFIGURED_FEATURE)
    public static readonly Codec<ResourceKey<ConfiguredFeature>> ConfiguredFeatureKeyCodec =
        new BlockResourceKeyCodec<ConfiguredFeature>(Registries.CONFIGURED_FEATURE);

    //BlockTagCodec block tag key codec without the leading #, maps to TagKey.codec(Registries.BLOCK)
    public static readonly Codec<TagKey<RegBlock>> BlockTagCodec = TagKey<RegBlock>.Codec(Registries.BLOCK);

    //DyeColorCodec dye color by serialized name, maps to DyeColor.CODEC
    public static readonly Codec<DyeColor> DyeColorCodec = DyeColor.Codec;

    //WeatherStateCodec copper weathering stage by serialized name, maps to WeatheringCopper.WeatherState.CODEC
    public static readonly Codec<WeatheringCopperCollection.WeatherState> WeatherStateCodec =
        new StringEnumCodec<WeatheringCopperCollection.WeatherState>(
            (WeatheringCopperCollection.WeatherState.Unaffected, "unaffected"),
            (WeatheringCopperCollection.WeatherState.Exposed, "exposed"),
            (WeatheringCopperCollection.WeatherState.Weathered, "weathered"),
            (WeatheringCopperCollection.WeatherState.Oxidized, "oxidized"));

    //WoodTypeCodec wood type by serialized name, maps to WoodType.CODEC
    public static readonly Codec<WoodType> WoodTypeCodec = new WoodTypeCodec();

    //PrecipitationCodec biome precipitation by serialized name, maps to Biome.Precipitation.CODEC
    public static readonly Codec<Precipitation> PrecipitationCodec = new StringEnumCodec<Precipitation>(
        (Precipitation.None, "none"),
        (Precipitation.Rain, "rain"),
        (Precipitation.Snow, "snow"));

    //BlockSetTypeCodec block set type by serialized name, maps to BlockSetType.CODEC
    public static readonly Codec<string> BlockSetTypeCodec = new AllowedStringCodec(
        "iron", "copper", "gold", "stone", "polished_blackstone", "oak", "spruce", "birch", "acacia",
        "cherry", "jungle", "dark_oak", "pale_oak", "crimson", "warped", "mangrove", "bamboo");

    //TreeGrowerCodec tree grower by serialized name, maps to TreeGrower.CODEC
    public static readonly Codec<string> TreeGrowerCodec = new AllowedStringCodec(
        "oak", "spruce", "mangrove", "azalea", "birch", "jungle", "acacia", "cherry", "dark_oak", "pale_oak");

    //SimpleParticleTypeCodec simple particle type by registry name, maps to TorchBlock.PARTICLE_OPTIONS_FIELD base codec
    public static readonly Codec<SimpleParticleType> SimpleParticleTypeCodec = new SimpleParticleTypeCodec();

    //ParticleOptionsCodec data pack particle options codec, maps to ParticleTypes.CODEC
    public static readonly Codec<ParticleOptions> ParticleOptionsCodec =
        Codecs.AsCodec(NacreCraft.Game.World.Items.Enchanting.ParticleOptionsCodec.Instance);

    //IntRangeCodec integer codec requiring a closed range, maps to Codec.intRange
    public static Codec<int> IntRange(int minInclusive, int maxInclusive)
        => new BlockIntRangeCodec(minInclusive, maxInclusive);

    //FloatRangeCodec float codec requiring a closed range, maps to ExtraCodecs.floatRange
    public static Codec<float> FloatRange(float minInclusive, float maxInclusive)
        => new BlockFloatRangeCodec(minInclusive, maxInclusive);

    //SoundEventCodec sound event by identifier, maps to BuiltInRegistries.SOUND_EVENT.byNameCodec
    public static readonly Codec<SoundEvent> SoundEventCodec = NacreCraft.Registry.Codec.SoundEventCodec.Instance;
}

//TypedBlockMapCodec adapts a codec for a concrete block subclass to the registry block codec type
internal sealed class TypedBlockMapCodec<T> : AbstractMapCodec<RegBlock> where T : BlockBehaviour
{
    private readonly MapCodec<T> _inner;

    public TypedBlockMapCodec(MapCodec<T> inner) => _inner = inner;

    public override DataResult<RegBlock> Decode<U>(DynamicOps<U> ops, MapLike<U> input)
        => _inner.Decode(ops, input).Map(block => (RegBlock)block);

    public override RecordBuilder<U> EncodeTo<U>(DynamicOps<U> ops, RegBlock value, RecordBuilder<U> builder)
        => _inner.EncodeTo(ops, (T)value, builder);
}

//RgbaVectorCodec four float channels in [0,1] as an ARGB integer, maps to the VECTOR4F branch of ExtraCodecs.ARGB_COLOR_CODEC
internal sealed class RgbaVectorCodec : ScalarCodec<int>
{
    public override DataResult<int> Parse<U>(DynamicOps<U> ops, U input)
        => ops.GetStream(input).FlatMap(stream =>
        {
            var values = new List<float>(4);
            foreach (var element in stream)
            {
                var number = ops.GetNumberValue(element);
                if (!number.Result().IsPresent)
                    return DataResult<int>.Error(() => "ARGB color components must be numbers");
                values.Add((float)number.GetOrThrow());
            }
            if (values.Count != 4)
                return DataResult<int>.Error(() => $"ARGB color needs 4 components, got {values.Count}");
            static int ToByte(float value) => (int)MathF.Round(Math.Clamp(value, 0f, 1f) * 255f);
            return DataResult<int>.Success(unchecked((ToByte(values[3]) << 24) | (ToByte(values[0]) << 16)
                | (ToByte(values[1]) << 8) | ToByte(values[2])));
        });

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, int value)
        => DataResult<U>.Success(ops.CreateInt(value));
}

//BlockValueCodec resolves a block by registry name, maps to BuiltInRegistries.BLOCK.byNameCodec
internal sealed class BlockValueCodec : ScalarCodec<RegBlock>
{
    public override DataResult<RegBlock> Parse<U>(DynamicOps<U> ops, U input)
        => IdentifierCodec.Instance.Parse(ops, input).FlatMap(id =>
        {
            if (BuiltInRegistries.BLOCK.ContainsKey(id) && BuiltInRegistries.BLOCK.GetValue(id) is { } block)
                return DataResult<RegBlock>.Success(block);
            return DataResult<RegBlock>.Error(() => $"Unknown block: {id}");
        });

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, RegBlock value)
    {
        var id = BuiltInRegistries.BLOCK.GetKey(value);
        return id is null
            ? DataResult<U>.Error(() => $"Block is not registered: {value.Id}")
            : DataResult<U>.Success(ops.CreateString(id.Value.ToString()));
    }
}

//BlockResourceKeyCodec encodes a ResourceKey<T> as its identifier, maps to vanilla ResourceKey.codec
internal sealed class BlockResourceKeyCodec<T> : ScalarCodec<ResourceKey<T>> where T : class
{
    private readonly ResourceKey<Registry<T>> _registryKey;

    public BlockResourceKeyCodec(ResourceKey<Registry<T>> registryKey) => _registryKey = registryKey;

    public override DataResult<ResourceKey<T>> Parse<U>(DynamicOps<U> ops, U input)
        => IdentifierCodec.Instance.Parse(ops, input)
            .Map(id => ResourceKey<T>.Create(_registryKey, id));

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, ResourceKey<T> value)
        => DataResult<U>.Success(ops.CreateString(value.Identifier.ToString()));
}

//WoodTypeCodec wood type by name, maps to WoodType.CODEC
internal sealed class WoodTypeCodec : ScalarCodec<WoodType>
{
    public override DataResult<WoodType> Parse<U>(DynamicOps<U> ops, U input)
        => ops.GetStringValue(input).FlatMap(name =>
        {
            var type = WoodType.ByNameOrNull(name);
            return type is null
                ? DataResult<WoodType>.Error(() => $"Unknown wood type: {name}")
                : DataResult<WoodType>.Success(type);
        });

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, WoodType value)
        => DataResult<U>.Success(ops.CreateString(value.Name));
}

//AllowedStringCodec string codec restricted to a fixed name set, maps to Codec.stringResolver
internal sealed class AllowedStringCodec : ScalarCodec<string>
{
    private readonly HashSet<string> _allowed;

    public AllowedStringCodec(params string[] allowed) => _allowed = new HashSet<string>(allowed, StringComparer.Ordinal);

    public override DataResult<string> Parse<U>(DynamicOps<U> ops, U input)
        => ops.GetStringValue(input).FlatMap(name =>
            _allowed.Contains(name)
                ? DataResult<string>.Success(name)
                : DataResult<string>.Error(() => $"Unknown value: {name}"));

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, string value)
        => _allowed.Contains(value)
            ? DataResult<U>.Success(ops.CreateString(value))
            : DataResult<U>.Error(() => $"Unknown value: {value}");
}

//SimpleParticleTypeCodec resolves a simple particle type by registry name, maps to BuiltInRegistries.PARTICLE_TYPE.byNameCodec filtered to simple types
internal sealed class SimpleParticleTypeCodec : ScalarCodec<SimpleParticleType>
{
    public override DataResult<SimpleParticleType> Parse<U>(DynamicOps<U> ops, U input)
        => IdentifierCodec.Instance.Parse(ops, input).FlatMap(id =>
        {
            if (BuiltInRegistries.PARTICLE_TYPE.GetValue(id) is SimpleParticleType simple)
                return DataResult<SimpleParticleType>.Success(simple);
            return BuiltInRegistries.PARTICLE_TYPE.ContainsKey(id)
                ? DataResult<SimpleParticleType>.Error(() => $"Particle type is not simple: {id}")
                : DataResult<SimpleParticleType>.Error(() => $"Unknown particle type: {id}");
        });

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, SimpleParticleType value)
    {
        var key = BuiltInRegistries.PARTICLE_TYPE.GetKey(value);
        return key is null
            ? DataResult<U>.Error(() => "Particle type is not registered")
            : DataResult<U>.Success(ops.CreateString(key.Value.ToString()));
    }
}

//BlockIntRangeCodec integer range codec, maps to Codec.intRange
internal sealed class BlockIntRangeCodec : ScalarCodec<int>
{
    private readonly int _min;
    private readonly int _max;

    public BlockIntRangeCodec(int min, int max)
    {
        _min = min;
        _max = max;
    }

    public override DataResult<int> Parse<U>(DynamicOps<U> ops, U input)
        => ops.GetNumberValue(input).FlatMap(number =>
        {
            var value = (int)number;
            return value >= _min && value <= _max
                ? DataResult<int>.Success(value)
                : DataResult<int>.Error(() => $"Value out of range [{_min}; {_max}]: {value}");
        });

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, int value)
        => value >= _min && value <= _max
            ? DataResult<U>.Success(ops.CreateInt(value))
            : DataResult<U>.Error(() => $"Value out of range [{_min}; {_max}]: {value}");
}

//BlockFloatRangeCodec float range codec, maps to ExtraCodecs.floatRange
internal sealed class BlockFloatRangeCodec : ScalarCodec<float>
{
    private readonly float _min;
    private readonly float _max;

    public BlockFloatRangeCodec(float min, float max)
    {
        _min = min;
        _max = max;
    }

    public override DataResult<float> Parse<U>(DynamicOps<U> ops, U input)
        => ops.GetNumberValue(input).FlatMap(number =>
        {
            var value = (float)number;
            return value >= _min && value <= _max
                ? DataResult<float>.Success(value)
                : DataResult<float>.Error(() => $"Value out of range [{_min}; {_max}]: {value}");
        });

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, float value)
        => value >= _min && value <= _max
            ? DataResult<U>.Success(ops.CreateFloat(value))
            : DataResult<U>.Error(() => $"Value out of range [{_min}; {_max}]: {value}");
}
