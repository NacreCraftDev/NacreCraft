using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Level;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster;

//Vex a small flying monster summoned by evokers that charges at targets and has a limited life, maps to vanilla net.minecraft.world.entity.monster.Vex
//Copy/move ownership and the sword equipment drop are not wired yet
public class Vex : Monster, OwnableEntity, TraceableEntity
{
    //Vanilla Vex packs its flags into BYTE metadata id 16; bit 0 is the charging state
    private const byte FlagCharging = 1;
    private static readonly EntityDataAccessor<byte> DataFlags = new(16, EntityDataSerializers.Byte);

    private LivingEntity? _owner;
    private BlockPos? _boundOrigin;
    private int _limitedLife = -1;

    public Vex(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataFlags, (byte)0);
    }

    public bool IsCharging() => (SyncedData.Get(DataFlags) & FlagCharging) != 0;

    public void SetIsCharging(bool charging)
    {
        var flags = SyncedData.Get(DataFlags);
        SyncedData.Set(DataFlags, charging ? (byte)(flags | FlagCharging) : (byte)(flags & ~FlagCharging));
    }

    public LivingEntity? GetOwner() => _owner;

    public void SetOwner(LivingEntity? owner) => _owner = owner;

    //OwnableEntity.Level exposes the owning server level, maps to vanilla OwnableEntity.level
    ServerLevel? OwnableEntity.Level => Level as ServerLevel;

    //OwnableEntity.GetOwnerReference wraps the owner entity as a reference
    EntityReference<LivingEntity>? OwnableEntity.GetOwnerReference() => EntityReference<LivingEntity>.Of(_owner);

    //TraceableEntity.GetOwner exposes the summoner through the shared entity relation interface
    NacreCraft.Registry.Entity? TraceableEntity.GetOwner() => _owner;

    public BlockPos? GetBoundOrigin() => _boundOrigin;

    public void SetBoundOrigin(BlockPos? boundOrigin) => _boundOrigin = boundOrigin;

    public void SetLimitedLife(int limitedLife) => _limitedLife = limitedLife;

    public int GetLimitedLife() => _limitedLife;

    public override bool IsFlapping() => TickCount % 4 == 0;

    protected override void RegisterGoals()
    {
        TargetSelector.AddGoal(1, new NearestAttackableTargetGoal(this, typeof(Player), true));
    }

    public override void Tick()
    {
        base.Tick();
        if (Level is not ServerLevel level) return;
        if (_limitedLife > 0)
        {
            _limitedLife--;
            if (_limitedLife == 0)
            {
                PlaySound(SoundEvents.VexDeath, 1f, 1f);
                HurtServer(level, DamageSources().Starve(), 1.0f);
            }
        }
    }

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level) return;
        var target = GetTarget() ?? MonsterSupport.FindNearestPlayer(this, level, 32.0);
        if (target is not null && !ReferenceEquals(target, GetTarget())) SetTarget(target);
        target = GetTarget();
        if (target is not null && target.IsAlive())
        {
            var distance = Pos.DistanceToSqr(target.Pos);
            SetIsCharging(distance < 4.0);
            if (distance < 4.0 && TickCount % 20 == 0)
            {
                DoHurtTarget(level, target);
                PlaySound(SoundEvents.VexCharge, 1f, 1f);
            }
            MonsterSupport.HoverToward(this, target, 0.4);
            LookControl.SetLookAt(target);
            return;
        }
        SetIsCharging(false);
        if (_boundOrigin is { } origin)
        {
            var dx = origin.X + 0.5 - Pos.X;
            var dy = origin.Y + 0.5 - Pos.Y;
            var dz = origin.Z + 0.5 - Pos.Z;
            var length = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (length > 1.0E-4)
                SetDeltaMovement(new Vec3(dx / length * 0.1, dy / length * 0.1, dz / length * 0.1));
        }
    }

    public override SoundEvent? GetAmbientSound() => SoundEvents.VexAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.VexHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.VexDeath;

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        if (_limitedLife >= 0) tag.PutInt("LifeTicks", _limitedLife);
        if (_boundOrigin is { } origin)
        {
            tag.PutInt("BoundX", origin.X);
            tag.PutInt("BoundY", origin.Y);
            tag.PutInt("BoundZ", origin.Z);
        }
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        if (tag.Contains("LifeTicks")) _limitedLife = tag.GetIntOr("LifeTicks", -1);
        if (tag.Contains("BoundX"))
            _boundOrigin = new BlockPos(tag.GetIntOr("BoundX", 0), tag.GetIntOr("BoundY", 0),
                tag.GetIntOr("BoundZ", 0));
    }
}
