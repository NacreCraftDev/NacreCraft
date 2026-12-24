using NacreCraft.Codec;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Entity;

//PlayerModelPart a togglable part of the player model, maps to vanilla net.minecraft.world.entity.player.PlayerModelPart
//The bit index matches the vanilla model customization byte
public enum PlayerModelPart
{
    Cape,
    Jacket,
    LeftSleeve,
    RightSleeve,
    LeftPants,
    RightPants,
    Hat,
}

//PlayerModelPartExtensions bit mask and serialized name helpers, maps to the vanilla getMask/getId/getSerializedName
public static class PlayerModelPartExtensions
{
    //AllParts every model part in the vanilla declaration order
    public static readonly PlayerModelPart[] AllParts = Enum.GetValues<PlayerModelPart>();

    public static byte GetMask(this PlayerModelPart part) => (byte)(1 << (int)part);

    public static int GetBit(this PlayerModelPart part) => (int)part;

    //GetId returns the lowercase serialized identifier, maps to vanilla PlayerModelPart.getId
    public static string GetId(this PlayerModelPart part) => part switch
    {
        PlayerModelPart.Cape => "cape",
        PlayerModelPart.Jacket => "jacket",
        PlayerModelPart.LeftSleeve => "left_sleeve",
        PlayerModelPart.RightSleeve => "right_sleeve",
        PlayerModelPart.LeftPants => "left_pants_leg",
        PlayerModelPart.RightPants => "right_pants_leg",
        PlayerModelPart.Hat => "hat",
        _ => throw new ArgumentOutOfRangeException(nameof(part))
    };

    public static string GetSerializedName(this PlayerModelPart part) => part.GetId();

    public static NacreCraft.Network.Chat.Component GetName(this PlayerModelPart part)
        => NacreCraft.Network.Chat.Component.Translatable("options.modelPart." + part.GetId());

    public static PlayerModelPart? TryByName(string name) => name switch
    {
        "cape" => PlayerModelPart.Cape,
        "jacket" => PlayerModelPart.Jacket,
        "left_sleeve" => PlayerModelPart.LeftSleeve,
        "right_sleeve" => PlayerModelPart.RightSleeve,
        "left_pants_leg" => PlayerModelPart.LeftPants,
        "right_pants_leg" => PlayerModelPart.RightPants,
        "hat" => PlayerModelPart.Hat,
        _ => null
    };

    public static readonly Codec<PlayerModelPart> Codec = new StringEnumCodec<PlayerModelPart>(
        (PlayerModelPart.Cape, "cape"),
        (PlayerModelPart.Jacket, "jacket"),
        (PlayerModelPart.LeftSleeve, "left_sleeve"),
        (PlayerModelPart.RightSleeve, "right_sleeve"),
        (PlayerModelPart.LeftPants, "left_pants_leg"),
        (PlayerModelPart.RightPants, "right_pants_leg"),
        (PlayerModelPart.Hat, "hat"));

    public static readonly Codec<PlayerModelPart> CODEC = Codec;
}
