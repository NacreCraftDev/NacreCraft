using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//BehaviorControl one runnable brain behavior, maps to vanilla net.minecraft.world.entity.ai.behavior.BehaviorControl
public interface BehaviorControl
{
    //Status whether this behavior is currently running, maps to vanilla Behavior.Status
    enum Status
    {
        Stopped,
        Running,
    }

    BehaviorControl.Status GetStatus();

    //GetRequiredMemories the memory types this behavior reads or writes, used for activity scheduling
    IReadOnlyCollection<MemoryModuleType> GetRequiredMemories();

    //TryStart attempts to start the behavior at the given game timestamp, maps to vanilla tryStart
    bool TryStart(ServerLevel level, LivingEntity body, long timestamp);

    //TickOrStop ticks a running behavior and stops it when its conditions no longer hold
    void TickOrStop(ServerLevel level, LivingEntity body, long timestamp);

    //DoStop unconditionally stops the behavior
    void DoStop(ServerLevel level, LivingEntity body, long timestamp);

    string DebugString();
}
