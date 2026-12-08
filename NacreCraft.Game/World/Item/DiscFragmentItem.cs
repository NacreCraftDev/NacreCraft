using NacreCraft.Network.Chat;
using ChatComponent = NacreCraft.Network.Chat.Component;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items;

//DiscFragmentItem a music disc fragment, maps to vanilla net.minecraft.world.item.DiscFragmentItem
//The tooltip shows the ".<name>.desc" translation; the tooltip pipeline is still in the renderer
public sealed class DiscFragmentItem(string name) : Item
{
    private readonly string _descriptionId = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_descriptionId);

    public ChatComponent GetDisplayName()
        => ChatComponent.Translatable(_descriptionId + ".desc").WithStyle(ChatFormatting.Gray);
}
