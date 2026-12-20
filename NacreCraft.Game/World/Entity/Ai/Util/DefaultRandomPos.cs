using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;

namespace NacreCraft.Game.World.Entity.Ai.Util;

//DefaultRandomPos random position selection with stability and malus filtering, maps to vanilla net.minecraft.world.entity.ai.util.DefaultRandomPos
public static class DefaultRandomPos
{
    public static Vec3? GetPos(PathfinderMob mob, int horizontalDist, int verticalDist)
    {
        var restrict = GoalUtils.MobRestricted(mob, horizontalDist);
        return RandomPos.GenerateRandomPos(mob, () =>
        {
            var direction = RandomPos.GenerateRandomDirection(mob.GetRandom(), horizontalDist, verticalDist);
            return GenerateRandomPosTowardDirection(mob, horizontalDist, restrict, direction);
        });
    }

    public static Vec3? GetPosTowards(PathfinderMob mob, int horizontalDist, int verticalDist, Vec3 towardsPos,
        double maxXzRadiansFromDir)
    {
        var dir = towardsPos.Subtract(mob.Pos);
        var restrict = GoalUtils.MobRestricted(mob, horizontalDist);
        return RandomPos.GenerateRandomPos(mob, () =>
        {
            var direction = RandomPos.GenerateRandomDirectionWithinRadians(mob.GetRandom(), 0.0, horizontalDist,
                verticalDist, 0, dir.X, dir.Z, maxXzRadiansFromDir);
            return direction is { } d ? GenerateRandomPosTowardDirection(mob, horizontalDist, restrict, d) : null;
        });
    }

    private static BlockPos? GenerateRandomPosTowardDirection(PathfinderMob mob, int horizontalDist, bool restrict,
        BlockPos direction)
    {
        var pos = RandomPos.GenerateRandomPosTowardDirection(mob, horizontalDist, mob.GetRandom(), direction);
        if (GoalUtils.IsOutsideLimits(pos, mob) || GoalUtils.IsRestricted(restrict, mob, pos)
            || GoalUtils.IsNotStable(mob.GetNavigation(), pos) || GoalUtils.HasMalus(mob, pos))
            return null;
        return pos;
    }
}
