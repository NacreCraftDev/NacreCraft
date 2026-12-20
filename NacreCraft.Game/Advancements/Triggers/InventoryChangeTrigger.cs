using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Registry;

namespace NacreCraft.Game.Advancements.Triggers;

//InventoryChangeTrigger the player's inventory changed and now contains the required items, maps to vanilla InventoryChangeTrigger
public sealed class InventoryChangeTrigger(string name) : CriterionTrigger(name)
{
    public void Trigger(ServerPlayer player, ItemStack? changed = null)
        => Trigger<Instance>(player, instance => instance.Matches(player, changed));

    public sealed class Instance : CriterionTriggerInstance
    {
        private readonly HashSet<Identifier>? _items;
        private readonly int _minCount;
        private readonly int _maxCount;

        public Instance(IEnumerable<Identifier>? items = null, int minCount = 0, int maxCount = int.MaxValue)
        {
            _items = items is null ? null : new HashSet<Identifier>(items);
            _minCount = minCount;
            _maxCount = maxCount;
        }

        public bool Matches(ServerPlayer player, ItemStack? changed)
        {
            if (_items is not { Count: > 0 }) return true;

            var count = 0;
            for (var slot = 0; slot < player.Inventory.Size; slot++)
            {
                var stack = player.Inventory.GetItem(slot);
                if (!stack.IsEmpty() && _items.Contains(stack.GetItem().Id)) count += stack.GetCount();
            }

            //A caller may test the stack before it is inserted; count it when the inventory scan did not see it
            if (changed is { } stackToCheck && !stackToCheck.IsEmpty() && _items.Contains(stackToCheck.GetItem().Id))
                count = Math.Max(count, stackToCheck.GetCount());

            return count >= _minCount && count <= _maxCount;
        }
    }
}
