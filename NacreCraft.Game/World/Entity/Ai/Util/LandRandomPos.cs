using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai.Util;

//LandRandomPos random land position selection preferring walkable spots, maps to vanilla net.minecraft.world.entity.ai.util.LandRandomPos
public static class LandRandomPos
{
    public static Vec3? GetPos(PathfinderMob mob, int horizontalDist, int verticalDist)
    {
        var restrict = GoalUtils.MobRestricted(mob, horizontalDist);
        return RandomPos.GenerateRandomPos(mob, () =>
        {
            var direction = RandomPos.GenerateRandomDirection(mob.GetRandom(), horizontalDist, verticalDist);
            var pos = GenerateRandomPosTowardDirection(mob, horizontalDist, restrict, direction);
            if (pos is not { } candidate) return null;
            return MovePosUpOutOfSolid(mob, candidate);
        });
    }

    public static BlockPos? MovePosUpOutOfSolid(PathfinderMob mob, BlockPos pos)
    {
        if (mob.Level is not ServerLevel level) return null;
        var moved = RandomPos.MoveUpOutOfSolid(pos, level.MaxBuildHeight,
            blockPos => GoalUtils.IsSolid(mob, blockPos));
        if (GoalUtils.IsWater(mob, moved) || GoalUtils.HasMalus(mob, moved)) return null;
        return moved;
    }

    public static BlockPos? GenerateRandomPosTowardDirection(PathfinderMob mob, int horizontalDist, bool restrict,
        BlockPos direction)
    {
        var pos = RandomPos.GenerateRandomPosTowardDirection(mob, horizontalDist, mob.GetRandom(), direction);
        if (GoalUtils.IsOutsideLimits(pos, mob) || GoalUtils.IsRestricted(restrict, mob, pos)
            || GoalUtils.IsNotStable(mob.GetNavigation(), pos))
            return null;
        return pos;
    }
}
