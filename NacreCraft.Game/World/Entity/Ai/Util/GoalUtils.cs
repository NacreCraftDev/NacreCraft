using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Navigation;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Pathfinder;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai.Util;

//GoalUtils shared checks for random position generation, maps to vanilla net.minecraft.world.entity.ai.util.GoalUtils
public static class GoalUtils
{
    public static bool HasGroundPathNavigation(Mob mob) => mob.GetNavigation().CanNavigateGround();

    //Mobile restriction is home-based; NC does not model mob home restriction yet
    public static bool MobRestricted(PathfinderMob mob, double horizontalDist) => false;

    public static bool IsOutsideLimits(BlockPos pos, PathfinderMob mob)
        => mob.Level is ServerLevel level && (pos.Y < level.MinBuildHeight || pos.Y >= level.MaxBuildHeight);

    public static bool IsRestricted(bool restrict, PathfinderMob mob, BlockPos pos) => false;

    public static bool IsRestricted(bool restrict, PathfinderMob mob, Vec3 pos) => false;

    public static bool IsNotStable(PathNavigation navigation, BlockPos pos) => !navigation.IsStableDestination(pos);

    public static bool IsWater(PathfinderMob mob, BlockPos pos)
        => mob.Level is ServerLevel level && level.GetFluidState(pos).IsWater;

    public static bool HasMalus(PathfinderMob mob, BlockPos pos)
        => mob.GetPathfindingMalus(WalkNodeEvaluator.GetPathTypeStatic(mob, pos)) != 0.0f;

    public static bool IsSolid(PathfinderMob mob, BlockPos pos)
    {
        if (mob.Level is not ServerLevel level) return false;
        var state = level.GetBlockState(pos);
        if (state is not { } blockState || blockState.IsAir) return false;
        return !blockState.GetCollisionShape(EmptyBlockGetter.Instance, pos, CollisionContext.Empty).IsEmpty;
    }
}
