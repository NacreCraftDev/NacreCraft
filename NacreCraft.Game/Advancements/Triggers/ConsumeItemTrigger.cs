using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Registry;

namespace NacreCraft.Game.Advancements.Triggers;

//ConsumeItemTrigger the player consumed an item, maps to vanilla net.minecraft.advancements.triggers.ConsumeItemTrigger
public sealed class ConsumeItemTrigger(string name) : CriterionTrigger(name)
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
