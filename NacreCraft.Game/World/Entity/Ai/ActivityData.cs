using NacreCraft.Game.World.Entity.Ai.Behavior;
using Memory = NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Entity.Ai.Memory;

namespace NacreCraft.Game.World.Entity.Ai;

//ActivityData the behavior set and memory requirements that make up one brain activity, maps to vanilla net.minecraft.world.entity.ai.ActivityData
public sealed class ActivityData
{
    public ActivityData(
        Activity activityType,
        IReadOnlyList<(int Priority, BehaviorControl Behavior)> behaviorPriorityPairs,
        IReadOnlyCollection<(Memory.MemoryModuleType Memory, MemoryStatus Status)> conditions,
        IReadOnlyCollection<Memory.MemoryModuleType> memoriesToEraseWhenStopped)
    {
        ActivityType = activityType;
        BehaviorPriorityPairs = behaviorPriorityPairs;
        Conditions = conditions;
        MemoriesToEraseWhenStopped = memoriesToEraseWhenStopped;
    }

    public Activity ActivityType { get; }

    public IReadOnlyList<(int Priority, BehaviorControl Behavior)> BehaviorPriorityPairs { get; }

    public IReadOnlyCollection<(Memory.MemoryModuleType Memory, MemoryStatus Status)> Conditions { get; }

    public IReadOnlyCollection<Memory.MemoryModuleType> MemoriesToEraseWhenStopped { get; }

    public static ActivityData Create(Activity activity, int priorityOfFirstBehavior, IEnumerable<BehaviorControl> behaviors)
        => Create(activity, CreatePriorityPairs(priorityOfFirstBehavior, behaviors));

    public static ActivityData Create(
        Activity activity,
        int priorityOfFirstBehavior,
        IEnumerable<BehaviorControl> behaviors,
        Memory.MemoryModuleType memoryThatMustHaveValueAndWillBeErasedAfter)
        => Create(
            activity,
            CreatePriorityPairs(priorityOfFirstBehavior, behaviors),
            new[] { (memoryThatMustHaveValueAndWillBeErasedAfter, MemoryStatus.ValuePresent) },
            new[] { memoryThatMustHaveValueAndWillBeErasedAfter });

    public static ActivityData Create(Activity activity, IEnumerable<(int Priority, BehaviorControl Behavior)> behaviorPriorityPairs)
        => Create(activity, behaviorPriorityPairs, Array.Empty<(Memory.MemoryModuleType, MemoryStatus)>());

    public static ActivityData Create(
        Activity activity,
        int priorityOfFirstBehavior,
        IEnumerable<BehaviorControl> behaviors,
        IEnumerable<(Memory.MemoryModuleType Memory, MemoryStatus Status)> conditions)
        => Create(activity, CreatePriorityPairs(priorityOfFirstBehavior, behaviors), conditions);

    public static ActivityData Create(
        Activity activity,
        IEnumerable<(int Priority, BehaviorControl Behavior)> behaviorPriorityPairs,
        IEnumerable<(Memory.MemoryModuleType Memory, MemoryStatus Status)> conditions)
        => Create(activity, behaviorPriorityPairs, conditions, Array.Empty<Memory.MemoryModuleType>());

    public static ActivityData Create(
        Activity activity,
        IEnumerable<(int Priority, BehaviorControl Behavior)> behaviorPriorityPairs,
        IEnumerable<(Memory.MemoryModuleType Memory, MemoryStatus Status)> conditions,
        IEnumerable<Memory.MemoryModuleType> memoriesToEraseWhenStopped)
        => new(activity, behaviorPriorityPairs.ToArray(), conditions.ToArray(), memoriesToEraseWhenStopped.ToArray());

    public static IReadOnlyList<(int Priority, BehaviorControl Behavior)> CreatePriorityPairs(
        int priorityOfFirstBehavior,
        IEnumerable<BehaviorControl> behaviors)
    {
        var priority = priorityOfFirstBehavior;
        return behaviors.Select(behavior => (priority++, behavior)).ToArray();
    }
}
