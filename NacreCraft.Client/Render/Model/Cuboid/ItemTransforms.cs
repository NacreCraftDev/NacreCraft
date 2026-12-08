using System.Text.Json;
using NacreCraft.Game.World.Items;

namespace NacreCraft.Client.Render.Model.Cuboid;

//ItemTransforms the nine display-context transforms of an item model, maps to
//net.minecraft.client.resources.model.cuboid.ItemTransforms
public sealed record ItemTransforms(
    ItemTransform ThirdPersonLeftHand,
    ItemTransform ThirdPersonRightHand,
    ItemTransform FirstPersonLeftHand,
    ItemTransform FirstPersonRightHand,
    ItemTransform Head,
    ItemTransform Gui,
    ItemTransform Ground,
    ItemTransform Fixed,
    ItemTransform FixedFromBottom)
{
    public static readonly ItemTransforms NoTransforms = new(
        ItemTransform.NoTransform, ItemTransform.NoTransform, ItemTransform.NoTransform,
        ItemTransform.NoTransform, ItemTransform.NoTransform, ItemTransform.NoTransform,
        ItemTransform.NoTransform, ItemTransform.NoTransform, ItemTransform.NoTransform);

    public ItemTransform GetTransform(ItemDisplayContext context) => context switch
    {
        ItemDisplayContext.ThirdPersonLeftHand => ThirdPersonLeftHand,
        ItemDisplayContext.ThirdPersonRightHand => ThirdPersonRightHand,
        ItemDisplayContext.FirstPersonLeftHand => FirstPersonLeftHand,
        ItemDisplayContext.FirstPersonRightHand => FirstPersonRightHand,
        ItemDisplayContext.Head => Head,
        ItemDisplayContext.Gui => Gui,
        ItemDisplayContext.Ground => Ground,
        ItemDisplayContext.Fixed => Fixed,
        ItemDisplayContext.OnShelf => FixedFromBottom,
        _ => ItemTransform.NoTransform
    };

    public static ItemTransforms Parse(JsonElement display)
    {
        var thirdPersonRight = ParseOne(display, ItemDisplayContext.ThirdPersonRightHand);
        var thirdPersonLeft = ParseOne(display, ItemDisplayContext.ThirdPersonLeftHand);
        if (thirdPersonLeft == ItemTransform.NoTransform) thirdPersonLeft = thirdPersonRight;
        var firstPersonRight = ParseOne(display, ItemDisplayContext.FirstPersonRightHand);
        var firstPersonLeft = ParseOne(display, ItemDisplayContext.FirstPersonLeftHand);
        if (firstPersonLeft == ItemTransform.NoTransform) firstPersonLeft = firstPersonRight;
        return new ItemTransforms(
            thirdPersonLeft,
            thirdPersonRight,
            firstPersonLeft,
            firstPersonRight,
            ParseOne(display, ItemDisplayContext.Head),
            ParseOne(display, ItemDisplayContext.Gui),
            ParseOne(display, ItemDisplayContext.Ground),
            ParseOne(display, ItemDisplayContext.Fixed),
            ParseOne(display, ItemDisplayContext.OnShelf));
    }

    private static ItemTransform ParseOne(JsonElement display, ItemDisplayContext context)
        => display.TryGetProperty(context.GetSerializedName(), out var node)
            ? ItemTransform.Parse(node)
            : ItemTransform.NoTransform;
}
