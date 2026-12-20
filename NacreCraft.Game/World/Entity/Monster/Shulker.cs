using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Level;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster;

//Shulker a shelled monster that shoots homing bullets and teleports when hurt, maps to vanilla net.minecraft.world.entity.monster.Shulker
//Attachment-face placement, shell opening animation and peek-based bullet aiming are simplified
public class Shulker : Monster
{
    private static readonly EntityDataAccessor<int> DataPeek = new(0, EntityDataSerializers.IntId);

    private int _attackCooldown;

    public Shulker(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataPeek, 0);
    }

    public int GetPeek() => SyncedData.Get(DataPeek);

    public void SetPeek(int peek) => SyncedData.Set(DataPeek, Math.Clamp(peek, 0, 1));

    //CanBeCollidedWith a closed or open shulker is solid while alive, maps to vanilla Shulker.canBeCollidedWith
    public override bool CanBeCollidedWith(NacreCraft.Registry.Entity? other) => IsAlive();

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(8, new LookAtPlayerGoal(this, typeof(Player), 8.0f));
        GoalSelector.AddGoal(8, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new NearestAttackableTargetGoal(this, typeof(Player), true));
    }

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level) return;
        if (_attackCooldown > 0) _attackCooldown--;
        var target = GetTarget() ?? MonsterSupport.FindNearestPlayer(this, level, 16.0);
        if (target is not null && !ReferenceEquals(target, GetTarget())) SetTarget(target);
        target = GetTarget();
        if (target is null || !target.IsAlive())
        {
            SetPeek(0);
            return;
        }
        SetPeek(1);
        LookControl.SetLookAt(target);
        if (_attackCooldown <= 0 && Pos.DistanceToSqr(target.Pos) < 16.0 * 16.0
            && MonsterSupport.HasLineOfSight(this, target))
        {
            _attackCooldown = 80;
            var bullet = new ShulkerBullet(EntityTypes.SHULKER_BULLET, this, target, Direction.Axis.X)
            {
                Level = level,
            };
            level.AddEntity(bullet);
            PlaySound(SoundEvents.ShulkerShoot, 1f, 1f);
        }
    }

    public override bool HurtServer(ServerLevel level, DamageSource source, float amount)
    {
        if (!base.HurtServer(level, source, amount)) return false;
        if (!IsDeadOrDying && Health < MaxHealth * 0.5f && GetRandom().NextInt(4) == 0)
        {
            PlaySound(SoundEvents.ShulkerTeleport, 1f, 1f);
            RandomTeleport(Pos.X + (GetRandom().NextInt(16) - 8), Pos.Y + (GetRandom().NextInt(16) - 8),
                Pos.Z + (GetRandom().NextInt(16) - 8), true);
        }
        return true;
    }

    public override SoundEvent? GetAmbientSound() => SoundEvents.ShulkerAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source)
        => GetPeek() > 0 ? SoundEvents.ShulkerHurt : SoundEvents.ShulkerHurtClosed;

    public override SoundEvent? GetDeathSound() => SoundEvents.ShulkerDeath;

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("Peek", GetPeek());
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetPeek(tag.GetIntOr("Peek", 0));
    }
}
