using NacreCraft.Codec;
using NacreCraft.Network;

namespace NacreCraft.Game.World.Maps;

//MapId saved map identifier, maps to vanilla net.minecraft.world.level.saveddata.maps.MapId
public sealed record MapId(int Id)
{
    public static readonly Codec<MapId> Codec = Codecs.Int.Xmap(id => new MapId(id), value => value.Id);

    public static readonly StreamCodec<RegistryFriendlyByteBuf, MapId> StreamCodec =
        ByteBufCodecs.VarInt.Map(id => new MapId(id), value => value.Id);

    //Key the saved data file key for this map, maps to vanilla key
    public string Key => "maps/" + Id;

    public override string ToString() => $"MapId[{Id}]";
}
