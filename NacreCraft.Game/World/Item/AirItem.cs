using NacreCraft.Game.World.Items;
using NacreCraft.Registry;
using ChatComponent = NacreCraft.Network.Chat.Component;

namespace NacreCraft.Game.World.Items;

//AirItem the air item, maps to vanilla net.minecraft.world.item.AirItem
//Air has no display name and is never obtainable; NC keeps it as a registry placeholder
public sealed class AirItem : Item
{
    public override Identifier Id => Identifier.WithDefaultNamespace("air");

    //GetName air uses the item_name component or an empty component, maps to vanilla AirItem.getName
    public ChatComponent GetName(ItemStack stack)
        => stack.Get<object>(DataComponents.ITEM_NAME) as ChatComponent ?? ChatComponent.Empty();
}
