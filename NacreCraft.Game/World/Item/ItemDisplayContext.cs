using NacreCraft.Codec;
using NacreCraft.Network;

namespace NacreCraft.Game.World.Items;

//ItemDisplayContext the context an item model is rendered in, maps to vanilla net.minecraft.world.item.ItemDisplayContext
public enum ItemDisplayContext
{
    None = 0,
    ThirdPersonLeftHand = 1,
    ThirdPersonRightHand = 2,
    FirstPersonLeftHand = 3,
    FirstPersonRightHand = 4,
    Head = 5,
    Gui = 6,
    Ground = 7,
    Fixed = 8,
    OnShelf = 9,
}

//ItemDisplayContextExtensions codecs and hand/context helpers, maps to vanilla CODEC/BY_ID
public static class ItemDisplayContextExtensions
{
    public static readonly Codec<ItemDisplayContext> Codec = Codecs.String.ComapFlatMap(
        name => TryByName(name) is { } context
            ? DataResult<ItemDisplayContext>.Success(context)
            : DataResult<ItemDisplayContext>.Error(() => $"Unknown display context '{name}'"),
        GetSerializedName);

    public static string GetSerializedName(this ItemDisplayContext context) => context switch
    {
        ItemDisplayContext.None => "none",
        ItemDisplayContext.ThirdPersonLeftHand => "thirdperson_lefthand",
        ItemDisplayContext.ThirdPersonRightHand => "thirdperson_righthand",
        ItemDisplayContext.FirstPersonLeftHand => "firstperson_lefthand",
        ItemDisplayContext.FirstPersonRightHand => "firstperson_righthand",
        ItemDisplayContext.Head => "head",
        ItemDisplayContext.Gui => "gui",
        ItemDisplayContext.Ground => "ground",
        ItemDisplayContext.Fixed => "fixed",
        ItemDisplayContext.OnShelf => "on_shelf",
        _ => "none",
    };

    public static byte GetId(this ItemDisplayContext context) => (byte)context;

    public static bool FirstPerson(this ItemDisplayContext context)
        => context is ItemDisplayContext.FirstPersonLeftHand or ItemDisplayContext.FirstPersonRightHand;

    public static bool LeftHand(this ItemDisplayContext context)
        => context is ItemDisplayContext.FirstPersonLeftHand or ItemDisplayContext.ThirdPersonLeftHand;

    public static ItemDisplayContext ById(int id) => id is >= 0 and <= 9 ? (ItemDisplayContext)id : ItemDisplayContext.None;

    private static ItemDisplayContext? TryByName(string name) => name switch
    {
        "none" => ItemDisplayContext.None,
        "thirdperson_lefthand" => ItemDisplayContext.ThirdPersonLeftHand,
        "thirdperson_righthand" => ItemDisplayContext.ThirdPersonRightHand,
        "firstperson_lefthand" => ItemDisplayContext.FirstPersonLeftHand,
        "firstperson_righthand" => ItemDisplayContext.FirstPersonRightHand,
        "head" => ItemDisplayContext.Head,
        "gui" => ItemDisplayContext.Gui,
        "ground" => ItemDisplayContext.Ground,
        "fixed" => ItemDisplayContext.Fixed,
        "on_shelf" => ItemDisplayContext.OnShelf,
        _ => null,
    };
}
