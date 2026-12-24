using NacreCraft.Codec;
using NacreCraft.Network;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Maps;

//MapDecorationType description of a map decoration icon, maps to vanilla net.minecraft.world.level.saveddata.maps.MapDecorationType
public sealed record MapDecorationType(
    Identifier AssetId,
    bool ShowOnItemFrame,
    int MapColor,
    bool ExplorationMapElement,
    bool TrackCount) : NacreCraft.Registry.MapDecorationType
{
    public const int NoMapColor = -1;

    //Codec resolves a decoration type holder by registry name, maps to vanilla CODEC
    public static readonly Codec<Holder<NacreCraft.Registry.MapDecorationType>> Codec =
        HolderSetCodecs.MapDecorationTypeRef;

    //StreamCodec writes the registry holder through the map decoration type registry, maps to vanilla STREAM_CODEC
    public static readonly StreamCodec<RegistryFriendlyByteBuf, Holder<NacreCraft.Registry.MapDecorationType>> StreamCodec =
        new MapDecorationTypeStreamCodec();

    public bool HasMapColor => MapColor != NoMapColor;

    private sealed class MapDecorationTypeStreamCodec
        : StreamCodec<RegistryFriendlyByteBuf, Holder<NacreCraft.Registry.MapDecorationType>>
    {
        private readonly StreamCodec<RegistryFriendlyByteBuf, Holder<NacreCraft.Registry.MapDecorationType>> _inner =
            ByteBufCodecs.RegistryValue(Registries.MAP_DECORATION_TYPE)
                .Map(value => (Holder<NacreCraft.Registry.MapDecorationType>)BuiltInRegistries.MAP_DECORATION_TYPE.WrapAsHolder(value),
                    holder => holder.Value);

        public Holder<NacreCraft.Registry.MapDecorationType> Decode(RegistryFriendlyByteBuf buf)
            => _inner.Decode(buf);

        public void Encode(RegistryFriendlyByteBuf buf, Holder<NacreCraft.Registry.MapDecorationType> value)
            => _inner.Encode(buf, value);
    }
}
