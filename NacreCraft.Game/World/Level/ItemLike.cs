using NacreCraft.Game.World.Items;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Level;

//ItemLike something that can be taken as an item, maps to vanilla net.minecraft.world.level.ItemLike
//NC stores items and blocks in separate registry-layer types, so this is a value wrapper with implicit conversions
public readonly struct ItemLike
{
    private readonly Item? _item;
    private readonly NacreCraft.Registry.Block? _block;

    public ItemLike(Item item)
    {
        _item = item;
        _block = null;
    }

    public ItemLike(NacreCraft.Registry.Block block)
    {
        _item = null;
        _block = block;
    }

    public Item AsItem()
    {
        if (_item is not null) return _item;
        if (_block is not null)
        {
            var item = NacreCraft.Game.World.Items.Items.ItemForBlock(_block);
            if (item is not null) return item;
            throw new InvalidOperationException($"Block {_block.Id} has no item form");
        }
        throw new InvalidOperationException("ItemLike is empty");
    }

    public static implicit operator ItemLike(Item item) => new(item);

    public static implicit operator ItemLike(NacreCraft.Registry.Block block) => new(block);
}
