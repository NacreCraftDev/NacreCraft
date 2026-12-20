using NacreCraft.Codec;
using NacreCraft.Game.World.Entity.Ai.Behavior;
using Memory = NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Entity.Ai.Sensing;
using NacreCraft.Primitives;
using NacreCraft.Registry.Environment;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai;

//Brain the memory and activity runtime shared by all intelligent mobs, maps to vanilla net.minecraft.world.entity.ai.Brain
//A brain owns typed memory slots, sensors and per-activity behaviors. Every tick it expires memories, runs due sensors and
//starts/ticks the behaviors of the currently active activities. GoalSelector remains independent; mobs may use either or both.
public sealed class Brain
{
    private readonly Dictionary<Memory.MemoryModuleType, IMemorySlot> _memories = new();
    private readonly HashSet<Memory.MemoryModuleType> _registeredMemoryTypes = new();
    private readonly List<Sensor> _sensors = new();
    private readonly Dictionary<Activity, Dictionary<int, List<BehaviorControl>>> _availableBehaviorsByPriority = new();
    private readonly Dictionary<Activity, Dictionary<Memory.MemoryModuleType, MemoryStatus>> _activityRequirements = new();
    private readonly Dictionary<Activity, HashSet<Memory.MemoryModuleType>> _activityMemoriesToEraseWhenStopped = new();
    private readonly HashSet<Activity> _coreActivities = new() { Activity.Core };
    private readonly HashSet<Activity> _activeActivities = new() { Activity.Core };
    private Activity _defaultActivity = Activity.Idle;

    //_schedule environment attribute choosing the activity by time/position, maps to vanilla Brain.schedule
    private EnvironmentAttribute<Activity>? _schedule;
    private long _lastScheduleUpdate = -9999;

    public Brain()
    {
    }

    public Brain(IEnumerable<Memory.MemoryModuleType> memoryTypes)
    {
        foreach (var memoryType in memoryTypes) RegisterMemoryType(memoryType);
    }

    public Brain(IEnumerable<Memory.MemoryModuleType> memoryTypes, IEnumerable<Sensor> sensors)
        : this(memoryTypes)
    {
        _sensors.AddRange(sensors);
    }

    //--- memories ---

    public void RegisterMemoryType(Memory.MemoryModuleType memoryType) => _registeredMemoryTypes.Add(memoryType);

    public IReadOnlyCollection<Memory.MemoryModuleType> GetRegisteredMemoryTypes() => _registeredMemoryTypes;

    public Optional<T> GetMemory<T>(Memory.MemoryModuleType<T> memoryType)
        => _memories.TryGetValue(memoryType, out var slot) && slot.Value is T value
            ? Optional<T>.Of(value)
            : Optional<T>.Empty();

    //GetMemoryValueOrNull the raw value, for callers that already know the memory is present
    public T? GetMemoryValueOrNull<T>(Memory.MemoryModuleType<T> memoryType)
        => _memories.TryGetValue(memoryType, out var slot) && slot.Value is T value ? value : default;

    public bool HasMemoryValue(Memory.MemoryModuleType memoryType)
        => _memories.TryGetValue(memoryType, out var slot) && slot.HasValue;

    public bool CheckMemory(Memory.MemoryModuleType memoryType, MemoryStatus requiredStatus) => requiredStatus switch
    {
        MemoryStatus.ValuePresent => HasMemoryValue(memoryType),
        MemoryStatus.ValueAbsent => !HasMemoryValue(memoryType),
        MemoryStatus.Registered => _registeredMemoryTypes.Contains(memoryType),
        _ => false,
    };

    public void SetMemory<T>(Memory.MemoryModuleType<T> memoryType, T value) => GetOrCreateSlot(memoryType).Set(value);

    //SetMemory with an optional value clears the memory when empty, maps to vanilla Brain.setMemory(MemoryModuleType, Optional)
    public void SetMemory<T>(Memory.MemoryModuleType<T> memoryType, Optional<T> optionalValue)
    {
        if (optionalValue.IsPresent) SetMemory(memoryType, optionalValue.Get());
        else EraseMemory(memoryType);
    }

    public void SetMemoryWithExpiry<T>(Memory.MemoryModuleType<T> memoryType, T value, long timeToLive)
        => GetOrCreateSlot(memoryType).Set(value, timeToLive);

    public void EraseMemory(Memory.MemoryModuleType memoryType)
    {
        if (_memories.TryGetValue(memoryType, out var slot)) slot.Clear();
    }

    public void EraseMemory<T>(Memory.MemoryModuleType<T> memoryType) => EraseMemory((Memory.MemoryModuleType)memoryType);

    public void ClearMemories()
    {
        foreach (var slot in _memories.Values) slot.Clear();
    }

    private MemorySlot<T> GetOrCreateSlot<T>(Memory.MemoryModuleType<T> memoryType)
    {
        if (_memories.TryGetValue(memoryType, out var slot))
        {
            if (slot is MemorySlot<T> typed) return typed;
            throw new InvalidOperationException($"Memory {memoryType} was registered with a different value type");
        }

        var created = new MemorySlot<T>();
        _memories[memoryType] = created;
        return created;
    }

    //--- activities and behaviors ---

    public void AddActivity(ActivityData activityData)
    {
        var priorities = new Dictionary<int, List<BehaviorControl>>();
        foreach (var (priority, behavior) in activityData.BehaviorPriorityPairs)
        {
            if (!priorities.TryGetValue(priority, out var behaviors))
                priorities[priority] = behaviors = new List<BehaviorControl>();
            behaviors.Add(behavior);
        }

        if (_availableBehaviorsByPriority.TryGetValue(activityData.ActivityType, out var existing))
        {
            foreach (var (priority, behaviors) in priorities)
            {
                if (!existing.TryGetValue(priority, out var target))
                    existing[priority] = target = new List<BehaviorControl>();
                target.AddRange(behaviors);
            }
        }
        else
        {
            _availableBehaviorsByPriority[activityData.ActivityType] = priorities;
        }

        var requirements = new Dictionary<Memory.MemoryModuleType, MemoryStatus>();
        foreach (var (memory, status) in activityData.Conditions)
        {
            requirements[memory] = status;
            RegisterMemoryType(memory);
        }
        foreach (var (_, behavior) in activityData.BehaviorPriorityPairs)
            foreach (var memory in behavior.GetRequiredMemories())
                RegisterMemoryType(memory);
        _activityRequirements[activityData.ActivityType] = requirements;
        _activityMemoriesToEraseWhenStopped[activityData.ActivityType]
            = new HashSet<Memory.MemoryModuleType>(activityData.MemoriesToEraseWhenStopped);
    }

    public void AddActivity(Activity activity, int priorityOfFirstBehavior, params BehaviorControl[] behaviors)
        => AddActivity(ActivityData.Create(activity, priorityOfFirstBehavior, behaviors));

    public void AddActivity(Activity activity, IEnumerable<(int Priority, BehaviorControl Behavior)> behaviorPriorityPairs)
        => AddActivity(ActivityData.Create(activity, behaviorPriorityPairs));

    public void AddActivity(Activity activity, IEnumerable<(int Priority, BehaviorControl Behavior)> behaviorPriorityPairs,
        IEnumerable<(Memory.MemoryModuleType Memory, MemoryStatus Status)> conditions)
        => AddActivity(ActivityData.Create(activity, behaviorPriorityPairs, conditions));

    public void AddSensor(Sensor sensor)
    {
        _sensors.Add(sensor);
        foreach (var memory in sensor.Requires()) RegisterMemoryType(memory);
    }

    public void SetCoreActivities(IEnumerable<Activity> coreActivities)
    {
        _coreActivities.Clear();
        foreach (var activity in coreActivities) _coreActivities.Add(activity);

        //Core activities are always active, so make sure they are in the active set
        foreach (var activity in _coreActivities) _activeActivities.Add(activity);
    }

    public bool IsCore(Activity activity) => _coreActivities.Contains(activity);

    public bool IsActive(Activity activity) => _activeActivities.Contains(activity);

    public IReadOnlyCollection<Activity> GetActiveActivities() => _activeActivities;

    public Activity? GetActiveNonCoreActivity()
        => _activeActivities.FirstOrDefault(activity => !_coreActivities.Contains(activity));

    //SetActiveActivityIfPossible switches to the activity when its requirements hold, maps to vanilla setActiveActivityIfPossible
    public bool SetActiveActivityIfPossible(Activity activity)
    {
        if (!IsActivityReachable(activity))
        {
            UseDefaultActivity();
            return false;
        }

        SetActiveActivity(activity);
        return true;
    }

    //SetActiveActivityToFirstValid switches to the first reachable activity in the list, maps to vanilla setActiveActivityToFirstValid
    public bool SetActiveActivityToFirstValid(IEnumerable<Activity> activities)
    {
        foreach (var activity in activities)
        {
            if (!IsActivityReachable(activity)) continue;
            SetActiveActivity(activity);
            return true;
        }

        return false;
    }

    private bool IsActivityReachable(Activity activity)
    {
        if (!_activityRequirements.TryGetValue(activity, out var requirements)) return false;
        foreach (var entry in requirements)
            if (!CheckMemory(entry.Key, entry.Value))
                return false;
        return true;
    }

    //SetActiveActivity replaces the non-core active activity, maps to vanilla setActiveActivity
    public void SetActiveActivity(Activity activity)
    {
        if (_activeActivities.Contains(activity)) return;

        EraseMemoriesForOtherActivitiesThan(activity);
        _activeActivities.Clear();
        foreach (var core in _coreActivities) _activeActivities.Add(core);
        _activeActivities.Add(activity);
    }

    private void EraseMemoriesForOtherActivitiesThan(Activity activity)
    {
        foreach (var oldActivity in _activeActivities)
        {
            if (ReferenceEquals(oldActivity, activity)) continue;
            if (!_activityMemoriesToEraseWhenStopped.TryGetValue(oldActivity, out var memories)) continue;
            foreach (var memory in memories) EraseMemory(memory);
        }
    }

    public void SetSchedule(EnvironmentAttribute<Activity> schedule) => _schedule = schedule;

    //UpdateActivityFromSchedule samples the schedule attribute at most once per 20 ticks and switches activity
    //Maps to vanilla Brain.updateActivityFromSchedule
    public void UpdateActivityFromSchedule(EnvironmentAttributeReader environmentAttributes, long gameTime, Vec3 pos)
    {
        if (gameTime - _lastScheduleUpdate <= 20) return;
        _lastScheduleUpdate = gameTime;
        var scheduledActivity = _schedule is not null ? environmentAttributes.GetValue(_schedule, pos) : Activity.Idle;
        if (!_activeActivities.Contains(scheduledActivity))
            SetActiveActivityIfPossible(scheduledActivity);
    }

    public void SetDefaultActivity(Activity activity) => _defaultActivity = activity;

    public void UseDefaultActivity() => SetActiveActivity(_defaultActivity);

    //StopAll stops every running behavior, maps to vanilla Brain.stopAll
    public void StopAll(ServerLevel level, LivingEntity body)
    {
        var timestamp = level.GameTime;
        foreach (var behavior in GetRunningBehaviors())
            behavior.DoStop(level, body, timestamp);
    }

    public IReadOnlyCollection<BehaviorControl> GetRunningBehaviors()
    {
        var running = new List<BehaviorControl>();
        foreach (var priorities in _availableBehaviorsByPriority.Values)
            foreach (var behaviors in priorities.Values)
                foreach (var behavior in behaviors)
                    if (behavior.GetStatus() == BehaviorControl.Status.Running)
                        running.Add(behavior);
        return running;
    }

    //--- ticking ---

    //Tick expires memories, scans due sensors and runs the behavior set, maps to vanilla Brain.tick
    public void Tick(ServerLevel level, LivingEntity body)
    {
        foreach (var slot in _memories.Values) slot.Tick();
        foreach (var sensor in _sensors) sensor.Tick(level, body);

        StartEachNonRunningBehavior(level, body);
        TickEachRunningBehavior(level, body);
    }

    private void StartEachNonRunningBehavior(ServerLevel level, LivingEntity body)
    {
        var timestamp = level.GameTime;
        foreach (var activity in _activeActivities)
        {
            if (!_availableBehaviorsByPriority.TryGetValue(activity, out var priorities)) continue;
            foreach (var behaviors in priorities.Values)
                foreach (var behavior in behaviors)
                    if (behavior.GetStatus() == BehaviorControl.Status.Stopped)
                        behavior.TryStart(level, body, timestamp);
        }
    }

    private void TickEachRunningBehavior(ServerLevel level, LivingEntity body)
    {
        var timestamp = level.GameTime;
        foreach (var priorities in _availableBehaviorsByPriority.Values)
            foreach (var behaviors in priorities.Values)
                foreach (var behavior in behaviors)
                    if (behavior.GetStatus() == BehaviorControl.Status.Running)
                        behavior.TickOrStop(level, body, timestamp);
    }
}
