using NacreCraft.Codec;
using NacreCraft.Network;

namespace NacreCraft.Game.World.Entity.Animal.Fish;

//SalmonVariant salmon size variants, maps to vanilla net.minecraft.world.entity.animal.fish.Salmon.Variant
//The enum values are the serialized ids; Medium is the default variant
public enum SalmonVariant
{
    Small = 0,
    Medium = 1,
    Large = 2,
}

//TropicalFishPattern tropical fish pattern variants, maps to vanilla net.minecraft.world.entity.animal.fish.TropicalFish.Pattern
//The enum values are the packed variant ids: 0..5 are small-body patterns and 256..261 are large-body patterns
public enum TropicalFishPattern
{
    Kob = 0,
    Sunstreak = 1,
    Snooper = 2,
    Dasher = 3,
    Brinely = 4,
    Spotty = 5,
    Flopper = 256,
    Stripey = 257,
    Glitter = 258,
    Blockfish = 259,
    Betty = 260,
    Clayfish = 261,
}

//FishVariantCodecs persistence and stream codecs for the fish entity components
public static class FishVariantCodecs
{
    public static readonly Codec<SalmonVariant> SalmonVariantCodec = Codecs.String.ComapFlatMap(
        value => value switch
        {
            "small" => DataResult<SalmonVariant>.Success(SalmonVariant.Small),
            "medium" => DataResult<SalmonVariant>.Success(SalmonVariant.Medium),
            "large" => DataResult<SalmonVariant>.Success(SalmonVariant.Large),
            _ => DataResult<SalmonVariant>.Error(() => $"Unknown salmon variant '{value}'"),
        },
        variant => variant switch
        {
            SalmonVariant.Small => "small",
            SalmonVariant.Large => "large",
            _ => "medium",
        });

    public static readonly StreamCodec<FriendlyByteBuf, SalmonVariant> SalmonVariantStreamCodec =
        ByteBufCodecs.IdMapper(
            id => id switch
            {
                0 => SalmonVariant.Small,
                2 => SalmonVariant.Large,
                _ => SalmonVariant.Medium,
            },
            variant => variant switch
            {
                SalmonVariant.Small => 0,
                SalmonVariant.Large => 2,
                _ => 1,
            });

    public static readonly Codec<TropicalFishPattern> TropicalFishPatternCodec = Codecs.String.ComapFlatMap(
        value => value switch
        {
            "kob" => DataResult<TropicalFishPattern>.Success(TropicalFishPattern.Kob),
            "sunstreak" => DataResult<TropicalFishPattern>.Success(TropicalFishPattern.Sunstreak),
            "snooper" => DataResult<TropicalFishPattern>.Success(TropicalFishPattern.Snooper),
            "dasher" => DataResult<TropicalFishPattern>.Success(TropicalFishPattern.Dasher),
            "brinely" => DataResult<TropicalFishPattern>.Success(TropicalFishPattern.Brinely),
            "spotty" => DataResult<TropicalFishPattern>.Success(TropicalFishPattern.Spotty),
            "flopper" => DataResult<TropicalFishPattern>.Success(TropicalFishPattern.Flopper),
            "stripey" => DataResult<TropicalFishPattern>.Success(TropicalFishPattern.Stripey),
            "glitter" => DataResult<TropicalFishPattern>.Success(TropicalFishPattern.Glitter),
            "blockfish" => DataResult<TropicalFishPattern>.Success(TropicalFishPattern.Blockfish),
            "betty" => DataResult<TropicalFishPattern>.Success(TropicalFishPattern.Betty),
            "clayfish" => DataResult<TropicalFishPattern>.Success(TropicalFishPattern.Clayfish),
            _ => DataResult<TropicalFishPattern>.Error(() => $"Unknown tropical fish pattern '{value}'"),
        },
        pattern => pattern switch
        {
            TropicalFishPattern.Sunstreak => "sunstreak",
            TropicalFishPattern.Snooper => "snooper",
            TropicalFishPattern.Dasher => "dasher",
            TropicalFishPattern.Brinely => "brinely",
            TropicalFishPattern.Spotty => "spotty",
            TropicalFishPattern.Flopper => "flopper",
            TropicalFishPattern.Stripey => "stripey",
            TropicalFishPattern.Glitter => "glitter",
            TropicalFishPattern.Blockfish => "blockfish",
            TropicalFishPattern.Betty => "betty",
            TropicalFishPattern.Clayfish => "clayfish",
            _ => "kob",
        });

    public static readonly StreamCodec<FriendlyByteBuf, TropicalFishPattern> TropicalFishPatternStreamCodec =
        ByteBufCodecs.IdMapper(ById, pattern => (int)pattern);

    //ById maps a packed pattern id to its enum value, falling back to Kob like the vanilla sparse map
    public static TropicalFishPattern ById(int packedId)
        => Enum.IsDefined(typeof(TropicalFishPattern), packedId)
            ? (TropicalFishPattern)packedId
            : TropicalFishPattern.Kob;

    //HasLargeBody whether the pattern belongs to the large-body half of the table, maps to vanilla Pattern.base() == Base.LARGE
    public static bool HasLargeBody(this TropicalFishPattern pattern) => (int)pattern >= 256;
}
