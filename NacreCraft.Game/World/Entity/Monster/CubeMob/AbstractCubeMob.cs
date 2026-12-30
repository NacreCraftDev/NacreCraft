using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Particle;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using EntityAttribute = NacreCraft.Registry.EntityAttribute.Attributes;

namespace NacreCraft.Game.World.Entity.Monster;

//AbstractCubeMob shared base of cube-shaped ageable mobs, maps to vanilla net.minecraft.world.entity.monster.cubemob.AbstractCubeMob
public abstract class AbstractCubeMob : AgeableMob
{
    public const int MinSize = 1;
    public const int MaxSize = 127;

    protected static readonly EntityDataAccessor<int> IdSize = new(18, EntityDataSerializers.IntId);

    public float TargetSquish;
    public float Squish;
    public float OSquish;

    private bool _wasOnGround;

    protected AbstractCubeMob(EntityType<object> type) : base(type)
    {
        SyncedData.Define(IdSize, 1);
        MoveControl = new CubeMobMoveControl(this);
        SetSize(1, false);
        SetHealth(MaxHealth);
    }

    public int GetSize() => SyncedData.Get(IdSize);

    public bool IsTiny() => GetSize() <= 1;

    protected virtual void SetCubeMobHealth(int actualSize)
    {
        Attributes?.GetInstance(EntityAttribute.MaxHealth)?.SetBaseValue(actualSize * actualSize);
    }

    public virtual void SetSize(int size, bool updateHealth)
    {
        var actualSize = Math.Clamp(size, MinSize, MaxSize);
        SyncedData.Set(IdSize, actualSize);
        SetCubeMobHealth(actualSize);
        Attributes?.GetInstance(EntityAttribute.MovementSpeed)?.SetBaseValue(0.2f + 0.1f * actualSize);
        if (updateHealth) SetHealth(MaxHealth);
    }

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(1, new CubeMobFloatGoal(this));
        GoalSelector.AddGoal(4, new CubeMobRandomDirectionGoal(this));
        GoalSelector.AddGoal(5, new CubeMobKeepOnJumpingGoal(this));
        AddBehaviourGoals();
        AddTargetingGoals();
    }

    protected abstract void AddBehaviourGoals();

    protected abstract void AddTargetingGoals();

    //GetBreedOffspring cube mobs do not breed through the animal breeding path, maps to vanilla AbstractCubeMob.getBreedOffspring
    public override AgeableMob? GetBreedOffspring(ServerLevel level, AgeableMob partner) => null;

    public override SpawnGroupData? FinalizeSpawn(ServerLevel level, EntitySpawnReason spawnReason,
        SpawnGroupData? groupData)
    {
        var data = base.FinalizeSpawn(level, spawnReason, groupData);
        SetSpawnSize(level);
        return data;
    }

    protected virtual void SetSpawnSize(ServerLevel level)
    {
        var sizeScale = GetRandom().NextInt(3);
        var size = 1 << sizeScale;
        SetSize(size, true);
    }

    public override double Width => base.Width * GetSize();

    public override double Height => base.Height * GetSize();

    public override double EyeHeight => base.EyeHeight * GetSize();

    public EntityDimensions GetDefaultDimensions(Pose pose)
        => EntityDimensions.Scalable((float)base.Width, (float)base.Height).Scale(GetSize());

    protected abstract object? GetParticleType();

    protected abstract SoundEvent GetSquishSound();

    protected abstract SoundEvent GetJumpSound();

    public override abstract SoundEvent? GetHurtSound(DamageSource source);

    public override abstract SoundEvent? GetDeathSound();

    protected virtual int GetSplitCount() => 2 + GetRandom().NextInt(3);

    protected virtual void SetUpSplitCube(AbstractCubeMob cubeMob, int halfSize, float xd, float zd)
    {
        cubeMob.SetSize(halfSize, true);
        cubeMob.SnapTo(Pos.X + xd, Pos.Y + 0.5, Pos.Z + zd, GetRandom().NextFloat() * 360f, 0f);
    }

    protected virtual bool IsDealsDamage => !IsTiny() && !NoAi && IsAlive();

    protected virtual float GetAttackDamage() => (float)GetAttributeValue(EntityAttribute.AttackDamage);

    protected virtual void DealDamage(LivingEntity target)
    {
        if (Level is not ServerLevel level) return;
        if (!IsAlive() || !IsWithinMeleeAttackRange(target) || !HasLineOfSight(target)) return;
        var source = DamageSources().MobAttack(this);
        if (!target.HurtServer(level, source, GetAttackDamage())) return;
        PlaySound(SoundEvents.SlimeAttack, 1.0f,
            (GetRandom().NextFloat() - GetRandom().NextFloat()) * 0.2f + 1.0f);
    }

    public override void PlayerTouch(Player player)
    {
        if (IsDealsDamage) DealDamage(player);
    }

    public override void Tick()
    {
        OSquish = Squish;
        Squish += (TargetSquish - Squish) * 0.5f;
        base.Tick();
        if (OnGround && !_wasOnGround)
        {
            var size = (float)Width * 2f;
            if (Level is ServerLevel level && GetParticleType() is { } particle)
            {
                for (var i = 0; i < size * 16f; i++)
                {
                    var dir = GetRandom().NextFloat() * MathF.PI * 2f;
                    var d = GetRandom().NextFloat() * 0.5f + 0.5f;
                    var xd = MathF.Sin(dir) * (size / 2f) * d;
                    var zd = MathF.Cos(dir) * (size / 2f) * d;
                    level.SendParticles(particle, new Vec3(Pos.X + xd, Pos.Y, Pos.Z + zd), 1);
                }
            }
            PlaySound(GetSquishSound(), GetSoundVolume(),
                ((GetRandom().NextFloat() - GetRandom().NextFloat()) * 0.2f + 1f) / 0.8f);
            TargetSquish = -0.5f;
        }
        else if (!OnGround && _wasOnGround)
        {
            TargetSquish = 1.0f;
        }
        _wasOnGround = OnGround;
        DecreaseSquish();
    }

    protected virtual void DecreaseSquish() => TargetSquish *= 0.6f;

    protected virtual int GetJumpDelay() => GetRandom().NextInt(20) + 10;

    public override SoundSource GetSoundSource() => SoundSource.Hostile;

    public override float GetSoundVolume() => 0.4f * GetSize();

    public override int GetMaxHeadXRot() => 0;

    protected virtual bool DoPlayJumpSound() => GetSize() > 0;

    public float GetSoundPitch()
    {
        var pitchAdjuster = IsTiny() ? 1.4f : 0.8f;
        return ((GetRandom().NextFloat() - GetRandom().NextFloat()) * 0.2f + 1f) * pitchAdjuster;
    }

    public override void JumpFromGround()
    {
        var movement = Velocity;
        Velocity = new Vec3(movement.X, GetJumpPower(), movement.Z);
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("Size", GetSize() - 1);
        tag.PutBoolean("wasOnGround", _wasOnGround);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        SetSize(tag.GetIntOr("Size", 0) + 1, false);
        base.ReadAdditionalSaveData(tag);
        _wasOnGround = tag.GetBooleanOr("wasOnGround", false);
    }

    protected override void Die()
    {
        if (Level is ServerLevel level && GetSize() > 1 && IsDeadOrDying)
        {
            var halfSize = GetSize() / 2;
            var offset = (float)Width / 4f;
            var count = GetSplitCount();
            for (var i = 0; i < count; i++)
            {
                var xd = (i % 2 - 0.5f) * offset;
                var zd = (i / 2 - 0.5f) * offset;
                if (Type?.Create(level) is not AbstractCubeMob child) continue;
                SetUpSplitCube(child, halfSize, xd, zd);
                level.AddEntity(child);
            }
        }
        base.Die();
    }

    protected class CubeMobMoveControl : MoveControl
    {
        private float _yRot;
        private int _jumpDelay;
        private bool _isAggressive;
        private readonly AbstractCubeMob _cube;

        public CubeMobMoveControl(AbstractCubeMob cube) : base(cube)
        {
            _cube = cube;
            _yRot = 180f * cube.YRot / MathF.PI;
        }

        public void SetDirection(float yRot, bool aggressive)
        {
            _yRot = yRot;
            _isAggressive = aggressive;
        }

        public void SetWantedMovement(double speedModifier)
        {
            SpeedModifier = speedModifier;
            CurrentOperation = Operation.MoveTo;
        }

        public override void Tick()
        {
            _cube.YRot = ((Control)this).RotateTowards(_cube.YRot, _yRot, 90f);
            if (CurrentOperation != Operation.MoveTo)
            {
                _cube.SetZza(0f);
                return;
            }
            CurrentOperation = Operation.Wait;
            if (_cube.OnGround)
            {
                _cube.SetSpeed((float)(SpeedModifier * _cube.GetAttributeValue(EntityAttribute.MovementSpeed)));
                if (_jumpDelay-- <= 0)
                {
                    _jumpDelay = _cube.GetJumpDelay();
                    if (_isAggressive) _jumpDelay /= 3;
                    _cube.GetJumpControl().Jump();
                    if (_cube.DoPlayJumpSound())
                        _cube.PlaySound(_cube.GetJumpSound(), _cube.GetSoundVolume(), _cube.GetSoundPitch());
                }
                else
                {
                    _cube.SetXxa(0f);
                    _cube.SetZza(0f);
                    _cube.SetSpeed(0f);
                }
            }
            else
            {
                _cube.SetSpeed((float)(SpeedModifier * _cube.GetAttributeValue(EntityAttribute.MovementSpeed)));
            }
        }
    }

    private sealed class CubeMobFloatGoal : Goal
    {
        private readonly AbstractCubeMob _cube;

        public CubeMobFloatGoal(AbstractCubeMob cube)
        {
            _cube = cube;
            SetFlags(Flag.Jump | Flag.Move);
        }

        public override bool CanUse()
        {
            _cube.GetNavigation().SetCanFloat(true);
            return (_cube.IsInWater || _cube.IsInLava) && _cube.MoveControl is CubeMobMoveControl;
        }

        public override bool RequiresUpdateEveryTick() => true;

        public override void Tick()
        {
            if (_cube.GetRandom().NextFloat() < 0.8f) _cube.GetJumpControl().Jump();
            if (_cube.MoveControl is CubeMobMoveControl control) control.SetWantedMovement(1.2);
        }
    }

    private sealed class CubeMobRandomDirectionGoal : Goal
    {
        private readonly AbstractCubeMob _cube;
        private float _chosenDegrees;
        private int _nextRandomizeTime;

        public CubeMobRandomDirectionGoal(AbstractCubeMob cube)
        {
            _cube = cube;
            SetFlags(Flag.Look);
        }

        public override bool CanUse()
            => _cube.GetTargetUnchecked() is null
               && (_cube.OnGround || _cube.IsInWater || _cube.IsInLava || _cube.HasEffect(MobEffects.LEVITATION))
               && _cube.MoveControl is CubeMobMoveControl;

        public override void Tick()
        {
            if (--_nextRandomizeTime <= 0)
            {
                _nextRandomizeTime = AdjustedTickDelay(40 + _cube.GetRandom().NextInt(60));
                _chosenDegrees = _cube.GetRandom().NextInt(360);
            }
            if (_cube.MoveControl is CubeMobMoveControl control) control.SetDirection(_chosenDegrees, false);
        }
    }

    private sealed class CubeMobKeepOnJumpingGoal : Goal
    {
        private readonly AbstractCubeMob _cube;

        public CubeMobKeepOnJumpingGoal(AbstractCubeMob cube)
        {
            _cube = cube;
            SetFlags(Flag.Jump | Flag.Move);
        }

        public override bool CanUse() => !_cube.IsPassenger;

        public override void Tick()
        {
            if (_cube.MoveControl is CubeMobMoveControl control) control.SetWantedMovement(1.0);
        }
    }

    protected sealed class CubeMobAttackGoal : Goal
    {
        private readonly AbstractCubeMob _cube;
        private int _growTiredTimer;

        public CubeMobAttackGoal(AbstractCubeMob cube)
        {
            _cube = cube;
            SetFlags(Flag.Look);
        }

        public override bool CanUse()
        {
            var target = _cube.GetTarget();
            if (target is null || !_cube.CanAttack(target)) return false;
            return _cube.MoveControl is CubeMobMoveControl;
        }

        public override void Start()
        {
            _growTiredTimer = ReducedTickDelay(300);
            base.Start();
        }

        public override bool CanContinueToUse()
        {
            var target = _cube.GetTarget();
            if (target is null || !_cube.CanAttack(target)) return false;
            return --_growTiredTimer > 0;
        }

        public override bool RequiresUpdateEveryTick() => true;

        public override void Tick()
        {
            var target = _cube.GetTarget();
            if (target is not null) _cube.GetLookControl().SetLookAt(target, 10f, 10f);
            if (_cube.MoveControl is CubeMobMoveControl control)
                control.SetDirection(_cube.YRot, _cube.IsDealsDamage);
        }
    }
}
