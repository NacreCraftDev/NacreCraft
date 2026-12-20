using NacreCraft.Game.World.Entity;
using Memory = NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//Behavior a brain behavior with a memory entry condition and a random duration, maps to vanilla net.minecraft.world.entity.ai.behavior.Behavior
public abstract class Behavior : BehaviorControl
{
    public const int DefaultDuration = 60;

    protected readonly IReadOnlyDictionary<Memory.MemoryModuleType, MemoryStatus> EntryCondition;

    private BehaviorControl.Status _status = BehaviorControl.Status.Stopped;
    private long _endTimestamp;
    private readonly int _minDuration;
    private readonly int _maxDuration;

    protected Behavior(IReadOnlyDictionary<Memory.MemoryModuleType, MemoryStatus> entryCondition)
        : this(entryCondition, DefaultDuration)
    {
    }

    protected Behavior(IReadOnlyDictionary<Memory.MemoryModuleType, MemoryStatus> entryCondition, int timeOutDuration)
        : this(entryCondition, timeOutDuration, timeOutDuration)
    {
    }

    protected Behavior(IReadOnlyDictionary<Memory.MemoryModuleType, MemoryStatus> entryCondition, int minDuration, int maxDuration)
    {
        EntryCondition = entryCondition;
        _minDuration = minDuration;
        _maxDuration = maxDuration;
    }

    public BehaviorControl.Status GetStatus() => _status;

    public IReadOnlyCollection<Memory.MemoryModuleType> GetRequiredMemories()
        => EntryCondition.Keys.ToArray();

    public bool TryStart(ServerLevel level, LivingEntity body, long timestamp)
    {
        if (!HasRequiredMemories(body) || !CheckExtraStartConditions(level, body)) return false;
        _status = BehaviorControl.Status.Running;
        var duration = _minDuration + body.GetRandom().NextInt(_maxDuration + 1 - _minDuration);
        _endTimestamp = timestamp + duration;
        Start(level, body, timestamp);
        return true;
    }

    public void TickOrStop(ServerLevel level, LivingEntity body, long timestamp)
    {
        if (!TimedOut(timestamp) && CanStillUse(level, body, timestamp))
        {
            Tick(level, body, timestamp);
            return;
        }

        DoStop(level, body, timestamp);
    }

    public void DoStop(ServerLevel level, LivingEntity body, long timestamp)
    {
        _status = BehaviorControl.Status.Stopped;
        Stop(level, body, timestamp);
    }

    protected virtual void Start(ServerLevel level, LivingEntity body, long timestamp)
    {
    }

    protected virtual void Tick(ServerLevel level, LivingEntity body, long timestamp)
    {
    }

    protected virtual void Stop(ServerLevel level, LivingEntity body, long timestamp)
    {
    }

    protected virtual bool CanStillUse(ServerLevel level, LivingEntity body, long timestamp) => false;

    protected virtual bool TimedOut(long timestamp) => timestamp > _endTimestamp;

    protected virtual bool CheckExtraStartConditions(ServerLevel level, LivingEntity body) => true;

    public virtual string DebugString() => GetType().Name;

    //HasRequiredMemories whether every declared memory condition currently holds, maps to vanilla hasRequiredMemories
    protected bool HasRequiredMemories(LivingEntity body)
    {
        var brain = body.GetBrain();
        foreach (var entry in EntryCondition)
            if (!brain.CheckMemory(entry.Key, entry.Value))
                return false;
        return true;
    }
}

//Behavior<T> typed behavior base restricting the body type, maps to vanilla Behavior<E>
public abstract class Behavior<T> : Behavior where T : LivingEntity
{
    protected Behavior(IReadOnlyDictionary<Memory.MemoryModuleType, MemoryStatus> entryCondition)
        : base(entryCondition)
    {
    }

    protected Behavior(IReadOnlyDictionary<Memory.MemoryModuleType, MemoryStatus> entryCondition, int timeOutDuration)
        : base(entryCondition, timeOutDuration)
    {
    }

    protected Behavior(IReadOnlyDictionary<Memory.MemoryModuleType, MemoryStatus> entryCondition, int minDuration, int maxDuration)
        : base(entryCondition, minDuration, maxDuration)
    {
    }

    protected sealed override void Start(ServerLevel level, LivingEntity body, long timestamp)
        => StartTyped(level, (T)body, timestamp);

    protected sealed override void Tick(ServerLevel level, LivingEntity body, long timestamp)
        => TickTyped(level, (T)body, timestamp);

    protected sealed override void Stop(ServerLevel level, LivingEntity body, long timestamp)
        => StopTyped(level, (T)body, timestamp);

    protected sealed override bool CanStillUse(ServerLevel level, LivingEntity body, long timestamp)
        => CanStillUseTyped(level, (T)body, timestamp);

    protected sealed override bool CheckExtraStartConditions(ServerLevel level, LivingEntity body)
        => CheckExtraStartConditionsTyped(level, (T)body);

    protected virtual void StartTyped(ServerLevel level, T body, long timestamp)
    {
    }

    protected virtual void TickTyped(ServerLevel level, T body, long timestamp)
    {
    }

    protected virtual void StopTyped(ServerLevel level, T body, long timestamp)
    {
    }

    protected virtual bool CanStillUseTyped(ServerLevel level, T body, long timestamp) => false;

    protected virtual bool CheckExtraStartConditionsTyped(ServerLevel level, T body) => true;
}
