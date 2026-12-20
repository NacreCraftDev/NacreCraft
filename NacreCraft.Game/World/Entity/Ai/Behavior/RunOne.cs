using NacreCraft.Game.World.Entity.Ai.Memory;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//RunOne a gate that starts one shuffled child and exits when it stops, maps to vanilla net.minecraft.world.entity.ai.behavior.RunOne
public sealed class RunOne : GateBehavior
{
    public RunOne(IEnumerable<(BehaviorControl Behavior, int Weight)> weightedBehaviors)
        : this(new Dictionary<MemoryModuleType, MemoryStatus>(), weightedBehaviors)
    {
    }

    public RunOne(
        IReadOnlyDictionary<MemoryModuleType, MemoryStatus> entryCondition,
        IEnumerable<(BehaviorControl Behavior, int Weight)> weightedBehaviors)
        : base(entryCondition, Array.Empty<MemoryModuleType>(), OrderPolicy.Shuffled, RunningPolicy.RunOne, weightedBehaviors)
    {
    }
}
