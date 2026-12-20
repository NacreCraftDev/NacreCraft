using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Registry;

namespace NacreCraft.Game.Advancements.Triggers;

//UsingItemTrigger the player started using an item, maps to vanilla net.minecraft.advancements.triggers.UsingItemTrigger
public sealed class UsingItemTrigger(string name) : CriterionTrigger(name)
{
    public void Trigger(ServerPlayer player, ItemStack item)
        => Trigger<Instance>(player, instance => instance.Matches(item));

    public sealed class Instance : CriterionTriggerInstance
    {
        private readonly HashSet<Identifier>? _items;

        public Instance(IEnumerable<Identifier>? items = null)
            => _items = items is null ? null : new HashSet<Identifier>(items);

        public bool Matches(ItemStack item)
            => _items is not { Count: > 0 } || !item.IsEmpty() && _items.Contains(item.GetItem().Id);
    }
}
