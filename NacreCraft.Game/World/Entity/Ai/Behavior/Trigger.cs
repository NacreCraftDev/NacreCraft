using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//Trigger a one-shot behavior body, maps to vanilla net.minecraft.world.entity.ai.behavior.declarative.Trigger
//Unlike Behavior it always succeeds or fails immediately and never spans ticks
public interface Trigger
{
    bool Trigger(ServerLevel level, LivingEntity body, long timestamp);
}
