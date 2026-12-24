using NacreCraft.Codec;
using NacreCraft.Network;
using NacreCraft.Registry;
using GameMapDecorationType = NacreCraft.Game.World.Maps.MapDecorationType;

namespace NacreCraft.Game.World.Items.Component;

//MapDecorations the decoration icons on a filled map, maps to vanilla net.minecraft.world.item.component.MapDecorations
public sealed record MapDecorations(IReadOnlyDictionary<string, MapDecorations.Decoration> Decorations)
{
    public static readonly MapDecorations Empty = new(new Dictionary<string, Decoration>());

    public static readonly Codec<MapDecorations> Codec =
        Codecs.UnboundedMap(Codecs.String, Decoration.Codec).Xmap(
            map => new MapDecorations(map),
            value => value.Decorations.ToDictionary(pair => pair.Key, pair => pair.Value));

    //StreamCodec network sync codec, writes the decoration key map, maps to vanilla map_sync
    public static readonly StreamCodec<RegistryFriendlyByteBuf, MapDecorations> StreamCodec =
        new MapDecorationsStreamCodec();

    public MapDecorations With(string id, Decoration decoration)
    {
        var map = Decorations.ToDictionary(pair => pair.Key, pair => pair.Value);
        map[id] = decoration;
        return new MapDecorations(map);
    }

    //Decoration one decoration icon, maps to vanilla MapDecorations.Decoration
    public sealed record Decoration(Holder<MapDecorationType> Type, double X, double Z, float Rotation)
    {
        private static readonly Codec<Holder<MapDecorationType>> MapDecorationTypeCodec =
            GameMapDecorationType.Codec;

        public static readonly Codec<Decoration> Codec = RecordCodecBuilder.Of4(
            MapDecorationTypeCodec.FieldOf("type").ForGetter((Decoration value) => value.Type),
            Codecs.Double.FieldOf("x").ForGetter((Decoration value) => value.X),
            Codecs.Double.FieldOf("z").ForGetter((Decoration value) => value.Z),
            Codecs.Float.FieldOf("rotation").ForGetter((Decoration value) => value.Rotation),
            (type, x, z, rotation) => new Decoration(type, x, z, rotation));
    }
}

//MapDecorationsStreamCodec network codec for the persistent decoration map
internal sealed class MapDecorationsStreamCodec : StreamCodec<RegistryFriendlyByteBuf, MapDecorations>
{
    public MapDecorations Decode(RegistryFriendlyByteBuf buf)
    {
        var count = buf.ReadVarInt();
        var map = new Dictionary<string, MapDecorations.Decoration>(Math.Min(count, ByteBufCodecs.MaxInitialCollectionSize));
        for (var i = 0; i < count; i++)
        {
            var id = buf.ReadString();
            var type = GameMapDecorationType.StreamCodec.Decode(buf);
            var x = buf.ReadDouble();
            var z = buf.ReadDouble();
            var rotation = buf.ReadFloat();
            map[id] = new MapDecorations.Decoration(type, x, z, rotation);
        }
        return new MapDecorations(map);
    }

    public void Encode(RegistryFriendlyByteBuf buf, MapDecorations value)
    {
        buf.WriteVarInt(value.Decorations.Count);
        foreach (var (id, entry) in value.Decorations)
        {
            buf.WriteString(id);
            GameMapDecorationType.StreamCodec.Encode(buf, entry.Type);
            buf.WriteDouble(entry.X);
            buf.WriteDouble(entry.Z);
            buf.WriteFloat(entry.Rotation);
        }
    }
}

//BlockItemStateProperties block state values stored on a block item, maps to vanilla net.minecraft.world.item.component.BlockItemStateProperties
//Applying the values to a BlockState needs the block state definition lookup, so only storage/query is ported
public sealed record BlockItemStateProperties(IReadOnlyDictionary<string, string> Properties)
{
    public static readonly BlockItemStateProperties Empty = new(new Dictionary<string, string>());

    public static readonly Codec<BlockItemStateProperties> Codec =
        Codecs.UnboundedMap(Codecs.String, Codecs.String).Xmap(
            map => new BlockItemStateProperties(map),
            value => value.Properties.ToDictionary(pair => pair.Key, pair => pair.Value));

    //StreamCodec item component network sync codec, maps to vanilla BlockItemStateProperties.STREAM_CODEC
    public static readonly StreamCodec<RegistryFriendlyByteBuf, BlockItemStateProperties> StreamCodec =
        new BlockItemStatePropertiesStreamCodec();

    public bool IsEmpty => Properties.Count == 0;

    //Apply applies the stored property values onto a block state, ignoring unknown properties and values, maps to vanilla BlockItemStateProperties.apply
    public NacreCraft.Registry.State.BlockState Apply(NacreCraft.Registry.State.BlockState state)
    {
        var result = state;
        if (state.Owner is not NacreCraft.Game.World.Level.Block.BlockBehaviour behaviour) return result;
        foreach (var (name, valueName) in Properties)
        {
            if (behaviour.StateDefinition.GetProperty(name) is not { } property) continue;
            if (property.GetValueForName(valueName) is not { } value) continue;
            result = result.SetValue(property, value);
        }
        return result;
    }

    //With stores a property value by its serialized name, maps to vanilla with(Property, T)
    public BlockItemStateProperties With<T>(NacreCraft.Registry.State.Property<T> property, T value)
        where T : IComparable
    {
        var map = Properties.ToDictionary(pair => pair.Key, pair => pair.Value);
        map[property.Name] = property.GetName(value);
        return new BlockItemStateProperties(map);
    }

    //With non-generic overload taking a property and boxed value, maps to vanilla with(Property, T) from reflective state copies
    public BlockItemStateProperties With(NacreCraft.Registry.State.PropertyBase property, object value)
    {
        var map = Properties.ToDictionary(pair => pair.Key, pair => pair.Value);
        map[property.Name] = property.GetNameForValue(value);
        return new BlockItemStateProperties(map);
    }

    //With reads the value from a block state, maps to vanilla with(Property, BlockState)
    public BlockItemStateProperties With<T>(NacreCraft.Registry.State.Property<T> property,
        NacreCraft.Registry.State.BlockState state) where T : IComparable
        => With(property, state.GetValue(property));

    //Get reads a property value by name, maps to vanilla get
    public T? Get<T>(NacreCraft.Registry.State.Property<T> property) where T : IComparable
        => Properties.TryGetValue(property.Name, out var name) && property.TryGetValue(name, out var value)
            ? value
            : default;
}

//BlockItemStatePropertiesStreamCodec network codec for the block state component, maps to vanilla BlockItemStateProperties.STREAM_CODEC
internal sealed class BlockItemStatePropertiesStreamCodec : StreamCodec<RegistryFriendlyByteBuf, BlockItemStateProperties>
{
    private const int MaxStringLength = 32767;
    private const int MaxInitialCollectionSize = 65536;

    public BlockItemStateProperties Decode(RegistryFriendlyByteBuf buf)
    {
        var count = buf.ReadVarInt();
        var map = new Dictionary<string, string>(Math.Min(count, MaxInitialCollectionSize));
        for (var i = 0; i < count; i++)
        {
            var key = buf.ReadString(MaxStringLength);
            var value = buf.ReadString(MaxStringLength);
            map[key] = value;
        }
        return new BlockItemStateProperties(map);
    }

    public void Encode(RegistryFriendlyByteBuf buf, BlockItemStateProperties value)
    {
        buf.WriteVarInt(value.Properties.Count);
        foreach (var (key, propertyValue) in value.Properties)
        {
            buf.WriteString(key, MaxStringLength);
            buf.WriteString(propertyValue, MaxStringLength);
        }
    }
}
