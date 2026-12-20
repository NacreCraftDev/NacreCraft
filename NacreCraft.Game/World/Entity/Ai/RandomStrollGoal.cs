using NacreCraft.Primitives;

namespace NacreCraft.Game.World.Entity.Ai;

//RandomStrollGoal walks a mob to a random nearby stable position, maps to vanilla net.minecraft.world.entity.ai.goal.RandomStrollGoal
//The vanilla DefaultRandomPos weighting is replaced by a plain stable-destination scan
public class RandomStrollGoal : Goal
{
    public const int DefaultInterval = 120;

    protected readonly PathfinderMob Mob;
    protected double WantedX;
    protected double WantedY;
    protected double WantedZ;
    protected readonly double SpeedModifier;
    protected int Interval;
    protected bool ForceTrigger;
    private readonly bool _checkNoActionTime;

    public RandomStrollGoal(PathfinderMob mob, double speedModifier) : this(mob, speedModifier, DefaultInterval)
    {
    }

    public RandomStrollGoal(PathfinderMob mob, double speedModifier, int interval)
        : this(mob, speedModifier, interval, true)
    {
    }

    public RandomStrollGoal(PathfinderMob mob, double speedModifier, int interval, bool checkNoActionTime)
    {
        Mob = mob;
        SpeedModifier = speedModifier;
        Interval = interval;
        _checkNoActionTime = checkNoActionTime;
        SetFlags(Flag.Move);
    }

    public override bool CanUse()
    {
        if (Mob.HasControllingPassenger()) return false;
        if (!ForceTrigger && ((_checkNoActionTime && Mob.GetNoActionTime() >= 100)
                              || Mob.GetRandom().NextInt(ReducedTickDelay(Interval)) != 0))
            return false;
        if (GetPosition() is not { } position) return false;
        WantedX = position.X;
        WantedY = position.Y;
        WantedZ = position.Z;
        ForceTrigger = false;
        return true;
    }

    protected virtual Vec3? GetPosition()
    {
        if (Mob.Level is not NacreCraft.Storage.ServerLevel level) return null;
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var x = Mob.BlockPosition().X + Mob.GetRandom().NextInt(21) - 10;
            var y = Mob.BlockPosition().Y + Mob.GetRandom().NextInt(15) - 7;
            var z = Mob.BlockPosition().Z + Mob.GetRandom().NextInt(21) - 10;
            if (y < level.MinBuildHeight || y >= level.MaxBuildHeight) continue;
            var pos = new BlockPos(x, y, z);
            if (!Mob.GetNavigation().IsStableDestination(pos)) continue;
            return Vec3.AtBottomCenterOf(pos);
        }
        return null;
    }

    public override bool CanContinueToUse()
        => !Mob.GetNavigation().IsDone() && !Mob.HasControllingPassenger();

    public override void Start() => Mob.GetNavigation().MoveTo(WantedX, WantedY, WantedZ, SpeedModifier);

    public override void Stop() => Mob.GetNavigation().Stop();

    public void Trigger() => ForceTrigger = true;

    public void SetInterval(int interval) => Interval = interval;
}
