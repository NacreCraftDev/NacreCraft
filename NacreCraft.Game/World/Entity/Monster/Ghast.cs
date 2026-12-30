using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Level;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster;

//Ghast a floating hostile mob that charges and shoots large fireballs, maps to vanilla net.minecraft.world.entity.monster.Ghast
public class Ghast : Mob, Enemy
{
    private static readonly EntityDataAccessor<bool> DataCharging = new(16, EntityDataSerializers.BooleanId);
    private const int DefaultExplosionPower = 1;
    private int _explosionPower = DefaultExplosionPower;
    private int _chargeTime = -1;
    private int _attackCooldown;

    public Ghast(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataCharging, false);
    }

    public bool IsCharging() => SyncedData.Get(DataCharging);

    public void SetCharging(bool charging) => SyncedData.Set(DataCharging, charging);

    public int GetExplosionPower() => _explosionPower;

    public void SetExplosionPower(int power) => _explosionPower = Math.Clamp(power, 0, 255);

    protected override void RegisterGoals()
    {
        TargetSelector.AddGoal(1, new NearestAttackableTargetGoal(this, typeof(Player), true));
    }

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level) return;
        var target = GetTarget() ?? MonsterSupport.FindNearestPlayer(this, level, 100.0);
        if (target is not null && !ReferenceEquals(target, GetTarget())) SetTarget(target);
        target = GetTarget();
        if (target is null)
        {
            SetCharging(false);
            _chargeTime = -1;
            MonsterSupport.HoverToward(this, null, 0.0);
            return;
        }
        if (_attackCooldown > 0) _attackCooldown--;
        if (IsCharging())
        {
            _chargeTime--;
            if (_chargeTime == 10) level.LevelEvent(1015, BlockPosition(), 0);
            if (_chargeTime <= 0)
            {
                ShootFireball(level, target);
                SetCharging(false);
                _attackCooldown = 40;
            }
        }
        else if (_attackCooldown <= 0 && Pos.DistanceToSqr(target.Pos) < 100.0 * 100.0
                 && MonsterSupport.HasLineOfSight(this, target))
        {
            SetCharging(true);
            _chargeTime = 20;
        }
        LookControl.SetLookAt(target);
        var distance = Pos.DistanceToSqr(target.Pos);
        if (distance > 25.0) MonsterSupport.HoverToward(this, target, 0.05);
        else MonsterSupport.HoverToward(this, null, 0.0);
    }

    private void ShootFireball(ServerLevel level, LivingEntity target)
    {
        var direction = new Vec3(target.Pos.X - Pos.X, target.Pos.Y + target.Height * 0.5 - Pos.Y,
            target.Pos.Z - Pos.Z);
        var length = direction.Length();
        if (length < 1.0E-4) return;
        direction = new Vec3(direction.X / length, direction.Y / length, direction.Z / length);
        var fireball = new LargeFireball(EntityTypes.FIREBALL, this, direction, _explosionPower) { Level = level };
        level.AddEntity(fireball);
        level.LevelEvent(1016, BlockPosition(), 0);
    }

    public override SoundEvent? GetAmbientSound() => SoundEvents.GhastAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.GhastHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.GhastDeath;

    public override float GetSoundVolume() => 5.0f;

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutByte("ExplosionPower", (byte)_explosionPower);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        _explosionPower = tag.GetByteOr("ExplosionPower", (byte)DefaultExplosionPower);
    }
}
