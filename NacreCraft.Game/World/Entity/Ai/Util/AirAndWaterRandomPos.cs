using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai.Util;

//AirAndWaterRandomPos random position selection for flying and swimming mobs, maps to vanilla net.minecraft.world.entity.ai.util.AirAndWaterRandomPos
public static class AirAndWaterRandomPos
{
    public static Vec3? GetPos(PathfinderMob mob, int horizontalDist, int verticalDist, int flyingHeight,
        double xDir, double zDir, double maxXzRadiansDifference)
    {
        var restrict = GoalUtils.MobRestricted(mob, horizontalDist);
        return RandomPos.GenerateRandomPos(mob, () =>
            GenerateRandomPos(mob, horizontalDist, verticalDist, flyingHeight, xDir, zDir,
                maxXzRadiansDifference, restrict));
    }

    public static BlockPos? GenerateRandomPos(PathfinderMob mob, int horizontalDist, int verticalDist,
        int flyingHeight, double xDir, double zDir, double maxXzRadiansDifference, bool restrict)
    {
        var direction = RandomPos.GenerateRandomDirectionWithinRadians(mob.GetRandom(), 0.0, horizontalDist,
            verticalDist, flyingHeight, xDir, zDir, maxXzRadiansDifference);
        if (direction is not { } dir) return null;
        var pos = RandomPos.GenerateRandomPosTowardDirection(mob, horizontalDist, mob.GetRandom(), dir);
        if (GoalUtils.IsOutsideLimits(pos, mob) || GoalUtils.IsRestricted(restrict, mob, pos)) return null;
        if (mob.Level is not ServerLevel level) return null;
        var moved = RandomPos.MoveUpOutOfSolid(pos, level.MaxBuildHeight,
            blockPos => GoalUtils.IsSolid(mob, blockPos));
        if (GoalUtils.HasMalus(mob, moved)) return null;
        return moved;
    }
}
