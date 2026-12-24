using NacreCraft.Game.World.Entity;
using Memory = NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//OneShot a behavior that fires its trigger once and immediately stops, maps to vanilla net.minecraft.world.entity.ai.behavior.OneShot
public abstract class OneShot : BehaviorControl, Trigger
{
    private BehaviorControl.Status _status = BehaviorControl.Status.Stopped;

    public BehaviorControl.Status GetStatus() => _status;

    public virtual IReadOnlyCollection<Memory.MemoryModuleType> GetRequiredMemories() => Array.Empty<Memory.MemoryModuleType>();

    public bool TryStart(ServerLevel level, LivingEntity body, long timestamp)
    {
        if (!Trigger(level, body, timestamp)) return false;
        _status = BehaviorControl.Status.Running;
        return true;
    }

    public void TickOrStop(ServerLevel level, LivingEntity body, long timestamp)
        => DoStop(level, body, timestamp);

    public void DoStop(ServerLevel level, LivingEntity body, long timestamp)
        => _status = BehaviorControl.Status.Stopped;

    public virtual string DebugString() => GetType().Name;

    public abstract bool Trigger(ServerLevel level, LivingEntity body, long timestamp);
}
