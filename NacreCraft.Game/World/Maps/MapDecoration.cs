using NacreCraft.Codec;
using NacreCraft.Network;
using NacreCraft.Registry;
using ChatComponent = NacreCraft.Network.Chat.Component;

namespace NacreCraft.Game.World.Maps;

//MapDecoration one decoration icon drawn on a map, maps to vanilla net.minecraft.world.level.saveddata.maps.MapDecoration
public sealed record MapDecoration
{
    public MapDecoration(Holder<NacreCraft.Registry.MapDecorationType> type, sbyte x, sbyte y, sbyte rot,
        Optional<ChatComponent> name, bool maskRotation = true)
    {
        Type = type;
        X = x;
        Y = y;
        Rot = (sbyte)(maskRotation ? rot & 15 : rot);
        Name = name;
    }

    public Holder<NacreCraft.Registry.MapDecorationType> Type { get; }
    public sbyte X { get; }
    public sbyte Y { get; }
    public sbyte Rot { get; }
    public Optional<ChatComponent> Name { get; }

    //StreamCodec network codec, maps to vanilla STREAM_CODEC
    public static readonly StreamCodec<RegistryFriendlyByteBuf, MapDecoration> StreamCodec =
        new MapDecorationStreamCodec();

    //GetSpriteLocation the texture sprite of the decoration type, maps to vanilla getSpriteLocation
    public Identifier GetSpriteLocation() => Type.Value.AssetId;

    //RenderOnFrame whether the decoration is shown on item frames, maps to vanilla renderOnFrame
    public bool RenderOnFrame() => Type.Value.ShowOnItemFrame;
}

internal sealed class MapDecorationStreamCodec : StreamCodec<RegistryFriendlyByteBuf, MapDecoration>
{
    public MapDecoration Decode(RegistryFriendlyByteBuf buf)
    {
        var type = MapDecorationType.StreamCodec.Decode(buf);
        var x = buf.ReadByte();
        var y = buf.ReadByte();
        var rot = buf.ReadByte();
        var name = buf.ReadBoolean()
            ? Optional<ChatComponent>.Of(ComponentSerialization.StreamCodec.Decode(buf))
            : Optional<ChatComponent>.Empty();
        return new MapDecoration(type, (sbyte)x, (sbyte)y, (sbyte)rot, name, false);
    }

    public void Encode(RegistryFriendlyByteBuf buf, MapDecoration value)
    {
        MapDecorationType.StreamCodec.Encode(buf, value.Type);
        buf.WriteByte((byte)value.X);
        buf.WriteByte((byte)value.Y);
        buf.WriteByte((byte)value.Rot);
        buf.WriteBoolean(value.Name.IsPresent);
        if (value.Name.IsPresent) ComponentSerialization.StreamCodec.Encode(buf, value.Name.Get());
    }
}
