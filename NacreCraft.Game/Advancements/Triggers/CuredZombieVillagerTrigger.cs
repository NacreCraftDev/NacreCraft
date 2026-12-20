using NacreCraft.Game.Server;

namespace NacreCraft.Game.Advancements.Triggers;

//CuredZombieVillagerTrigger fires when a player cures a zombie villager
//Maps to vanilla net.minecraft.advancements.triggers.CuredZombieVillagerTrigger
public sealed class CuredZombieVillagerTrigger(string name) : CriterionTrigger(name)
{
    public void Trigger(ServerPlayer player)
        => Trigger<Instance>(player, static _ => true);

    public sealed class Instance : CriterionTriggerInstance
    {
    }
}
