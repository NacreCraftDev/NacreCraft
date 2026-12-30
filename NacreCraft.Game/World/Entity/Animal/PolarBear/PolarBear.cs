using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Items;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Animal.PolarBear;

//PolarBear a neutral bear that attacks players near its cubs, maps to vanilla net.minecraft.world.entity.animal.polarbear.PolarBear
//Sound playback, the standing animation sync and the fox target goal are degraded; they are listed in the batch notes
public class PolarBear : Animal, NeutralMob
{
    private static readonly EntityDataAccessor<bool> DataStandingId = new(18, EntityDataSerializers.BooleanId);
    private static readonly EntityDimensions BabyDimensions =
        EntityDimensions.Scalable(0.7f, 0.7f).WithEyeHeight(0.34375f);

    private long _persistentAngerEndTime = NeutralMob.NoAngerEndTime;
    private EntityReference<LivingEntity>? _persistentAngerTarget;
    private int _warningSoundTicks;

    public PolarBear(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataStandingId, false);
    }

    protected override void RegisterGoals()
    {
        base.RegisterGoals();
        GoalSelector.AddGoal(0, new FloatGoal(this));
        GoalSelector.AddGoal(1, new PolarBearMeleeAttackGoal(this));
        GoalSelector.AddGoal(1, new PanicGoal(this, 2.0));
        GoalSelector.AddGoal(4, new FollowParentGoal(this, 1.25));
        GoalSelector.AddGoal(5, new RandomStrollGoal(this, 1.0));
        GoalSelector.AddGoal(6, new LookAtPlayerGoal(this, typeof(Player), 6.0f));
        GoalSelector.AddGoal(7, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new PolarBearHurtByTargetGoal(this));
        TargetSelector.AddGoal(3, new NearestAttackableTargetGoal(this, typeof(Player), 10, true, false,
            (target, level) => !IsBaby && (IsAngryAt(target, level) || HasNearbyCub())));
        TargetSelector.AddGoal(5, new ResetUniversalAngerTargetGoal(this));
    }

    public override bool IsFood(ItemStack stack) => false;

    public override AgeableMob? GetBreedOffspring(ServerLevel level, AgeableMob partner)
        => (AgeableMob?)EntityTypes.POLAR_BEAR.Create(level);

    public bool IsStanding() => SyncedData.Get(DataStandingId);

    public void SetStanding(bool standing) => SyncedData.Set(DataStandingId, standing);

    public override void Tick()
    {
        base.Tick();
        if (_warningSoundTicks > 0) _warningSoundTicks--;
        if (Level is ServerLevel level) ((NeutralMob)this).UpdatePersistentAnger(level, true);
    }

    private void PlayWarningSound()
    {
        if (_warningSoundTicks > 0) return;
        _warningSoundTicks = 40;
        PlaySound(SoundEvents.PolarBearWarning, 1f, 1f);
    }

    public override SoundEvent? GetAmbientSound() => SoundEvents.PolarBearAmbient;
    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => SoundEvents.PolarBearHurt;
    public override SoundEvent? GetDeathSound() => SoundEvents.PolarBearDeath;
    public override SoundEvent? GetStepSound() => SoundEvents.PolarBearStep;

    private bool HasNearbyCub()
    {
        if (Level is not ServerLevel level) return false;
        var bears = level.GetEntitiesOfClass<Animal>(BoundingBox.Inflate(8.0, 4.0, 8.0));
        foreach (var bear in bears)
            if (!ReferenceEquals(bear, this) && bear.GetType() == GetType() && bear.IsBaby) return true;
        return false;
    }

    private bool IsAngryAt(LivingEntity target, ServerLevel level)
        => ((NeutralMob)this).IsAngryAt(target, level);

    public EntityDimensions GetDefaultDimensions(Pose pose)
        => IsBaby ? BabyDimensions : EntityDimensions.Scalable((float)Width, (float)Height);

    public void StartPersistentAngerTimer()
        => ((NeutralMob)this).SetTimeToRemainAngry(GetRandom().NextInt(20 * 39 - 20 * 20 + 1) + 20 * 20);

    public long GetPersistentAngerEndTime() => _persistentAngerEndTime;

    public void SetPersistentAngerEndTime(long endTime) => _persistentAngerEndTime = endTime;

    public EntityReference<LivingEntity>? GetPersistentAngerTarget() => _persistentAngerTarget;

    public void SetPersistentAngerTarget(EntityReference<LivingEntity>? persistentAngerTarget)
        => _persistentAngerTarget = persistentAngerTarget;

    ServerLevel NeutralMob.Level => (ServerLevel)Level!;

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutLong("AngerEndTime", _persistentAngerEndTime);
        _persistentAngerTarget?.Store(tag, "AngryAt");
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        _persistentAngerEndTime = tag.GetLongOr("AngerEndTime", NeutralMob.NoAngerEndTime);
        _persistentAngerTarget = EntityReference<LivingEntity>.Read(tag, "AngryAt");
    }

    //PolarBearMeleeAttackGoal raises the bear up shortly before a hit, maps to vanilla PolarBearMeleeAttackGoal
    private sealed class PolarBearMeleeAttackGoal : MeleeAttackGoal
    {
        private readonly PolarBear _bear;

        public PolarBearMeleeAttackGoal(PolarBear bear) : base(bear, 1.25, true) => _bear = bear;

        protected override void CheckAndPerformAttack(LivingEntity target)
        {
            if (CanPerformAttack(target))
            {
                ResetAttackCooldown();
                if (Mob.Level is ServerLevel level) Mob.DoHurtTarget(level, target);
                _bear.SetStanding(false);
                return;
            }
            if (Mob.Pos.DistanceToSqr(target.Pos) < Math.Pow(target.Width + 3.0, 2))
            {
                if (IsTimeToAttack())
                {
                    _bear.SetStanding(false);
                    ResetAttackCooldown();
                }
                if (GetTicksUntilNextAttack() <= 10)
                {
                    _bear.SetStanding(true);
                    _bear.PlayWarningSound();
                }
                return;
            }
            ResetAttackCooldown();
            _bear.SetStanding(false);
        }

        public override void Stop()
        {
            _bear.SetStanding(false);
            base.Stop();
        }
    }

    //PolarBearHurtByTargetGoal makes a cub alert the adults and stop, maps to vanilla PolarBearHurtByTargetGoal
    private sealed class PolarBearHurtByTargetGoal : HurtByTargetGoal
    {
        private readonly PolarBear _bear;

        public PolarBearHurtByTargetGoal(PolarBear bear) : base(bear) => _bear = bear;

        public override void Start()
        {
            base.Start();
            if (_bear.IsBaby)
            {
                AlertOthers();
                Stop();
            }
        }

        protected override void AlertOther(Mob other, LivingEntity hurtByMob)
        {
            if (other is PolarBear { IsBaby: false }) base.AlertOther(other, hurtByMob);
        }
    }
}
