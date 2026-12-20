using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Raid;
using NacreCraft.Game.World.Level;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using RaidClass = NacreCraft.Game.World.Entity.Raid.Raid;

namespace NacreCraft.Game.World.Entity.Monster;

//PatrollingMonster a monster that patrols with a target position and optional leader banner, maps to vanilla net.minecraft.world.entity.monster.PatrollingMonster
public abstract class PatrollingMonster : Monster
{
    private BlockPos? _patrolTarget;
    private bool _patrolLeader;
    private bool _patrolling;

    protected PatrollingMonster(EntityType<object> type) : base(type)
    {
    }

    protected override void RegisterGoals()
    {
        base.RegisterGoals();
        GoalSelector.AddGoal(4, new LongDistancePatrolGoal<PatrollingMonster>(this, 0.7, 0.595));
    }

    public virtual bool CanBeLeader() => true;

    public virtual bool CanJoinPatrol() => true;

    public bool IsPatrolLeader() => _patrolLeader;

    public void SetPatrolLeader(bool isLeader)
    {
        _patrolLeader = isLeader;
        _patrolling = true;
        if (!isLeader) return;
        var banner = RaidClass.GetOminousBannerInstance();
        if (!banner.IsEmpty()) SetItemSlot(EquipmentSlot.HEAD, banner);
    }

    public BlockPos? GetPatrolTarget() => _patrolTarget;

    public bool HasPatrolTarget() => _patrolTarget is not null;

    public void SetPatrolTarget(BlockPos? target)
    {
        _patrolTarget = target;
        _patrolling = true;
    }

    public bool IsPatrolling() => _patrolling;

    public void SetPatrolling(bool value) => _patrolling = value;

    public void FindPatrolTarget()
    {
        _patrolTarget = BlockPosition().Offset(GetRandom().NextInt(1000) - 500, 0, GetRandom().NextInt(1000) - 500);
        _patrolling = true;
    }

    public override void Tick()
    {
        base.Tick();
        if (_patrolling && _patrolTarget is { } target && GetTarget() is null)
        {
            var dx = target.X + 0.5 - Pos.X;
            var dz = target.Z + 0.5 - Pos.Z;
            var distance = Math.Sqrt(dx * dx + dz * dz);
            if (distance < 2.0)
            {
                if (_patrolLeader || IsPatrolLeader()) FindPatrolTarget();
                return;
            }
            if (_patrolTarget is not null)
                Velocity = new Vec3(dx / distance * 0.25, Velocity.Y, dz / distance * 0.25);
        }
    }

    public static bool CheckPatrollingMonsterSpawnRules(EntityType<object> type, ServerLevel level,
        EntitySpawnReason spawnReason, BlockPos pos, RandomSource random)
    {
        if (level.GetLightValue(LightLayer.Block, pos) > 8) return false;
        return Monster.CheckAnyLightMonsterSpawnRules(type, level, spawnReason, pos, random);
    }

    public override bool RemoveWhenFarAway(double distSqr)
        => !IsPatrolling() || distSqr > 16384.0;

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        if (_patrolTarget is { } target)
        {
            tag.PutInt("PatrolTargetX", target.X);
            tag.PutInt("PatrolTargetY", target.Y);
            tag.PutInt("PatrolTargetZ", target.Z);
        }
        tag.PutBoolean("PatrolLeader", _patrolLeader);
        tag.PutBoolean("Patrolling", _patrolling);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        if (tag.Contains("PatrolTargetX"))
            _patrolTarget = new BlockPos(tag.GetIntOr("PatrolTargetX", 0), tag.GetIntOr("PatrolTargetY", 0),
                tag.GetIntOr("PatrolTargetZ", 0));
        _patrolLeader = tag.GetBooleanOr("PatrolLeader", false);
        _patrolling = tag.GetBooleanOr("Patrolling", false);
    }

    //LongDistancePatrolGoal drives a patrol member toward its patrol target and shares new targets with nearby companions
    //Maps to vanilla net.minecraft.world.entity.monster.PatrollingMonster.LongDistancePatrolGoal
    public sealed class LongDistancePatrolGoal<T> : Goal where T : PatrollingMonster
    {
        private readonly T _mob;
        private readonly double _speedModifier;
        private readonly double _leaderSpeedModifier;
        private long _cooldownUntil = -1;

        public LongDistancePatrolGoal(T mob, double speedModifier, double leaderSpeedModifier)
        {
            _mob = mob;
            _speedModifier = speedModifier;
            _leaderSpeedModifier = leaderSpeedModifier;
            SetFlags(Flag.Move);
        }

        public override bool CanUse()
        {
            if (_mob.Level is not ServerLevel level || level.GameTime < _cooldownUntil) return false;
            return _mob.IsPatrolling() && _mob.GetTarget() is null && !_mob.HasControllingPassenger()
                   && _mob.GetPatrolTarget() is not null;
        }

        public override void Start()
        {
        }

        public override void Stop()
        {
        }

        public override void Tick()
        {
            if (_mob.Level is not ServerLevel level) return;
            var target = _mob.GetPatrolTarget();
            if (target is not { } patrolTarget) return;
            var navigation = _mob.GetNavigation();
            if (!navigation.IsDone()) return;
            var companions = level.GetEntitiesOfClass<PatrollingMonster>(_mob.BoundingBox.Inflate(16.0, 16.0, 16.0),
                mob => mob.CanJoinPatrol() && !ReferenceEquals(mob, _mob));
            if (!_mob.IsPatrolLeader() && _mob.IsPatrolling() && companions.Count == 0)
            {
                _mob.SetPatrolling(false);
                return;
            }
            var targetPos = new Vec3(patrolTarget.X + 0.5, patrolTarget.Y, patrolTarget.Z + 0.5);
            var distanceSqr = _mob.Pos.DistanceToSqr(targetPos);
            if (!_mob.IsPatrolLeader() || distanceSqr > 100.0)
            {
                if (!navigation.MoveTo(patrolTarget.X, patrolTarget.Y, patrolTarget.Z,
                        _mob.IsPatrolLeader() ? _leaderSpeedModifier : _speedModifier))
                {
                    _cooldownUntil = level.GameTime + 200;
                    return;
                }
                if (_mob.IsPatrolLeader())
                {
                    foreach (var companion in companions) companion.SetPatrolTarget(patrolTarget);
                }
                return;
            }
            _mob.FindPatrolTarget();
        }
    }
}
