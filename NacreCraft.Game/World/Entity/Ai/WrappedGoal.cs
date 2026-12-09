namespace NacreCraft.Game.World.Entity.Ai;

//WrappedGoal a goal plus its priority and running state, maps to vanilla net.minecraft.world.entity.ai.goal.WrappedGoal
public class WrappedGoal : Goal
{
    public WrappedGoal(int priority, Goal goal)
    {
        Priority = priority;
        Goal = goal;
    }

    public int Priority { get; }

    public Goal Goal { get; }

    public virtual bool IsRunning { get; private set; }

    //CanBeReplacedBy whether a new goal may interrupt this one, maps to vanilla canBeReplacedBy
    public bool CanBeReplacedBy(WrappedGoal goal) => IsInterruptable() && goal.Priority < Priority;

    public override bool CanUse() => Goal.CanUse();

    public override bool CanContinueToUse() => Goal.CanContinueToUse();

    public override bool IsInterruptable() => Goal.IsInterruptable();

    public override void Start()
    {
        if (IsRunning) return;
        IsRunning = true;
        Goal.Start();
    }

    public override void Stop()
    {
        if (!IsRunning) return;
        IsRunning = false;
        Goal.Stop();
    }

    public override bool RequiresUpdateEveryTick() => Goal.RequiresUpdateEveryTick();

    public override int AdjustedTickDelay(int ticks) => Goal.AdjustedTickDelay(ticks);

    public override void Tick() => Goal.Tick();

    public override void SetFlags(Goal.Flag flags) => Goal.SetFlags(flags);

    public override Goal.Flag GetFlags() => Goal.GetFlags();

    public override bool Equals(object? obj) => obj is WrappedGoal other && Goal.Equals(other.Goal);

    public override int GetHashCode() => Goal.GetHashCode();
}
