using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Particle;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Entity.Animal.Squid;

//Squid a water creature that swims with tentacle animation, maps to vanilla net.minecraft.world.entity.animal.squid.Squid
//Ink particles, sounds and the fluid-based travel branch are degraded; movement uses the shared entity physics
public class Squid : AgeableWaterCreature
{
    public float XBodyRot;
    public float XBodyRotO;
    public float ZBodyRot;
    public float ZBodyRotO;
    public float TentacleMovement;
    public float OldTentacleMovement;
    public float TentacleAngle;
    public float OldTentacleAngle;
    private float _tentacleSpeed;
    private float _rotateSpeed;
    private Vec3 _movementVector = Vec3.Zero;

    private static readonly EntityDimensions BabyDimensions =
        EntityDimensions.Scalable(0.5f, 0.5f).WithEyeHeight(0.37f);

    public Squid(EntityType<object> type) : base(type)
    {
        _tentacleSpeed = 1f / (GetRandom().NextFloat() + 1f) * 0.2f;
    }

    public override bool IsInWater
        => Level is ServerLevel level && level.GetFluidState(BlockPosition()).IsWater;

    public override bool IsInLava
        => Level is ServerLevel level && level.GetFluidState(BlockPosition()).IsLava;

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(0, new SquidRandomMovementGoal(this));
        GoalSelector.AddGoal(1, new SquidFleeGoal(this));
    }

    public override double DefaultGravity => 0.08;

    public override AgeableMob? GetBreedOffspring(ServerLevel level, AgeableMob partner)
        => (AgeableMob?)EntityTypes.SQUID.Create(level);

    public override void Tick()
    {
        XBodyRotO = XBodyRot;
        ZBodyRotO = ZBodyRot;
        OldTentacleMovement = TentacleMovement;
        OldTentacleAngle = TentacleAngle;
        TentacleMovement += _tentacleSpeed;
        if (TentacleMovement > MathF.PI * 2f)
        {
            TentacleMovement -= MathF.PI * 2f;
            if (GetRandom().NextInt(10) == 0)
                _tentacleSpeed = 1f / (GetRandom().NextFloat() + 1f) * 0.2f;
        }

        if (IsInWater)
        {
            if (TentacleMovement < MathF.PI)
            {
                var tentacleScale = TentacleMovement / MathF.PI;
                TentacleAngle = MathF.Sin(tentacleScale * tentacleScale * MathF.PI) * MathF.PI * 0.25f;
                if (tentacleScale > 0.75f)
                {
                    Velocity = _movementVector;
                    _rotateSpeed = 1f;
                }
                else
                {
                    _rotateSpeed *= 0.8f;
                }
            }
            else
            {
                TentacleAngle = 0f;
                Velocity = Velocity.Multiply(0.9);
                _rotateSpeed *= 0.99f;
            }
            var movement = Velocity;
            var horizontal = Math.Sqrt(movement.X * movement.X + movement.Z * movement.Z);
            YRot += (-(float)(Mth.Atan2(movement.X, movement.Z) * (180.0 / Math.PI)) - YRot) * 0.1f;
            ZBodyRot += MathF.PI * _rotateSpeed * 1.5f;
            XBodyRot += (-(float)(Mth.Atan2(horizontal, movement.Y) * (180.0 / Math.PI)) - XBodyRot) * 0.1f;
        }
        else
        {
            TentacleAngle = MathF.Abs(MathF.Sin(TentacleMovement)) * MathF.PI * 0.25f;
            XBodyRot += (-90f - XBodyRot) * 0.02f;
        }

        base.Tick();
    }

    public override bool Hurt(float amount, DamageSource source)
    {
        if (!base.Hurt(amount, source) || GetLastHurtByMob() is null) return false;
        SpawnInk();
        return true;
    }

    //SpawnInk emits the squirt sound and ink particles, maps to vanilla spawnInk
    private void SpawnInk()
    {
        PlaySound(SoundEvents.SquidSquirt, 1f, 1f);
        if (Level is ServerLevel level)
            level.SendParticles(ParticleTypes.SquidInk, Pos.Add(0, -1, 0), 30);
    }

    public bool HasMovementVector() => _movementVector.LengthSqr() > 9.999999747378752E-6;

    public EntityDimensions GetDefaultDimensions(Pose pose)
        => IsBaby ? BabyDimensions : EntityDimensions.Scalable((float)Width, (float)Height);

    public override SoundEvent? GetAmbientSound() => SoundEvents.SquidAmbient;
    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => SoundEvents.SquidHurt;
    public override SoundEvent? GetDeathSound() => SoundEvents.SquidDeath;

    //SquidRandomMovementGoal wanders by picking a new random movement vector, maps to vanilla SquidRandomMovementGoal
    private sealed class SquidRandomMovementGoal : Goal
    {
        private readonly Squid _squid;

        public SquidRandomMovementGoal(Squid squid) => _squid = squid;

        public override bool CanUse() => true;

        public override void Tick()
        {
            if (_squid.GetNoActionTime() > 100)
            {
                _squid._movementVector = Vec3.Zero;
            }
            else if (_squid.GetRandom().NextInt(ReducedTickDelay(50)) == 0 || !_squid.IsInWater
                     || !_squid.HasMovementVector())
            {
                var angle = _squid.GetRandom().NextFloat() * MathF.PI * 2f;
                _squid._movementVector = new Vec3(
                    MathF.Cos(angle) * 0.2f,
                    -0.1f + _squid.GetRandom().NextFloat() * 0.2f,
                    MathF.Sin(angle) * 0.2f);
            }
        }
    }

    //SquidFleeGoal swims away from the last attacker, maps to vanilla SquidFleeGoal
    private sealed class SquidFleeGoal : Goal
    {
        private const float SquidFleeSpeed = 3.0f;
        private readonly Squid _squid;
        private int _fleeTicks;

        public SquidFleeGoal(Squid squid) => _squid = squid;

        public override bool CanUse()
            => _squid.IsInWater && _squid.GetLastHurtByMob() is { } attacker
               && _squid.Pos.DistanceToSqr(attacker.Pos) < 100.0;

        public override void Start() => _fleeTicks = 0;

        public override bool RequiresUpdateEveryTick() => true;

        public override void Tick()
        {
            _fleeTicks++;
            if (_squid.GetLastHurtByMob() is not { } attacker) return;
            var fleeTo = _squid.Pos.Subtract(attacker.Pos);
            var length = fleeTo.Length();
            if (length <= 0.0) return;
            fleeTo = fleeTo.Normalize();
            var avoidSpeed = length > 5.0 ? SquidFleeSpeed - (length - 5.0) / 5.0 : SquidFleeSpeed;
            if (avoidSpeed > 0.0) fleeTo = fleeTo.Multiply(avoidSpeed);
            _squid._movementVector = new Vec3(fleeTo.X / 20.0, fleeTo.Y / 20.0, fleeTo.Z / 20.0);
            if (_fleeTicks % 10 == 5 && _squid.Level is ServerLevel level)
                level.SendParticles(ParticleTypes.Bubble, _squid.Pos, 1);
        }
    }
}
