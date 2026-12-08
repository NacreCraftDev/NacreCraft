using NacreCraft.Codec;
using NacreCraft.Network;
using NacreCraft.Network.Chat;

namespace NacreCraft.Game.World.Items;

//Rarity item rarity and tooltip color, maps to vanilla net.minecraft.world.item.Rarity
public enum Rarity
{
    Common = 0,
    Uncommon = 1,
    Rare = 2,
    Epic = 3,
}

//RarityExtensions codecs and color lookup, maps to vanilla CODEC/BY_ID/STREAM_CODEC/color
public static class RarityExtensions
{
    public static readonly Codec<Rarity> Codec = Codecs.String.ComapFlatMap(
        name => TryByName(name) is { } rarity
            ? DataResult<Rarity>.Success(rarity)
            : DataResult<Rarity>.Error(() => $"Unknown rarity '{name}'"),
        GetSerializedName);

    public static readonly StreamCodec<FriendlyByteBuf, Rarity> StreamCodec =
        ByteBufCodecs.VarInt.Map(ById, value => (int)value);

    public static string GetSerializedName(this Rarity rarity) => rarity switch
    {
        Rarity.Common => "common",
        Rarity.Uncommon => "uncommon",
        Rarity.Rare => "rare",
        Rarity.Epic => "epic",
        _ => "common",
    };

    public static ChatFormatting Color(this Rarity rarity) => rarity switch
    {
        Rarity.Common => ChatFormatting.White,
        Rarity.Uncommon => ChatFormatting.Yellow,
        Rarity.Rare => ChatFormatting.Aqua,
        Rarity.Epic => ChatFormatting.LightPurple,
        _ => ChatFormatting.White,
    };

    public static Rarity ById(int id) => id is >= 0 and <= 3 ? (Rarity)id : Rarity.Common;

    private static Rarity? TryByName(string name) => name switch
    {
        "common" => Rarity.Common,
        "uncommon" => Rarity.Uncommon,
        "rare" => Rarity.Rare,
        "epic" => Rarity.Epic,
        _ => null,
    };
}
