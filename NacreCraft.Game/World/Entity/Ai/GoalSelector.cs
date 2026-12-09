using Flag = NacreCraft.Game.World.Entity.Ai.Goal.Flag;

namespace NacreCraft.Game.World.Entity.Ai;

//GoalSelector picks and runs goals by priority while honoring the per-flag control locks, maps to vanilla net.minecraft.world.entity.ai.goal.GoalSelector
public sealed class GoalSelector
{
    //NoGoal placeholder occupying a free control flag, maps to vanilla NO_GOAL
    private static readonly WrappedGoal NoGoal = new(int.MaxValue, new NoGoalInstance());

    private sealed class NoGoalInstance : Goal
    {
        public override bool CanUse() => false;
    }

    private readonly Dictionary<Flag, WrappedGoal> _lockedFlags = new();
    //Insertion ordered like vanilla's linked set; WrappedGoal equality is by inner goal, so adding the same goal twice is a no-op
    private readonly List<WrappedGoal> _availableGoals = new();
    private Flag _disabledFlags;

    public void AddGoal(int priority, Goal goal)
    {
        var wrapped = new WrappedGoal(priority, goal);
        if (!_availableGoals.Contains(wrapped)) _availableGoals.Add(wrapped);
    }

    //RemoveAllGoals stops and removes every goal matching the predicate, maps to vanilla removeAllGoals
    public void RemoveAllGoals(Predicate<Goal> predicate)
    {
        foreach (var wrapped in _availableGoals)
            if (predicate(wrapped.Goal) && wrapped.IsRunning)
                wrapped.Stop();
        _availableGoals.RemoveAll(wrapped => predicate(wrapped.Goal));
    }

    public void RemoveGoal(Goal toRemove) => RemoveAllGoals(goal => ReferenceEquals(goal, toRemove));

    //GoalContainsAnyFlags whether the goal claims a disabled control channel
    private static bool GoalContainsAnyFlags(WrappedGoal goal, Flag disabledFlags)
        => (goal.GetFlags() & disabledFlags) != Flag.None;

    //GoalCanBeReplacedForAllFlags whether every claimed flag has a goal that may be interrupted
    private static bool GoalCanBeReplacedForAllFlags(WrappedGoal goal, Dictionary<Flag, WrappedGoal> lockedFlags)
    {
        var flags = goal.GetFlags();
        foreach (var flag in Enum.GetValues<Flag>())
        {
            if (flag == Flag.None || (flags & flag) == 0) continue;
            if (!lockedFlags.GetValueOrDefault(flag, NoGoal).CanBeReplacedBy(goal)) return false;
        }
        return true;
    }

    //Tick cleans up finished goals, starts newly available goals and ticks the running set, maps to vanilla tick
    public void Tick()
    {
        foreach (var goal in _availableGoals)
            if (goal.IsRunning && (GoalContainsAnyFlags(goal, _disabledFlags) || !goal.CanContinueToUse()))
                goal.Stop();

        foreach (var flag in Enum.GetValues<Flag>())
            if (flag != Flag.None && _lockedFlags.TryGetValue(flag, out var locked) && !locked.IsRunning)
                _lockedFlags.Remove(flag);

        foreach (var goal in _availableGoals)
        {
            if (goal.IsRunning || GoalContainsAnyFlags(goal, _disabledFlags)
                || !GoalCanBeReplacedForAllFlags(goal, _lockedFlags) || !goal.CanUse()) continue;
            var flags = goal.GetFlags();
            foreach (var flag in Enum.GetValues<Flag>())
            {
                if (flag == Flag.None || (flags & flag) == 0) continue;
                _lockedFlags.GetValueOrDefault(flag, NoGoal).Stop();
                _lockedFlags[flag] = goal;
            }
            goal.Start();
        }

        TickRunningGoals(true);
    }

    //TickRunningGoals ticks running goals, maps to vanilla tickRunningGoals; force=false only ticks every-tick goals
    public void TickRunningGoals(bool forceTickAllRunningGoals)
    {
        foreach (var goal in _availableGoals)
            if (goal.IsRunning && (forceTickAllRunningGoals || goal.RequiresUpdateEveryTick()))
                goal.Tick();
    }

    public IReadOnlyList<WrappedGoal> GetAvailableGoals() => _availableGoals;

    public void DisableControlFlag(Flag flag) => _disabledFlags |= flag;

    public void EnableControlFlag(Flag flag) => _disabledFlags &= ~flag;

    public void SetControlFlag(Flag flag, bool enabled)
    {
        if (enabled) EnableControlFlag(flag);
        else DisableControlFlag(flag);
    }
}
