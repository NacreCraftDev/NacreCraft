using NacreCraft.Game.Server;
using NacreCraft.Registry;

namespace NacreCraft.Game.Advancements.Triggers;

//ChangeDimensionTrigger the player changed dimension, maps to vanilla net.minecraft.advancements.triggers.ChangeDimensionTrigger
public sealed class ChangeDimensionTrigger(string name) : CriterionTrigger(name)
{
    public void Trigger(ServerPlayer player, Identifier from, Identifier to)
        => Trigger<Instance>(player, instance => instance.Matches(from, to));

    public sealed class Instance : CriterionTriggerInstance
    {
        private readonly Identifier? _from;
        private readonly Identifier? _to;

        public Instance(Identifier? from = null, Identifier? to = null)
        {
            _from = from;
            _to = to;
        }

        public bool Matches(Identifier from, Identifier to)
            => (_from is null || _from == from) && (_to is null || _to == to);
    }
}
