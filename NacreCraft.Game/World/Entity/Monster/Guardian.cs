using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Level;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster;

//Guardian an aquatic monster that charges a laser beam at its target, maps to vanilla net.minecraft.world.entity.monster.Guardian
public class Guardian : Monster
{
    private static readonly EntityDataAccessor<bool> DataMoving = new(16, EntityDataSerializers.BooleanId);
    private static readonly EntityDataAccessor<int> DataAttackTarget = new(17, EntityDataSerializers.IntId);
    private int _attackTime;

    public Guardian(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataMoving, false);
        SyncedData.Define(DataAttackTarget, 0);
    }

    public override bool IsInWater => Level is ServerLevel level && level.GetFluidState(BlockPosition()).IsWater;

    public bool IsMoving() => SyncedData.Get(DataMoving);

    public void SetMoving(bool moving) => SyncedData.Set(DataMoving, moving);

    public virtual int GetAttackDuration() => 80;

    public bool HasActiveAttackTarget() => SyncedData.Get(DataAttackTarget) != 0;

    public LivingEntity? GetActiveAttackTarget() => HasActiveAttackTarget() ? GetTarget() : null;

    public void SetActiveAttackTarget(LivingEntity? target)
        => SyncedData.Set(DataAttackTarget, target?.EntityId ?? 0);

    protected virtual SoundEvent GetFlopSound() => SoundEvents.GuardianFlop;

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(8, new LookAtPlayerGoal(this, typeof(Player), 8.0f));
        GoalSelector.AddGoal(9, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new NearestAttackableTargetGoal(this, typeof(Player), true));
    }

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level) return;
        var target = GetTarget() ?? MonsterSupport.FindNearestPlayer(this, level, 16.0);
        if (target is not null && !ReferenceEquals(target, GetTarget())) SetTarget(target);
        target = GetTarget();
        if (target is null || !target.IsAlive())
        {
            _attackTime = 0;
            SetMoving(false);
            SetActiveAttackTarget(null);
            return;
        }
        LookControl.SetLookAt(target);
        var distance = Pos.DistanceToSqr(target.Pos);
        if (distance <= 16.0 * 16.0 && MonsterSupport.HasLineOfSight(this, target))
        {
            if (_attackTime == 0)
            {
                SetActiveAttackTarget(target);
                PlaySound(SoundEvents.GuardianAttack, 1.0f, 1.0f);
                BroadcastEntityEvent(21);
            }
            _attackTime++;
            if (_attackTime >= GetAttackDuration())
            {
                _attackTime = 0;
                var magicDamage = 1.0f;
                if (level.DifficultyName == "hard") magicDamage += 2.0f;
                if (this is ElderGuardian) magicDamage += 2.0f;
                target.HurtServer(level, DamageSources().IndirectMagic(this, this), magicDamage);
                DoHurtTarget(level, target);
                SetActiveAttackTarget(null);
                SetTarget(null);
            }
        }
        else
        {
            _attackTime = 0;
            SetActiveAttackTarget(null);
        }
        if (distance > 9.0)
        {
            MonsterSupport.MoveToward(this, target, 0.15);
            SetMoving(true);
        }
        else
        {
            SetMoving(false);
        }
    }

    public override SoundEvent? GetAmbientSound()
        => IsInWater ? SoundEvents.GuardianAmbient : SoundEvents.GuardianAmbientLand;

    public override SoundEvent? GetHurtSound(DamageSource source)
        => IsInWater ? SoundEvents.GuardianHurt : SoundEvents.GuardianHurtLand;

    public override SoundEvent? GetDeathSound()
        => IsInWater ? SoundEvents.GuardianDeath : SoundEvents.GuardianDeathLand;
}

//ElderGuardian the stronger guardian found in ocean monuments, maps to vanilla net.minecraft.world.entity.monster.ElderGuardian
public class ElderGuardian : Guardian
{
    public ElderGuardian(EntityType<object> type) : base(type)
    {
        SetPersistenceRequired();
    }

    public override int GetAttackDuration() => 60;

    protected override SoundEvent GetFlopSound() => SoundEvents.ElderGuardianFlop;

    public override SoundEvent? GetAmbientSound()
        => IsInWater ? SoundEvents.ElderGuardianAmbient : SoundEvents.ElderGuardianAmbientLand;

    public override SoundEvent? GetHurtSound(DamageSource source)
        => IsInWater ? SoundEvents.ElderGuardianHurt : SoundEvents.ElderGuardianHurtLand;

    public override SoundEvent? GetDeathSound()
        => IsInWater ? SoundEvents.ElderGuardianDeath : SoundEvents.ElderGuardianDeathLand;

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level) return;
        if ((TickCount + EntityId) % 1200 != 0) return;
        foreach (var player in level.GetEntitiesOfClass<Player>(BoundingBox.Inflate(50.0, 50.0, 50.0),
                     candidate => candidate.IsAlive()))
            player.AddEffect(new MobEffectInstance(MobEffects.MINING_FATIGUE, 6000, 2, false, true));
    }
}
