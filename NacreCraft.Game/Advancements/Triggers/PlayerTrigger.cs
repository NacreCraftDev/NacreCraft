using NacreCraft.Game.Server;

namespace NacreCraft.Game.Advancements.Triggers;

//PlayerTrigger a trigger that runs a player condition, maps to vanilla net.minecraft.advancements.triggers.PlayerTrigger
//Location, tick, sleep, raid-win and omen share this trigger in vanilla; the condition is supplied by the criterion data
public sealed class PlayerTrigger(string name) : CriterionTrigger(name)
{
    public void Trigger(ServerPlayer player) => Trigger<Instance>(player, instance => instance.Matches(player));

    public sealed class Instance : CriterionTriggerInstance
    {
        private readonly Func<ServerPlayer, bool> _condition;

        public Instance(Func<ServerPlayer, bool>? condition = null) => _condition = condition ?? (static _ => true);

        public bool Matches(ServerPlayer player) => _condition(player);
    }
}
