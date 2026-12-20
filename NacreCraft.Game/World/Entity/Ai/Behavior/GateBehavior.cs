using NacreCraft.Game.World.Entity;
using Memory = NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//GateBehavior runs a weighted set of child behaviors behind one entry condition, maps to vanilla net.minecraft.world.entity.ai.behavior.GateBehavior
public class GateBehavior : BehaviorControl
{
    public enum OrderPolicy
    {
        Ordered,
        Shuffled,
    }

    public enum RunningPolicy
    {
        RunOne,
        TryAll,
    }

    private readonly IReadOnlyDictionary<Memory.MemoryModuleType, MemoryStatus> _entryCondition;
    private readonly HashSet<Memory.MemoryModuleType> _exitErasedMemories;
    private readonly OrderPolicy _orderPolicy;
    private readonly RunningPolicy _runningPolicy;
    private readonly ShufflingList<BehaviorControl> _behaviors = new();
    private BehaviorControl.Status _status = BehaviorControl.Status.Stopped;

    public GateBehavior(
        IReadOnlyDictionary<Memory.MemoryModuleType, MemoryStatus> entryCondition,
        IReadOnlyCollection<Memory.MemoryModuleType> exitErasedMemories,
        OrderPolicy orderPolicy,
        RunningPolicy runningPolicy,
        IEnumerable<(BehaviorControl Behavior, int Weight)> behaviors)
    {
        _entryCondition = entryCondition;
        _exitErasedMemories = new HashSet<Memory.MemoryModuleType>(exitErasedMemories);
        _orderPolicy = orderPolicy;
        _runningPolicy = runningPolicy;
        foreach (var (behavior, weight) in behaviors) _behaviors.Add(behavior, weight);
    }

    public BehaviorControl.Status GetStatus() => _status;

    public IReadOnlyCollection<Memory.MemoryModuleType> GetRequiredMemories()
    {
        var memories = new HashSet<Memory.MemoryModuleType>(_entryCondition.Keys);
        foreach (var behavior in _behaviors)
            memories.UnionWith(behavior.GetRequiredMemories());
        return memories;
    }

    private bool HasRequiredMemories(LivingEntity body)
    {
        var brain = body.GetBrain();
        foreach (var entry in _entryCondition)
            if (!brain.CheckMemory(entry.Key, entry.Value))
                return false;
        return true;
    }

    public bool TryStart(ServerLevel level, LivingEntity body, long timestamp)
    {
        if (!HasRequiredMemories(body)) return false;
        _status = BehaviorControl.Status.Running;
        if (_orderPolicy == OrderPolicy.Shuffled) _behaviors.Shuffle();

        if (_runningPolicy == RunningPolicy.RunOne)
        {
            foreach (var behavior in _behaviors)
                if (behavior.GetStatus() == BehaviorControl.Status.Stopped && behavior.TryStart(level, body, timestamp))
                    break;
        }
        else
        {
            foreach (var behavior in _behaviors)
                if (behavior.GetStatus() == BehaviorControl.Status.Stopped)
                    behavior.TryStart(level, body, timestamp);
        }

        return true;
    }

    public void TickOrStop(ServerLevel level, LivingEntity body, long timestamp)
    {
        foreach (var behavior in _behaviors)
            if (behavior.GetStatus() == BehaviorControl.Status.Running)
                behavior.TickOrStop(level, body, timestamp);

        //Check after ticking: a child may stop on this tick, which stops the gate immediately like vanilla
        if (!_behaviors.Any(behavior => behavior.GetStatus() == BehaviorControl.Status.Running))
            DoStop(level, body, timestamp);
    }

    public void DoStop(ServerLevel level, LivingEntity body, long timestamp)
    {
        _status = BehaviorControl.Status.Stopped;
        foreach (var behavior in _behaviors)
            if (behavior.GetStatus() == BehaviorControl.Status.Running)
                behavior.DoStop(level, body, timestamp);

        var brain = body.GetBrain();
        foreach (var memory in _exitErasedMemories) brain.EraseMemory(memory);
    }

    public string DebugString()
    {
        var running = _behaviors
            .Where(behavior => behavior.GetStatus() == BehaviorControl.Status.Running)
            .Select(behavior => behavior.DebugString());
        return GetType().Name + ": " + string.Join(", ", running);
    }
}
