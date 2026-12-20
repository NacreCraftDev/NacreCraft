using NacreCraft.Game.Server;

namespace NacreCraft.Game.Advancements.Triggers;

//ImpossibleTrigger a trigger that can never fire, maps to vanilla net.minecraft.advancements.triggers.ImpossibleTrigger
public sealed class ImpossibleTrigger(string name) : CriterionTrigger(name)
{
    public void Trigger(ServerPlayer player)
    {
    }
}
