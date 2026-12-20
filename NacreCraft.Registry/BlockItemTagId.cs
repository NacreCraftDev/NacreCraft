namespace NacreCraft.Registry;

//BlockItemTagId a paired block/item tag key, maps to vanilla net.minecraft.tags.BlockItemTagId
public sealed record BlockItemTagId(TagKey<Block> Block, TagKey<Item> Item)
{
    public static BlockItemTagId Create(Identifier blockId, Identifier itemId)
        => new(
            TagKey<Block>.Create(Registries.BLOCK, blockId),
            TagKey<Item>.Create(Registries.ITEM, itemId));

    public static BlockItemTagId Create(string blockName, string itemName)
        => Create(Identifier.WithDefaultNamespace(blockName), Identifier.WithDefaultNamespace(itemName));

    public static BlockItemTagId Create(string name)
    {
        var id = Identifier.WithDefaultNamespace(name);
        return Create(id, id);
    }
}
