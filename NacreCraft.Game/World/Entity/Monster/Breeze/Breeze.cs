using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Behavior;
using NacreCraft.Game.World.Entity.Ai.Sensing;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Particle;
using NacreCraft.Game.World.Pathfinder;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using Activity = NacreCraft.Game.World.Entity.Ai.Activity;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Monster;

//Breeze a wind-controlling hostile mob that deflects projectiles and leaps around the fight, maps to vanilla net.minecraft.world.entity.monster.breeze.Breeze
public sealed class Breeze : Monster
{
    private const int SlideParticlesAmount = 20;
    private const int IdleParticlesAmount = 1;
    private const int JumpTrailParticlesAmount = 3;
    private const int JumpTrailDurationTicks = 5;
    private const double JumpCircleDistanceY = 10.0;
    private const float FallDistanceSoundTriggerThreshold = 3.0f;
    private const int WhirlSoundFrequencyMin = 1;
    private const int WhirlSoundFrequencyMax = 80;

    //ProjectileDeflection reverse deflection with the breeze deflect sound, maps to vanilla PROJECTILE_DEFLECTION
    private static readonly ProjectileDeflection BreezeDeflection = new DelegateDeflection((projectile, entity, random) =>
    {
        if (entity is Breeze breeze)
            breeze.PlaySound(SoundEvents.BreezeDeflect, SoundSource.Neutral, 1.0f, 1.0f);
        ProjectileDeflection.Reverse.Deflect(projectile, entity, random);
    });

    //DataPose the synced body pose, maps to vanilla Entity.DATA_POSE
    private static readonly EntityDataAccessor<int> DataPose =
        new(NacreCraft.Registry.Entity.PoseIndex, EntityDataSerializers.Pose);

    private int _jumpTrailStartedTick;
    private int _soundTick;

    public Breeze(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataPose, PoseId(Pose.Standing));
        SetPathfindingMalus(PathType.ON_TOP_OF_TRAPDOOR, -1.0f);
        SetPathfindingMalus(PathType.FIRE, -1.0f);
        XpReward = 10;
        SetBrain(CreateBrain());
        SetHealth(MaxHealth);
    }

    //SetPose updates the pose state and mirrors it into synced entity data, maps to vanilla Entity.setPose
    public override void SetPose(Pose pose)
    {
        base.SetPose(pose);
        SyncedData.Set(DataPose, PoseId(pose));
    }

    //PoseId maps the game pose to its vanilla network pose id
    private static int PoseId(Pose pose) => pose switch
    {
        Pose.Standing => 0,
        Pose.FallFlying => 1,
        Pose.Sleeping => 2,
        Pose.Swimming => 3,
        Pose.SpinAttack => 4,
        Pose.Crouching => 5,
        Pose.LongJumping => 6,
        Pose.Dying => 7,
        Pose.Sitting => 10,
        Pose.Sliding => 15,
        Pose.Shooting => 16,
        Pose.Inhaling => 17,
        _ => 0,
    };

    private Brain CreateBrain()
    {
        var brain = new Brain();
        brain.AddSensor(new NearestLivingEntitySensor<LivingEntity>());
        brain.AddSensor(new HurtBySensor());
        brain.AddSensor(new PlayerSensor());
        brain.AddSensor(new BreezeAttackEntitySensor());
        foreach (var activity in BreezeAi.GetActivities(this)) brain.AddActivity(activity);
        brain.SetDefaultActivity(Activity.Fight);
        brain.UseDefaultActivity();
        return brain;
    }

    public override LivingEntity? GetTarget()
    {
        var brain = GetBrainOrNull();
        if (brain is null) return null;
        var memory = brain.GetMemory(MemoryModuleType.AttackTarget);
        return memory.IsPresent ? memory.Get() : null;
    }

    public override void SetTarget(LivingEntity? target)
    {
        var brain = GetBrainOrNull();
        if (brain is null) return;
        if (target is null) brain.EraseMemory(MemoryModuleType.AttackTarget);
        else brain.SetMemory(MemoryModuleType.AttackTarget, target);
    }

    public override bool CanAttack(LivingEntity? target)
    {
        if (target is null) return false;
        var typeId = target.Type?.Id.Path;
        return (target is Player || typeId == "iron_golem") && base.CanAttack(target);
    }

    public Optional<LivingEntity> GetHurtBy()
    {
        var brain = GetBrainOrNull();
        if (brain is null) return Optional<LivingEntity>.Empty();
        var hurtBy = brain.GetMemory(MemoryModuleType.HurtBy);
        return hurtBy.IsPresent && hurtBy.Get().CausingEntity is LivingEntity attacker
            ? Optional<LivingEntity>.Of(attacker)
            : Optional<LivingEntity>.Empty();
    }

    //WithinInnerCircleRange whether the target lies inside the 4 block horizontal / 10 block vertical inner ring
    public bool WithinInnerCircleRange(Vec3 target)
    {
        var center = Vec3.AtCenterOf(BlockPosition());
        var dx = target.X - center.X;
        var dz = target.Z - center.Z;
        var dy = Math.Abs(target.Y - center.Y);
        return dx * dx + dz * dz < 4.0 * 4.0 && dy < JumpCircleDistanceY;
    }

    public override int GetMaxHeadYRot() => 30;

    public override int GetHeadRotSpeed() => 25;

    public double GetFiringYPosition() => Pos.Y + Height / 2.0 + 0.3;

    public override bool IsInvulnerableTo(ServerLevel? level, DamageSource source)
        => source.CausingEntity is Breeze || base.IsInvulnerableTo(level, source);

    public override bool Hurt(float amount, DamageSource source)
        => source.CausingEntity is Breeze ? false : base.Hurt(amount, source);

    public override double GetFluidJumpThreshold() => EyeHeight;

    public override bool CauseFallDamage(double fallDistance, float damageModifier)
    {
        if (fallDistance > FallDistanceSoundTriggerThreshold) PlaySound(SoundEvents.BreezeLand, 1.0f, 1.0f);
        return base.CauseFallDamage(fallDistance, damageModifier);
    }

    public override ProjectileDeflection Deflection(Projectile projectile)
    {
        if (projectile.Type == EntityTypes.BREEZE_WIND_CHARGE || projectile.Type == EntityTypes.WIND_CHARGE)
            return ProjectileDeflection.None;
        return HasEntityTypeTag(EntityTypeTags.DEFLECTS_PROJECTILES)
            ? BreezeDeflection
            : ProjectileDeflection.None;
    }

    public override SoundEvent? GetAmbientSound()
        => OnGround ? SoundEvents.BreezeIdleGround : SoundEvents.BreezeIdleAir;

    public override void PlayAmbientSound()
    {
        if (GetTarget() is not null && OnGround) return;
        if (GetAmbientSound() is { } ambientSound) PlaySound(ambientSound, GetSoundSource(), 1.0f, 1.0f);
    }

    public void PlayWhirlSound()
    {
        var pitch = 0.7f + 0.4f * GetRandom().NextFloat();
        var volume = 0.8f + 0.2f * GetRandom().NextFloat();
        PlaySound(SoundEvents.BreezeWhirl, GetSoundSource(), volume, pitch);
    }

    public override SoundEvent? GetDeathSound() => SoundEvents.BreezeDeath;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.BreezeHurt;

    protected override void CustomServerAiStep()
    {
        BreezeAi.UpdateActivity(this);
        base.CustomServerAiStep();
    }

    public Breeze ResetJumpTrail()
    {
        _jumpTrailStartedTick = 0;
        return this;
    }

    public void EmitJumpTrailParticles()
    {
        if (++_jumpTrailStartedTick > JumpTrailDurationTicks) return;
        var inBlock = GetInBlockState();
        var ground = inBlock is { IsAir: false } ? inBlock : GetBlockStateOn();
        if (ground is not { } groundState) return;
        var movement = Velocity;
        var centered = Pos.Add(movement).Add(0.0, 0.1, 0.0);
        if (Level is ServerLevel level)
            level.SendParticles(new BlockParticleOption(ParticleTypes.Block, groundState), centered,
                JumpTrailParticlesAmount);
    }

    public void EmitGroundParticles(int amount)
    {
        if (IsPassenger) return;
        var box = BoundingBox;
        var center = new Vec3((box.Min.X + box.Max.X) / 2.0, Pos.Y, (box.Min.Z + box.Max.Z) / 2.0);
        var inBlock = GetInBlockState();
        var ground = inBlock is { IsAir: false } ? inBlock : GetBlockStateOn();
        if (ground is not { } groundState) return;
        if (groundState.Owner is BlockBehaviour behaviour
            && behaviour.GetRenderShape(groundState) == RenderShape.INVISIBLE) return;
        if (Level is ServerLevel level)
            level.SendParticles(new BlockParticleOption(ParticleTypes.Block, groundState), center, amount);
    }

    private BlockState? GetInBlockState()
        => Level is ServerLevel level ? level.GetBlockState(BlockPosition()) : null;

    private BlockState? GetBlockStateOn()
        => Level is ServerLevel level ? level.GetBlockState(GetOnPos()) : null;

    public override void Tick()
    {
        var pose = GetPose();
        switch (pose)
        {
            case Pose.Sliding:
                EmitGroundParticles(SlideParticlesAmount);
                break;
            case Pose.Shooting:
            case Pose.Inhaling:
            case Pose.Standing:
                ResetJumpTrail().EmitGroundParticles(IdleParticlesAmount + GetRandom().NextInt(1));
                break;
            case Pose.LongJumping:
                EmitJumpTrailParticles();
                break;
        }

        _soundTick = _soundTick == 0
            ? GetRandom().NextIntBetweenInclusive(WhirlSoundFrequencyMin, WhirlSoundFrequencyMax)
            : _soundTick - 1;
        if (_soundTick == 0) PlayWhirlSound();
        base.Tick();
    }
}
