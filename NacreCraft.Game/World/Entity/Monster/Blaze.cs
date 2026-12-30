using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Level;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster;

//Blaze a floating fire monster that charges and shoots small fireballs, maps to vanilla net.minecraft.world.entity.monster.Blaze
public class Blaze : Monster
{
    private static readonly EntityDataAccessor<byte> DataFlags = new(16, EntityDataSerializers.Byte);

    private int _attackStep;
    private int _attackTime;
    private int _lastSeen;

    public Blaze(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataFlags, (byte)0);
    }

    public bool IsCharged() => (SyncedData.Get(DataFlags) & 1) != 0;

    private void SetCharged(bool charged)
    {
        var flags = SyncedData.Get(DataFlags);
        SyncedData.Set(DataFlags, charged ? (byte)(flags | 1) : (byte)(flags & ~1));
    }

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(4, new BlazeAttackGoal(this));
        GoalSelector.AddGoal(7, new WaterAvoidingRandomStrollGoal(this, 1.0));
        GoalSelector.AddGoal(8, new LookAtPlayerGoal(this, typeof(Player), 8.0f));
        GoalSelector.AddGoal(8, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new HurtByTargetGoal(this));
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(Player), true));
    }

    public override void Tick()
    {
        if (!OnGround && Velocity.Y < 0.0)
            SetDeltaMovement(new Vec3(Velocity.X, Velocity.Y * 0.6, Velocity.Z));
        base.Tick();
    }

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level) return;
        var target = GetTarget() ?? MonsterSupport.FindNearestPlayer(this, level, 48.0);
        if (target is not null && !ReferenceEquals(target, GetTarget())) SetTarget(target);
        target = GetTarget();
        if (target is null)
        {
            SetCharged(false);
            return;
        }
        var distance = Pos.DistanceToSqr(target.Pos);
        if (distance < 4.0)
        {
            if (_attackTime <= 0)
            {
                _attackTime = 20;
                DoHurtTarget(level, target);
            }
        }
        else if (distance < 48.0 * 48.0 && MonsterSupport.HasLineOfSight(this, target))
        {
            if (_attackTime <= 0)
            {
                _attackStep++;
                if (_attackStep == 1)
                {
                    _attackTime = 60;
                    SetCharged(true);
                }
                else if (_attackStep <= 4)
                {
                    _attackTime = 6;
                }
                else
                {
                    _attackTime = 100;
                    _attackStep = 0;
                    SetCharged(false);
                }
                if (_attackStep > 1) ShootSmallFireball(level, target);
            }
        }
        else if (_lastSeen < 5)
        {
            _lastSeen++;
        }
        _lastSeen = MonsterSupport.HasLineOfSight(this, target) ? 0 : _lastSeen;
        LookControl.SetLookAt(target);
        if (_attackTime > 0) _attackTime--;
    }

    private void ShootSmallFireball(ServerLevel level, LivingEntity target)
    {
        var origin = Pos.Add(0.0, EyeHeight, 0.0);
        var direction = new Vec3(target.Pos.X - Pos.X, target.Pos.Y + target.Height * 0.5 - (Pos.Y + 0.5),
            target.Pos.Z - Pos.Z);
        var length = direction.Length();
        if (length < 1.0E-4) return;
        var fireball = new SmallFireball(EntityTypes.SMALL_FIREBALL) { Level = level, Pos = origin };
        fireball.SetOwner(this);
        fireball.Shoot(direction.X, direction.Y, direction.Z, 1.0f, 0f);
        level.AddEntity(fireball);
        level.LevelEvent(1018, BlockPosition(), 0);
    }

    public override SoundEvent? GetAmbientSound() => SoundEvents.BlazeAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.BlazeHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.BlazeDeath;

    //BlazeAttackGoal keeps the vanilla goal shape while CustomServerAiStep performs the same charge cycle
    private sealed class BlazeAttackGoal(Blaze blaze) : Goal
    {
        public override bool CanUse() => blaze.GetTarget() is { } target && target.IsAlive() && blaze.CanAttack(target);

        public override void Start() { }

        public override void Stop() { blaze.SetCharged(false); }
    }
}
