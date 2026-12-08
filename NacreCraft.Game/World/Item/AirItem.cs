using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items;

//AirItem the air item, maps to vanilla net.minecraft.world.item.AirItem
//Air has no display name and is never obtainable; NC keeps it as a registry placeholder
public sealed class AirItem : Item
{
    public override Identifier Id => Identifier.WithDefaultNamespace("air");
}
