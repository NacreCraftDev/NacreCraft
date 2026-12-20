using NacreCraft.Primitives;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai;

//PanicGoal runs a mob away from a random nearby position after damage, maps to vanilla net.minecraft.world.entity.ai.goal.PanicGoal
//Damage-type tag filtering, fire-water seeking and DefaultRandomPos weighting are reduced to a plain damage check and random walk target
public class PanicGoal : Goal
{
    protected readonly PathfinderMob Mob;
    protected readonly double SpeedModifier;
    protected double PosX;
    protected double PosY;
    protected double PosZ;
    protected bool Running;

    public PanicGoal(PathfinderMob mob, double speedModifier)
    {
        Mob = mob;
        SpeedModifier = speedModifier;
        SetFlags(Flag.Move);
    }

    public override bool CanUse()
    {
        if (!ShouldPanic()) return false;
        return FindRandomPosition();
    }

    protected virtual bool ShouldPanic() => Mob.LastDamageSource is not null;

    protected virtual bool FindRandomPosition()
    {
        if (Mob.Level is not ServerLevel level) return false;
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var x = Mob.BlockPosition().X + Mob.GetRandom().NextInt(11) - 5;
            var y = Mob.BlockPosition().Y + Mob.GetRandom().NextInt(7) - 3;
            var z = Mob.BlockPosition().Z + Mob.GetRandom().NextInt(11) - 5;
            if (y < level.MinBuildHeight || y >= level.MaxBuildHeight) continue;
            var pos = new BlockPos(x, y, z);
            if (!Mob.GetNavigation().IsStableDestination(pos)) continue;
            PosX = x + 0.5;
            PosY = y;
            PosZ = z + 0.5;
            return true;
        }
        return false;
    }

    public bool IsRunning() => Running;

    public override void Start()
    {
        Mob.GetNavigation().MoveTo(PosX, PosY, PosZ, SpeedModifier);
        Running = true;
    }

    public override void Stop() => Running = false;

    public override bool CanContinueToUse() => !Mob.GetNavigation().IsDone();
}
