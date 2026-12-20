using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;

namespace NacreCraft.Game.Advancements.Triggers;

//ItemUsedOnLocationTrigger the player used an item on a block or placed a block, maps to vanilla ItemUsedOnLocationTrigger
//The same class serves placed_block, item_used_on_block and any_block_use, exactly like the three vanilla fields
public sealed class ItemUsedOnLocationTrigger(string name) : CriterionTrigger(name)
{
    public void Trigger(ServerPlayer player, BlockPos pos, ItemStack? tool)
    {
        var state = player.Level?.GetBlockState(pos);
        Trigger<Instance>(player, instance => instance.Matches(state?.Owner, tool));
    }

    public void Trigger(ServerPlayer player, BlockState state, ItemStack? tool)
        => Trigger<Instance>(player, instance => instance.Matches(state.Owner, tool));

    public sealed class Instance : CriterionTriggerInstance
    {
        private readonly HashSet<Identifier>? _blocks;
        private readonly HashSet<Identifier>? _items;

        public Instance(IEnumerable<Identifier>? blocks = null, IEnumerable<Identifier>? items = null)
        {
            _blocks = blocks is null ? null : new HashSet<Identifier>(blocks);
            _items = items is null ? null : new HashSet<Identifier>(items);
        }

        public bool Matches(Block? block, ItemStack? tool)
        {
            if (_blocks is { Count: > 0 } && (block is null || !_blocks.Contains(block.Id))) return false;
            if (_items is { Count: > 0 })
            {
                if (tool is null || tool.IsEmpty()) return false;
                if (!_items.Contains(tool.GetItem().Id)) return false;
            }
            return true;
        }
    }
}
