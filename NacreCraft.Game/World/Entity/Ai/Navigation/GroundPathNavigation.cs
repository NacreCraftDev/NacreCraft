using NacreCraft.Game.World.Pathfinder;
using NacreCraft.Primitives;
using NacreCraft.Util;
using Path = NacreCraft.Game.World.Pathfinder.Path;

namespace NacreCraft.Game.World.Entity.Ai.Navigation;

//GroundPathNavigation ground walking navigation, maps to vanilla net.minecraft.world.entity.ai.navigation.GroundPathNavigation
//Chunk-availability lookup and the sun-avoidance trim are skipped; surface snapping scans the column directly
public class GroundPathNavigation : PathNavigation
{
    private bool _avoidSun;
    private bool _canPathToTargetsBelowSurface;

    public GroundPathNavigation(Mob mob, NacreCraft.Storage.ServerLevel level) : base(mob, level)
    {
    }

    protected override PathFinder CreatePathFinder(int maxVisitedNodes)
    {
        NodeEvaluator = new WalkNodeEvaluator();
        return new PathFinder(NodeEvaluator, maxVisitedNodes);
    }

    protected override bool CanUpdatePath()
        => Mob.OnGround || Mob.IsPassenger || Mob.IsInWater;

    protected override Vec3 GetTempMobPos() => new(Mob.Pos.X, GetSurfaceY(), Mob.Pos.Z);

    public override bool CanNavigateGround() => true;

    public override Path? CreatePath(BlockPos pos, int reachRange)
    {
        if (!_canPathToTargetsBelowSurface)
            pos = FindSurfacePosition(pos);
        return base.CreatePath(pos, reachRange);
    }

    private BlockPos FindSurfacePosition(BlockPos pos)
    {
        if (Level.GetBlockState(pos) is { IsAir: true })
        {
            var column = pos;
            while (column.Y >= Level.MinBuildHeight && Level.GetBlockState(column) is { IsAir: true })
                column = column.Offset(0, -1, 0);
            if (column.Y >= Level.MinBuildHeight) return column.Offset(0, 1, 0);
            column = pos.Offset(0, 1, 0);
            while (column.Y <= Level.MaxBuildHeight - 1 && Level.GetBlockState(column) is { IsAir: true })
                column = column.Offset(0, 1, 0);
            pos = column;
        }
        if (Level.GetBlockState(pos) is { IsAir: false })
        {
            var column = pos.Offset(0, 1, 0);
            while (column.Y <= Level.MaxBuildHeight - 1 && Level.GetBlockState(column) is { IsAir: false })
                column = column.Offset(0, 1, 0);
            return column;
        }
        return pos;
    }

    private int GetSurfaceY() => Mth.Floor(Mob.Pos.Y + 0.5);

    public void SetAvoidSun(bool avoidSun) => _avoidSun = avoidSun;

    public void SetCanWalkOverFences(bool canWalkOverFences) => NodeEvaluator?.SetCanWalkOverFences(canWalkOverFences);

    public void SetCanPathToTargetsBelowSurface(bool canPathToTargetsBelowSurface)
        => _canPathToTargetsBelowSurface = canPathToTargetsBelowSurface;
}
