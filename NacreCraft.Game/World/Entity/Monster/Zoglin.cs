using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Level;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;
using AttributeSupplier = NacreCraft.Registry.EntityAttribute.AttributeSupplier;

namespace NacreCraft.Game.World.Entity.Monster;

//Zoglin a hostile zombified hoglin that charges its enemies, maps to vanilla net.minecraft.world.entity.monster.Zoglin
//Includes the baby variant, attack animation, knockback throw and NBT persistence
public class Zoglin : Monster
{
    public const int AttackInterval = 40;
    public const int BabyAttackInterval = 15;
    public const int AttackDuration = 200;
    public const float BabyAttackDamage = 0.5f;
    public const float ProbabilityOfSpawningAsBaby = 0.2f;

    public static readonly EntityDataAccessor<bool> DATA_BABY_ID =
        new(8, NacreCraft.Game.Network.Protocol.Game.EntityDataSerializers.BooleanId);

    private static readonly EntityDimensions BabyDimensions =
        EntityDimensions.Scalable(0.75f, 0.85f).WithEyeHeight(0.625f);

    private int _attackAnimationRemainingTicks;

    public Zoglin(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DATA_BABY_ID, false);
        XpReward = 5;
    }

    public static AttributeSupplier.Builder CreateAttributes()
        => AttributeSupplier.Builder.Create()
            .Add(EntityAttributes.MaxHealth, 40.0)
            .Add(EntityAttributes.MovementSpeed, 0.3)
            .Add(EntityAttributes.KnockbackResistance, 0.6)
            .Add(EntityAttributes.AttackKnockback, 1.0)
            .Add(EntityAttributes.AttackDamage, 6.0);

    public override bool IsBaby
    {
        get => SyncedData.Get(DATA_BABY_ID);
        set => SetBaby(value);
    }

    public void SetBaby(bool baby)
    {
        SyncedData.Set(DATA_BABY_ID, baby);
        if (Level is ServerLevel && Attributes is { } attributes)
            attributes.GetInstance(EntityAttributes.AttackDamage)?.SetBaseValue(baby ? BabyAttackDamage : 6.0);
    }

    public bool IsAdult => !IsBaby;

    public int GetAttackAnimationRemainingTicks() => _attackAnimationRemainingTicks;

    public override double Width => IsBaby ? 0.75 : base.Width;
    public override double Height => IsBaby ? 0.85 : base.Height;
    public override double EyeHeight => IsBaby ? 0.625 : base.EyeHeight;

    public override EntityDimensions GetDefaultDimensions(NacreCraft.Game.World.Entity.Pose pose)
        => IsBaby ? BabyDimensions : base.GetDefaultDimensions(pose);

    public override void OnSyncedDataUpdated<T>(EntityDataAccessor<T> accessor)
    {
        base.OnSyncedDataUpdated(accessor);
        if (accessor.Index == DATA_BABY_ID.Index) RefreshDimensions();
    }

    public override SpawnGroupData? FinalizeSpawn(ServerLevel level, EntitySpawnReason spawnReason, SpawnGroupData? groupData)
    {
        if (level.Random.NextFloat() < ProbabilityOfSpawningAsBaby) SetBaby(true);
        return base.FinalizeSpawn(level, spawnReason, groupData);
    }

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(0, new FloatGoal(this));
        GoalSelector.AddGoal(2, new MeleeAttackGoal(this, 1.0, false));
        GoalSelector.AddGoal(5, new WaterAvoidingRandomStrollGoal(this, 0.4));
        GoalSelector.AddGoal(6, new LookAtPlayerGoal(this, typeof(Player), 8.0f));
        GoalSelector.AddGoal(6, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new HurtByTargetGoal(this));
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(Player), true));
    }

    public override bool DoHurtTarget(ServerLevel level, LivingEntity target)
    {
        _attackAnimationRemainingTicks = 10;
        BroadcastEntityEvent(4);
        MakeSound(SoundEvents.ZoglinAttack, 1.0f, 1.0f);
        var attackDamage = (float)GetAttributeValue(EntityAttributes.AttackDamage);
        var actualDamage = !IsBaby && (int)attackDamage > 0
            ? attackDamage / 2.0f + level.Random.NextInt((int)attackDamage)
            : attackDamage;
        var source = DamageSources().MobAttack(this);
        if (!target.HurtServer(level, source, actualDamage)) return false;
        if (target.IsDeadOrDying) KilledEntity(level, target, source);
        if (!IsBaby) ThrowTarget(target);
        return true;
    }

    private void ThrowTarget(LivingEntity target)
    {
        var knockbackPower = GetAttributeValue(EntityAttributes.AttackKnockback);
        var knockbackResistance = target.KnockbackResistance;
        var effective = knockbackPower - knockbackResistance;
        if (effective <= 0.0) return;
        var xd = target.Pos.X - Pos.X;
        var zd = target.Pos.Z - Pos.Z;
        var length = Math.Sqrt(xd * xd + zd * zd);
        if (length < 1.0e-6) return;
        var random = Level is ServerLevel level ? level.Random : GetRandom();
        var angle = (random.NextInt(21) - 10) * (MathF.PI / 180f);
        var horizontalScale = effective * (random.NextFloat() * 0.5f + 0.2f);
        var dirX = xd / length;
        var dirZ = zd / length;
        var cos = MathF.Cos(angle);
        var sin = MathF.Sin(angle);
        var px = (dirX * cos - dirZ * sin) * horizontalScale;
        var pz = (dirZ * cos + dirX * sin) * horizontalScale;
        var py = effective * random.NextFloat() * 0.5;
        target.Push(new Vec3(px, py, pz));
        target.MarkHurt();
    }

    public override bool CanBeLeashed() => true;

    protected override void BlockedByItem(LivingEntity defender, DamageSource source, float damage)
    {
        if (!IsBaby) ThrowTarget(defender);
    }

    public override bool HurtServer(ServerLevel level, DamageSource source, float amount)
    {
        var wasHurt = base.HurtServer(level, source, amount);
        if (wasHurt && source.CausingEntity is LivingEntity attacker && CanAttack(attacker))
        {
            var current = GetTarget();
            if (current is null || Pos.DistanceToSqr(attacker.Pos) <= Pos.DistanceToSqr(current.Pos) + 16.0)
                SetTarget(attacker);
        }
        return wasHurt;
    }

    public override void Tick()
    {
        base.Tick();
        if (_attackAnimationRemainingTicks > 0) _attackAnimationRemainingTicks--;
    }

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level) return;
        var target = GetTarget() ?? MonsterSupport.FindNearestPlayer(this, level, 16.0);
        if (target is not null && !ReferenceEquals(target, GetTarget())) SetTarget(target);
        target = GetTarget();
        if (target is null || !target.IsAlive()) return;
        LookControl.SetLookAt(target);
        var interval = IsBaby ? BabyAttackInterval : AttackInterval;
        if (Pos.DistanceToSqr(target.Pos) < 4.0 && TickCount % interval == 0)
            DoHurtTarget(level, target);
    }

    public override void HandleEntityEvent(byte id)
    {
        if (id == 4)
        {
            _attackAnimationRemainingTicks = 10;
            MakeSound(SoundEvents.ZoglinAttack, 1.0f, 1.0f);
            return;
        }
        base.HandleEntityEvent(id);
    }

    public override SoundEvent? GetAmbientSound()
        => GetTarget() is not null ? SoundEvents.ZoglinAngry : SoundEvents.ZoglinAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.ZoglinHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.ZoglinDeath;

    public override SoundEvent? GetStepSound() => SoundEvents.ZoglinStep;

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutBoolean("IsBaby", IsBaby);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetBaby(tag.GetBooleanOr("IsBaby", false));
    }
}
