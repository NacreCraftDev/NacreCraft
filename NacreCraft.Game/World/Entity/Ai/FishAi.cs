using NacreCraft.Game.World.Entity.Animal.Fish;
using NacreCraft.Game.World.Level;
using NacreCraft.Primitives;
using NacreCraft.Registry.EntityAttribute;
using NacreCraft.Storage;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Entity.Ai;

//FishMoveControl water movement control used by all fish, maps to vanilla net.minecraft.world.entity.animal.fish.AbstractFish.FishMoveControl
public sealed class FishMoveControl : MoveControl
{
    public FishMoveControl(Mob mob) : base(mob)
    {
    }

    public override void Tick()
    {
        if (Mob.IsEyeInFluid(FluidTags.Water)) Mob.AddDeltaMovement(new Vec3(0.0, 0.005, 0.0));
        if (CurrentOperation != Operation.MoveTo || (Mob.NavigationOrNull is { } navigation && navigation.IsDone()))
        {
            Mob.SetSpeed(0f);
            return;
        }

        var targetSpeed = (float)(SpeedModifier * Mob.GetAttributeValue(Attributes.MovementSpeed));
        Mob.SetSpeed(Mth.Lerp(0.125f, Mob.GetSpeed(), targetSpeed * 0.1f));
        var xd = WantedX - Mob.Pos.X;
        var yd = WantedY - Mob.Pos.Y;
        var zd = WantedZ - Mob.Pos.Z;
        if (yd != 0.0)
        {
            var distance = Math.Sqrt(xd * xd + yd * yd + zd * zd);
            if (distance > 1.0E-7)
                Mob.AddDeltaMovement(new Vec3(0.0, Mob.GetSpeed() * (yd / distance) * 0.5, 0.0));
        }
        if (xd != 0.0 || zd != 0.0)
        {
            var yRot = (float)(Mth.Atan2(zd, xd) * (180.0 / Math.PI)) - 90f;
            Mob.YRot = ((Control)this).RotateTowards(Mob.YRot, yRot, 90f);
            var horizontal = MathF.Sqrt((float)(xd * xd + zd * zd));
            if (horizontal > 1.0E-4f)
            {
                var speed = MathF.Min(targetSpeed * 0.08f, 0.2f);
                var velocity = Mob.Velocity;
                Mob.Velocity = new Vec3(xd / horizontal * speed, velocity.Y, zd / horizontal * speed);
            }
        }
    }
}

//FishSwimGoal wanders within water cells, maps to vanilla net.minecraft.world.entity.animal.fish.AbstractFish.FishSwimGoal
public sealed class FishSwimGoal : RandomStrollGoal
{
    private readonly AbstractFish _fish;

    public FishSwimGoal(AbstractFish fish) : base(fish, 1.0, 40)
    {
        _fish = fish;
    }

    public override bool CanUse() => _fish.CanRandomSwim() && base.CanUse();

    protected override Vec3? GetPosition()
    {
        if (Mob.Level is not ServerLevel level) return null;
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var x = Mob.BlockPosition().X + Mob.GetRandom().NextInt(21) - 10;
            var y = Mob.BlockPosition().Y + Mob.GetRandom().NextInt(15) - 7;
            var z = Mob.BlockPosition().Z + Mob.GetRandom().NextInt(21) - 10;
            if (y < level.MinBuildHeight || y >= level.MaxBuildHeight) continue;
            var pos = new BlockPos(x, y, z);
            var here = level.GetFluidState(pos);
            var above = level.GetFluidState(pos.Offset(0, 1, 0));
            if (!here.IsWater && !above.IsWater) continue;
            return Vec3.AtBottomCenterOf(pos);
        }
        return null;
    }
}

//AvoidEntityGoal<T> flees from a nearby entity of the given type, maps to vanilla net.minecraft.world.entity.ai.goal.AvoidEntityGoal
public sealed class AvoidEntityGoal<T> : Goal where T : LivingEntity
{
    private readonly PathfinderMob _mob;
    private readonly Type _avoidType;
    private readonly float _maxDistance;
    private readonly double _walkSpeed;
    private readonly double _sprintSpeed;
    private T? _target;
    private int _recalcPathTicks;

    public AvoidEntityGoal(PathfinderMob mob, Type avoidType, float maxDistance, double walkSpeed,
        double sprintSpeed)
    {
        _mob = mob;
        _avoidType = avoidType;
        _maxDistance = maxDistance;
        _walkSpeed = walkSpeed;
        _sprintSpeed = sprintSpeed;
        SetFlags(Flag.Move | Flag.Look);
    }

    public override bool CanUse()
    {
        if (_mob.Level is not ServerLevel level) return false;
        var box = _mob.BoundingBox.Inflate(_maxDistance, 3.0, _maxDistance);
        _target = null;
        var closest = double.MaxValue;
        foreach (var candidate in level.GetEntitiesOfClass<LivingEntity>(box,
                     e => e.IsAlive() && _avoidType.IsInstanceOfType(e)
                          && (e is not Player player || !player.IsSpectator())))
        {
            var distance = _mob.Pos.DistanceToSqr(candidate.Pos);
            if (distance >= closest) continue;
            closest = distance;
            _target = candidate as T;
        }
        return _target is not null;
    }

    public override bool CanContinueToUse()
        => _target is not null && _target.IsAlive()
           && _mob.Pos.DistanceToSqr(_target.Pos) < _maxDistance * _maxDistance
           && !_mob.GetNavigation().IsDone();

    public override void Start()
    {
        _recalcPathTicks = 0;
        MoveAway();
    }

    public override void Stop()
    {
        _target = null;
        _mob.GetNavigation().Stop();
    }

    public override void Tick()
    {
        if (_target is null || _recalcPathTicks-- > 0) return;
        _recalcPathTicks = AdjustedTickDelay(10);
        _mob.GetLookControl().SetLookAt(_target, 10f, _mob.GetMaxHeadXRot());
        if (_mob.Pos.DistanceToSqr(_target.Pos) < 49.0) _mob.GetNavigation().MoveTo(_target, _sprintSpeed);
        else MoveAway();
    }

    private void MoveAway()
    {
        if (_target is null) return;
        var away = _mob.Pos.Subtract(_target.Pos);
        var length = Math.Sqrt(away.X * away.X + away.Z * away.Z);
        if (length < 1.0E-4)
        {
            away = new Vec3(_mob.GetRandom().NextDouble() - 0.5, 0, _mob.GetRandom().NextDouble() - 0.5);
            length = Math.Sqrt(away.X * away.X + away.Z * away.Z);
        }
        var target = new Vec3(_mob.Pos.X + away.X / length * 8.0, _mob.Pos.Y,
            _mob.Pos.Z + away.Z / length * 8.0);
        _mob.GetNavigation().MoveTo(target.X, target.Y, target.Z, _walkSpeed);
    }
}

//FollowFlockLeaderGoal schools same-type fish around a leader, maps to vanilla net.minecraft.world.entity.ai.goal.FollowFlockLeaderGoal
public sealed class FollowFlockLeaderGoal : Goal
{
    private const int IntervalTicks = 200;
    private readonly AbstractSchoolingFish _fish;
    private int _timeToRecalcPath;
    private int _nextStartTick;

    public FollowFlockLeaderGoal(AbstractSchoolingFish fish)
    {
        _fish = fish;
        _nextStartTick = NextStartTick(fish);
    }

    private static int NextStartTick(AbstractSchoolingFish fish)
        => ReducedTickDelay(IntervalTicks + fish.GetRandom().NextInt(200) % 20);

    public override bool CanUse()
    {
        if (_fish.HasFollowers()) return false;
        if (_fish.IsFollower()) return true;
        if (_nextStartTick > 0)
        {
            _nextStartTick--;
            return false;
        }
        _nextStartTick = NextStartTick(_fish);
        if (_fish.Level is not ServerLevel level) return false;
        var candidates = level.GetEntitiesOfClass<AbstractSchoolingFish>(
            _fish.BoundingBox.Inflate(8.0, 8.0, 8.0),
            fish => ReferenceEquals(fish.GetType(), _fish.GetType()));
        AbstractSchoolingFish? leader = null;
        foreach (var candidate in candidates)
        {
            if (candidate.CanBeFollowed())
            {
                leader = candidate;
                break;
            }
        }
        leader ??= _fish;
        var leaderRef = leader;
        foreach (var fish in candidates)
        {
            if (!fish.IsFollower() && !ReferenceEquals(fish, leaderRef))
                fish.StartFollowing(leaderRef);
        }
        return _fish.IsFollower();
    }

    public override bool CanContinueToUse() => _fish.IsFollower() && _fish.InRangeOfLeader();

    public override void Start() => _timeToRecalcPath = 0;

    public override void Stop() => _fish.StopFollowing();

    public override void Tick()
    {
        if (--_timeToRecalcPath > 0) return;
        _timeToRecalcPath = AdjustedTickDelay(10);
        _fish.PathToLeader();
    }
}
