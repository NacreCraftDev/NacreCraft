using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Entity.Ai.Util;
using NacreCraft.Primitives;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;
using MemoryStatus = NacreCraft.Game.World.Entity.Ai.Memory.MemoryStatus;
using Path = NacreCraft.Game.World.Pathfinder.Path;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//MoveToTargetSink walks a mob toward its WALK_TARGET memory, computing and refreshing the path
//Maps to vanilla net.minecraft.world.entity.ai.behavior.MoveToTargetSink
public sealed class MoveToTargetSink : Behavior<Mob>
{
    private const int MaxCooldownBeforeRetrying = 40;

    private int _remainingCooldown;
    private Path? _path;
    private BlockPos? _lastTargetPos;
    private float _speedModifier;

    public MoveToTargetSink() : this(150, 250)
    {
    }

    public MoveToTargetSink(int minTimeout, int maxTimeout)
        : base(new Dictionary<MemoryModuleType, MemoryStatus>
        {
            [MemoryModuleType.CantReachWalkTargetSince] = MemoryStatus.Registered,
            [MemoryModuleType.Path] = MemoryStatus.ValueAbsent,
            [MemoryModuleType.WalkTarget] = MemoryStatus.ValuePresent,
        }, minTimeout, maxTimeout)
    {
    }

    protected override bool CheckExtraStartConditionsTyped(ServerLevel level, Mob body)
    {
        if (_remainingCooldown > 0)
        {
            _remainingCooldown--;
            return false;
        }

        var brain = body.GetBrain();
        var target = brain.GetMemory(MemoryModuleType.WalkTarget);
        if (!target.IsPresent) return false;
        var walkTarget = target.Get();
        var reached = ReachedTarget(body, walkTarget);
        if (!reached && TryComputePath(body, walkTarget, level.GameTime))
        {
            _lastTargetPos = walkTarget.Target.CurrentBlockPosition();
            return true;
        }

        brain.EraseMemory(MemoryModuleType.WalkTarget);
        if (reached) brain.EraseMemory(MemoryModuleType.CantReachWalkTargetSince);
        return false;
    }

    protected override bool CanStillUseTyped(ServerLevel level, Mob body, long timestamp)
    {
        if (_path is null || _lastTargetPos is null) return false;
        var target = body.GetBrain().GetMemory(MemoryModuleType.WalkTarget);
        var isSpectator = target.IsPresent && IsWalkTargetSpectator(target.Get());
        var navigation = body.GetNavigation();
        return !navigation.IsDone() && target.IsPresent && !ReachedTarget(body, target.Get()) && !isSpectator;
    }

    protected override void StartTyped(ServerLevel level, Mob body, long timestamp)
    {
        if (_path is not null) body.GetBrain().SetMemory(MemoryModuleType.Path, _path);
        if (_path is not null) body.GetNavigation().MoveTo(_path, _speedModifier);
    }

    protected override void TickTyped(ServerLevel level, Mob body, long timestamp)
    {
        var newPath = body.GetNavigation().GetPath();
        var brain = body.GetBrain();
        if (!ReferenceEquals(_path, newPath))
        {
            _path = newPath;
            if (newPath is not null) brain.SetMemory(MemoryModuleType.Path, newPath);
            else brain.EraseMemory(MemoryModuleType.Path);
        }

        if (newPath is null || _lastTargetPos is not { } lastTargetPos) return;
        var targetMemory = brain.GetMemory(MemoryModuleType.WalkTarget);
        if (!targetMemory.IsPresent) return;
        var walkTarget = targetMemory.Get();
        var targetPos = walkTarget.Target.CurrentBlockPosition();
        if (targetPos.AsVec3i().DistSqr(lastTargetPos.AsVec3i()) > 4.0
            && TryComputePath(body, walkTarget, level.GameTime))
        {
            _lastTargetPos = targetPos;
            StartTyped(level, body, timestamp);
        }
    }

    protected override void StopTyped(ServerLevel level, Mob body, long timestamp)
    {
        var brain = body.GetBrain();
        if (brain.GetMemory(MemoryModuleType.WalkTarget) is { IsPresent: true } target
            && !ReachedTarget(body, target.Get()) && body.GetNavigation().IsStuck())
            _remainingCooldown = level.Random.NextInt(MaxCooldownBeforeRetrying);
        body.GetNavigation().Stop();
        brain.EraseMemory(MemoryModuleType.WalkTarget);
        brain.EraseMemory(MemoryModuleType.Path);
        _path = null;
    }

    private bool TryComputePath(Mob body, WalkTarget walkTarget, long timestamp)
    {
        var targetPos = walkTarget.Target.CurrentBlockPosition();
        _path = body.GetNavigation().CreatePath(targetPos, 0);
        _speedModifier = walkTarget.SpeedModifier;
        var brain = body.GetBrain();
        if (ReachedTarget(body, walkTarget))
        {
            brain.EraseMemory(MemoryModuleType.CantReachWalkTargetSince);
            return false;
        }

        var canReach = _path is not null && _path.CanReach();
        if (canReach)
        {
            brain.EraseMemory(MemoryModuleType.CantReachWalkTargetSince);
        }
        else if (!brain.HasMemoryValue(MemoryModuleType.CantReachWalkTargetSince))
        {
            brain.SetMemory(MemoryModuleType.CantReachWalkTargetSince, timestamp);
        }

        if (_path is not null) return true;
        if (body is not PathfinderMob pathfinder) return false;
        var partialStep = DefaultRandomPos.GetPosTowards(pathfinder, 10, 7, Vec3.AtBottomCenterOf(targetPos), Math.PI / 2.0);
        if (partialStep is not { } step) return false;
        _path = body.GetNavigation().CreatePath(step.X, step.Y, step.Z, 0);
        return _path is not null;
    }

    private static bool ReachedTarget(Mob body, WalkTarget walkTarget)
        => walkTarget.Target.CurrentBlockPosition().AsVec3i()
            .DistManhattan(body.BlockPosition().AsVec3i()) <= walkTarget.CloseEnoughDist;

    private static bool IsWalkTargetSpectator(WalkTarget walkTarget)
        => walkTarget.Target is EntityTracker entityTracker && entityTracker.GetEntity().IsSpectator();
}
