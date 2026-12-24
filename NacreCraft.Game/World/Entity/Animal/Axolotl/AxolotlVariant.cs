using NacreCraft.Codec;
using NacreCraft.Network;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Entity.Animal.Axolotl;

//AxolotlVariant axolotl color variants, maps to vanilla net.minecraft.world.entity.animal.axolotl.Axolotl.Variant
//The enum values are the serialized ids; Lucy is the default variant and Blue is the rare non-common one
public enum AxolotlVariant
{
    Lucy = 0,
    Wild = 1,
    Gold = 2,
    Cyan = 3,
    Blue = 4,
}

//AxolotlVariantCodecs persistence, stream and spawn helpers for the axolotl variant component
public static class AxolotlVariantCodecs
{
    public static readonly Codec<AxolotlVariant> Codec = Codecs.String.ComapFlatMap(
        value => value switch
        {
            "lucy" => DataResult<AxolotlVariant>.Success(AxolotlVariant.Lucy),
            "wild" => DataResult<AxolotlVariant>.Success(AxolotlVariant.Wild),
            "gold" => DataResult<AxolotlVariant>.Success(AxolotlVariant.Gold),
            "cyan" => DataResult<AxolotlVariant>.Success(AxolotlVariant.Cyan),
            "blue" => DataResult<AxolotlVariant>.Success(AxolotlVariant.Blue),
            _ => DataResult<AxolotlVariant>.Error(() => $"Unknown axolotl variant '{value}'"),
        },
        variant => variant switch
        {
            AxolotlVariant.Wild => "wild",
            AxolotlVariant.Gold => "gold",
            AxolotlVariant.Cyan => "cyan",
            AxolotlVariant.Blue => "blue",
            _ => "lucy",
        });

    public static readonly StreamCodec<FriendlyByteBuf, AxolotlVariant> StreamCodec =
        ByteBufCodecs.IdMapper(ById, variant => (int)variant);

    //ById maps an id to the variant, clamping out-of-range ids to Lucy like the vanilla continuous ByIdMap
    public static AxolotlVariant ById(int id)
        => id is >= 0 and <= 4 ? (AxolotlVariant)id : AxolotlVariant.Lucy;

    //IsCommon whether this variant is one of the four common colors
    public static bool IsCommon(this AxolotlVariant variant) => variant != AxolotlVariant.Blue;

    //RandomSpawnVariant picks a random common or rare variant, maps to vanilla getCommonSpawnVariant/getRareSpawnVariant
    public static AxolotlVariant RandomSpawnVariant(RandomSource random, bool common)
    {
        if (!common) return AxolotlVariant.Blue;
        return random.NextInt(4) switch
        {
            0 => AxolotlVariant.Lucy,
            1 => AxolotlVariant.Wild,
            2 => AxolotlVariant.Gold,
            _ => AxolotlVariant.Cyan,
        };
    }
}
