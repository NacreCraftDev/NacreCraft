using NacreCraft.Game.World.Entity;
using Memory = NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//DoNothing a behavior that occupies an activity slot for a random duration, maps to vanilla net.minecraft.world.entity.ai.behavior.DoNothing
public sealed class DoNothing(int minDuration, int maxDuration) : BehaviorControl
{
    private BehaviorControl.Status _status = BehaviorControl.Status.Stopped;
    private long _endTimestamp;

    public BehaviorControl.Status GetStatus() => _status;

    public IReadOnlyCollection<Memory.MemoryModuleType> GetRequiredMemories() => Array.Empty<Memory.MemoryModuleType>();

    public bool TryStart(ServerLevel level, LivingEntity body, long timestamp)
    {
        _status = BehaviorControl.Status.Running;
        var duration = minDuration + body.GetRandom().NextInt(maxDuration + 1 - minDuration);
        _endTimestamp = timestamp + duration;
        return true;
    }

    public void TickOrStop(ServerLevel level, LivingEntity body, long timestamp)
    {
        if (timestamp > _endTimestamp) DoStop(level, body, timestamp);
    }

    public void DoStop(ServerLevel level, LivingEntity body, long timestamp)
        => _status = BehaviorControl.Status.Stopped;

    public string DebugString() => GetType().Name;
}
