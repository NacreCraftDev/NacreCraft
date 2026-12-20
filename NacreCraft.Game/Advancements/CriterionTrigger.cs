using NacreCraft.Game.Server;
using NacreCraft.Registry;
using RegistryCriterionTrigger = NacreCraft.Registry.CriterionTrigger<object>;

namespace NacreCraft.Game.Advancements;

//CriterionTrigger base of every advancement trigger, maps to vanilla net.minecraft.advancements.triggers.CriterionTrigger
//Triggers are registry elements; the non-generic base is what BuiltInRegistries.TRIGGER_TYPES stores, and the typed
//Trigger<TInstance> helper lets each concrete trigger apply its own instance condition without a parallel listener map
public abstract class CriterionTrigger : RegistryCriterionTrigger
{
    public Identifier Id { get; }

    protected CriterionTrigger(string name) => Id = Identifier.WithDefaultNamespace(name);

    //Trigger grants every matching listener of this trigger for the player, maps to vanilla trigger(ServerPlayer, Predicate)
    protected void Trigger<TInstance>(ServerPlayer player, Func<TInstance, bool> predicate)
        where TInstance : CriterionTriggerInstance
    {
        var advancements = player.Advancements;
        if (advancements is null) return;
        //Snapshot first: granting a criterion can complete an advancement and mutate the listener table
        foreach (var listener in advancements.GetListeners(this).ToArray())
            if (listener.Instance is TInstance instance && predicate(instance))
                advancements.Grant(listener.Advancement, listener.Name);
    }

    public override string ToString() => Id.ToString();
}
