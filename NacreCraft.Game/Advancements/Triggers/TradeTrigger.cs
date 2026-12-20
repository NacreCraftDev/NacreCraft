using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Registry;

namespace NacreCraft.Game.Advancements.Triggers;

//TradeTrigger the player completed a villager trade, maps to vanilla net.minecraft.advancements.triggers.TradeTrigger
public sealed class TradeTrigger(string name) : CriterionTrigger(name)
{
    public void Trigger(ServerPlayer player, ItemStack result)
        => Trigger<Instance>(player, instance => instance.Matches(result));

    public sealed class Instance : CriterionTriggerInstance
    {
        private readonly HashSet<Identifier>? _items;

        public Instance(IEnumerable<Identifier>? items = null)
            => _items = items is null ? null : new HashSet<Identifier>(items);

        public bool Matches(ItemStack result)
            => _items is not { Count: > 0 } || !result.IsEmpty() && _items.Contains(result.GetItem().Id);
    }
}
