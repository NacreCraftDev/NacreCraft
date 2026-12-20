using NacreCraft.Registry;

namespace NacreCraft.Game.World.References;

//BlockItemId a paired block and item registry key, maps to vanilla net.minecraft.references.BlockItemId
//Used when a block and its item share an id but live in different registries
public sealed record BlockItemId(ResourceKey<Block> Block, ResourceKey<Item> Item)
{
    public static BlockItemId Create(Identifier blockId, Identifier itemId)
        => new(
            ResourceKey<Block>.Create(Registries.BLOCK, blockId),
            ResourceKey<Item>.Create(Registries.ITEM, itemId));

    public static BlockItemId Create(string blockName, string itemName)
        => Create(Identifier.WithDefaultNamespace(blockName), Identifier.WithDefaultNamespace(itemName));

    public static BlockItemId Create(string name)
        => Create(Identifier.WithDefaultNamespace(name), Identifier.WithDefaultNamespace(name));
}
