using NacreCraft.Storage;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Entity.Ai;

//Goal one AI behavior unit, maps to vanilla net.minecraft.world.entity.ai.goal.Goal
public abstract class Goal
{
    //Flag the control channel a goal claims, maps to vanilla Goal.Flag
    [Flags]
    public enum Flag
    {
        None = 0,
        Move = 1,
        Look = 2,
        Jump = 4,
        Target = 8,
    }

    private Flag _flags = Flag.None;

    //CanUse whether the goal may start now, maps to vanilla canUse
    public abstract bool CanUse();

    //CanContinueToUse whether a running goal should keep running, maps to vanilla canContinueToUse
    public virtual bool CanContinueToUse() => CanUse();

    //IsInterruptable whether a higher priority goal may replace this one, maps to vanilla isInterruptable
    public virtual bool IsInterruptable() => true;

    public virtual void Start()
    {
    }

    public virtual void Stop()
    {
    }

    //RequiresUpdateEveryTick whether the goal needs every tick instead of every other tick, maps to vanilla requiresUpdateEveryTick
    public virtual bool RequiresUpdateEveryTick() => false;

    public virtual void Tick()
    {
    }

    //SetFlags replaces the claimed control channels, maps to vanilla setFlags
    public virtual void SetFlags(Flag requiredControlFlags) => _flags = requiredControlFlags;

    public virtual Flag GetFlags() => _flags;

    //AdjustedTickDelay halves the delay unless the goal ticks every tick, maps to vanilla adjustedTickDelay
    public virtual int AdjustedTickDelay(int ticks) => RequiresUpdateEveryTick() ? ticks : ReducedTickDelay(ticks);

    //ReducedTickDelay the shared half-delay helper, maps to vanilla reducedTickDelay
    protected static int ReducedTickDelay(int ticks) => Mth.PositiveCeilDiv(ticks, 2);

    protected static ServerLevel GetServerLevel(NacreCraft.Registry.Entity entity)
        => (ServerLevel)entity.Level!;

    protected static ServerLevel GetServerLevel(ServerLevel level) => level;

    public override string ToString() => GetType().Name;
}
