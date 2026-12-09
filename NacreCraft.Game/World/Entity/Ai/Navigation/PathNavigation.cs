using NacreCraft.Game.World.Pathfinder;
using NacreCraft.Game.World.Level;
using NacreCraft.Primitives;
using NacreCraft.Registry.EntityAttribute;
using NacreCraft.Storage;
using NacreCraft.Util;
using Path = NacreCraft.Game.World.Pathfinder.Path;

namespace NacreCraft.Game.World.Entity.Ai.Navigation;

//PathNavigation path following and recomputation for a mob, maps to vanilla net.minecraft.world.entity.ai.navigation.PathNavigation
//The NC port keeps path creation, waypoint trimming and stuck detection; the profiler/debug hooks and cauldron trimming are not wired
public abstract class PathNavigation
{
    private const int MaxTimeRecompute = 20;
    private const int StuckCheckInterval = 100;
    private const float StuckThresholdDistanceFactor = 0.25f;

    protected readonly Mob Mob;
    protected readonly ServerLevel Level;
    protected Path? CurrentPath;
    protected double SpeedModifier;
    protected int NavigationTick;
    protected int LastStuckCheck;
    protected long TimeoutTimer;
    protected long LastTimeoutCheck;
    protected double TimeoutLimit;
    protected bool HasDelayedRecomputation;
    protected long TimeLastRecompute;
    protected NodeEvaluator? NodeEvaluator;
    protected Vec3 LastStuckCheckPos = Vec3.Zero;
    protected Vec3i TimeoutCachedNode = Vec3i.Zero;
    protected float MaxDistanceToWaypoint = 0.5f;

    private BlockPos? _targetPos;
    private int _reachRange;
    private readonly PathFinder _pathFinder;
    private bool _isStuck;
    private float _maxVisitedNodesMultiplier = 1.0f;
    private float _requiredPathLength = 16.0f;

    protected PathNavigation(Mob mob, ServerLevel level)
    {
        Mob = mob;
        Level = level;
        var maxVisitedNodes = Mth.Floor(mob.GetAttributeValue(Attributes.FollowRange) * 16.0);
        _pathFinder = CreatePathFinder(maxVisitedNodes);
    }

    protected abstract PathFinder CreatePathFinder(int maxVisitedNodes);

    protected abstract Vec3 GetTempMobPos();

    protected abstract bool CanUpdatePath();

    public abstract bool CanNavigateGround();

    public BlockPos? GetTargetPos() => _targetPos;

    public void SetSpeedModifier(double speedModifier) => SpeedModifier = speedModifier;

    public void SetRequiredPathLength(float length)
    {
        _requiredPathLength = length;
        UpdatePathfinderMaxVisitedNodes();
    }

    public void UpdatePathfinderMaxVisitedNodes()
        => _pathFinder.SetMaxVisitedNodes(Mth.Floor(GetMaxPathLength() * 16.0));

    private float GetMaxPathLength()
        => MathF.Max((float)Mob.GetAttributeValue(Attributes.FollowRange), _requiredPathLength);

    public void ResetMaxVisitedNodesMultiplier() => _maxVisitedNodesMultiplier = 1.0f;

    public void SetMaxVisitedNodesMultiplier(float multiplier) => _maxVisitedNodesMultiplier = multiplier;

    //RecomputePath rebuilds the current target path at most once every 20 ticks, maps to vanilla recomputePath
    public void RecomputePath()
    {
        if (Level.GameTime - TimeLastRecompute > MaxTimeRecompute && CanUpdatePath())
        {
            if (_targetPos is { } target)
            {
                CurrentPath = CreatePath(target, _reachRange);
                TimeLastRecompute = Level.GameTime;
                HasDelayedRecomputation = false;
                return;
            }
            return;
        }
        HasDelayedRecomputation = true;
    }

    public Path? CreatePath(double x, double y, double z, int reachRange)
        => CreatePath(new BlockPos(Mth.Floor(x), Mth.Floor(y), Mth.Floor(z)), reachRange);

    public virtual Path? CreatePath(BlockPos pos, int reachRange)
        => CreatePath(new HashSet<BlockPos> { pos }, 8, false, reachRange);

    public Path? CreatePath(BlockPos pos, int reachRange, int maxPathLength)
        => CreatePath(new HashSet<BlockPos> { pos }, 8, false, reachRange, maxPathLength);

    public Path? CreatePath(NacreCraft.Registry.Entity target, int reachRange)
        => CreatePath(new HashSet<BlockPos> { target.BlockPosition() }, 16, true, reachRange);

    protected Path? CreatePath(IReadOnlySet<BlockPos> targets, int radiusOffset, bool above, int reachRange)
        => CreatePath(targets, radiusOffset, above, reachRange, GetMaxPathLength());

    protected Path? CreatePath(IReadOnlySet<BlockPos> targets, int radiusOffset, bool above, int reachRange,
        float maxPathLength)
    {
        if (targets.Count == 0 || Mob.Pos.Y < Level.MinBuildHeight || !CanUpdatePath()) return null;
        if (CurrentPath is { } current && !current.IsDone() && _targetPos is { } target && targets.Contains(target))
            return current;

        var fromPos = above ? Mob.BlockPosition().Offset(0, 1, 0) : Mob.BlockPosition();
        var radius = (int)(maxPathLength + radiusOffset);
        var region = new PathNavigationRegion(Level, fromPos.Offset(-radius, -radius, -radius),
            fromPos.Offset(radius, radius, radius));
        var path = _pathFinder.FindPath(region, Mob, targets, maxPathLength, reachRange, _maxVisitedNodesMultiplier);
        if (path is not null)
        {
            _targetPos = path.Target;
            _reachRange = reachRange;
            ResetStuckTimeout();
        }
        return path;
    }

    public bool MoveTo(double x, double y, double z, double speedModifier)
        => MoveTo(CreatePath(x, y, z, 1), speedModifier);

    public bool MoveTo(double x, double y, double z, int reachRange, double speedModifier)
        => MoveTo(CreatePath(x, y, z, reachRange), speedModifier);

    public bool MoveTo(NacreCraft.Registry.Entity target, double speedModifier)
    {
        var newPath = CreatePath(target, 1);
        return newPath is not null && MoveTo(newPath, speedModifier);
    }

    public bool MoveTo(Path? newPath, double speedModifier)
    {
        if (newPath is null)
        {
            CurrentPath = null;
            return false;
        }
        if (!newPath.SameAs(CurrentPath)) CurrentPath = newPath;
        if (IsDone()) return false;
        if (CurrentPath!.GetNodeCount() <= 0) return false;
        SpeedModifier = speedModifier;
        var mobPos = GetTempMobPos();
        LastStuckCheck = NavigationTick;
        LastStuckCheckPos = mobPos;
        return true;
    }

    public Path? GetPath() => CurrentPath;

    public void Tick()
    {
        NavigationTick++;
        if (HasDelayedRecomputation) RecomputePath();
        if (IsDone()) return;
        if (CanUpdatePath())
        {
            FollowThePath();
        }
        else if (CurrentPath is { } path && !path.IsDone())
        {
            var mobPos = GetTempMobPos();
            var pos = path.GetNextEntityPos(Mob);
            if (mobPos.Y > pos.Y && !Mob.OnGround
                && Mth.Floor(mobPos.X) == Mth.Floor(pos.X) && Mth.Floor(mobPos.Z) == Mth.Floor(pos.Z))
                path.Advance();
        }
        if (IsDone()) return;
        var target = CurrentPath!.GetNextEntityPos(Mob);
        Mob.GetMoveControl().SetWantedPosition(target.X, GetGroundY(target), target.Z, SpeedModifier);
    }

    protected double GetGroundY(Vec3 target)
    {
        //Floor snapping needs the walk evaluator's block-getter overload; the node position is already on the path surface
        return target.Y;
    }

    protected void FollowThePath()
    {
        var mobPos = GetTempMobPos();
        MaxDistanceToWaypoint = Mob.Width > 0.75f ? (float)Mob.Width / 2f : 0.75f - (float)Mob.Width / 2f;
        var currentNodePos = CurrentPath!.GetNextNodePos();
        var xDistance = Math.Abs(Mob.Pos.X - (currentNodePos.X + 0.5));
        var yDistance = Math.Abs(Mob.Pos.Y - currentNodePos.Y);
        var zDistance = Math.Abs(Mob.Pos.Z - (currentNodePos.Z + 0.5));
        var closeEnough = xDistance < MaxDistanceToWaypoint && zDistance < MaxDistanceToWaypoint
                          && yDistance < GetMaxVerticalDistanceToWaypoint();
        if (closeEnough || (CanCutCorner(CurrentPath.GetNextNode().Type) && ShouldTargetNextNodeInDirection(mobPos)))
            CurrentPath.Advance();
        DoStuckDetection(mobPos);
    }

    private bool ShouldTargetNextNodeInDirection(Vec3 mobPosition)
    {
        if (CurrentPath!.GetNextNodeIndex() + 1 >= CurrentPath.GetNodeCount()) return false;
        var currentNode = Vec3.AtBottomCenterOf(CurrentPath.GetNextNodePos());
        if (!mobPosition.CloserThan(currentNode, 2.0)) return false;
        var nextNode = Vec3.AtBottomCenterOf(CurrentPath.GetNodePos(CurrentPath.GetNextNodeIndex() + 1));
        var mobToCurrent = currentNode.Subtract(mobPosition);
        var mobToNext = nextNode.Subtract(mobPosition);
        var mobToCurrentSqr = mobToCurrent.LengthSqr();
        var mobToNextSqr = mobToNext.LengthSqr();
        if (mobToNextSqr < mobToCurrentSqr || mobToCurrentSqr < 0.5)
        {
            var mobDirection = mobToCurrent.Normalize();
            var pathDirection = mobToNext.Normalize();
            return pathDirection.Dot(mobDirection) < 0.0;
        }
        return false;
    }

    protected void DoStuckDetection(Vec3 mobPos)
    {
        if (NavigationTick - LastStuckCheck > StuckCheckInterval)
        {
            var speed = Mob.GetSpeed();
            var effectiveSpeed = speed >= 1f ? speed : speed * speed;
            var thresholdDistance = effectiveSpeed * StuckCheckInterval * StuckThresholdDistanceFactor;
            if (mobPos.DistanceToSqr(LastStuckCheckPos) < thresholdDistance * thresholdDistance)
            {
                _isStuck = true;
                Stop();
            }
            else
            {
                _isStuck = false;
            }
            LastStuckCheck = NavigationTick;
            LastStuckCheckPos = mobPos;
        }
        if (CurrentPath is not { } path || path.IsDone()) return;
        var pos = path.GetNextNodePos();
        var time = Level.GameTime;
        if (pos.Equals(TimeoutCachedNode))
        {
            TimeoutTimer += time - LastTimeoutCheck;
        }
        else
        {
            TimeoutCachedNode = new Vec3i(pos.X, pos.Y, pos.Z);
            var distance = mobPos.DistanceTo(new Vec3(TimeoutCachedNode.X + 0.5, TimeoutCachedNode.Y, TimeoutCachedNode.Z + 0.5));
            TimeoutLimit = Mob.GetSpeed() > 0f ? distance / Mob.GetSpeed() * 20.0 : 0.0;
        }
        if (TimeoutLimit > 0.0 && TimeoutTimer > TimeoutLimit * 3.0) TimeoutPath();
        LastTimeoutCheck = time;
    }

    private void TimeoutPath()
    {
        ResetStuckTimeout();
        Stop();
    }

    private void ResetStuckTimeout()
    {
        TimeoutCachedNode = Vec3i.Zero;
        TimeoutTimer = 0;
        TimeoutLimit = 0.0;
        _isStuck = false;
    }

    public bool IsDone() => CurrentPath is null || CurrentPath.IsDone();

    public bool IsInProgress() => !IsDone();

    public void Stop() => CurrentPath = null;

    protected virtual void TrimPath()
    {
    }

    protected virtual bool CanMoveDirectly(Vec3 startPos, Vec3 stopPos) => false;

    public bool CanCutCorner(PathType pathType)
        => pathType != PathType.FIRE_IN_NEIGHBOR && pathType != PathType.DAMAGING_IN_NEIGHBOR
           && pathType != PathType.WALKABLE_DOOR;

    public bool IsStableDestination(BlockPos pos)
        => Level.GetBlockState(pos.Offset(0, -1, 0)) is { IsAir: false };

    public NodeEvaluator? GetNodeEvaluator() => NodeEvaluator;

    public void SetCanFloat(bool canFloat) => NodeEvaluator?.SetCanFloat(canFloat);

    public bool CanFloat() => NodeEvaluator?.CanFloat() ?? false;

    public void SetCanOpenDoors(bool canOpenDoors) => NodeEvaluator?.SetCanOpenDoors(canOpenDoors);

    public float GetMaxDistanceToWaypoint() => MaxDistanceToWaypoint;

    public virtual float GetMaxVerticalDistanceToWaypoint() => 1f;

    public bool IsStuck() => _isStuck;
}
