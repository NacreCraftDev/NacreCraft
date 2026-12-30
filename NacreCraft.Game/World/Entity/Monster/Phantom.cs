using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Level;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;

namespace NacreCraft.Game.World.Entity.Monster;

//Phantom a flying undead monster that swoops at players, maps to vanilla net.minecraft.world.entity.monster.Phantom
public class Phantom : Mob, Enemy
{
    public const float FLAP_DEGREES_PER_TICK = 7.448451f;
    public const int TICKS_PER_FLAP = 25;
    private static readonly EntityDataAccessor<int> DataSize = new(16, EntityDataSerializers.IntId);

    private BlockPos? _anchorPoint;
    private int _attackCooldown;
    private AttackPhase _attackPhase = AttackPhase.Circle;
    private int _nextSweepTick = 10;

    private enum AttackPhase
    {
        Circle,
        Swoop,
    }

    public Phantom(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataSize, 0);
    }

    public int GetPhantomSize() => SyncedData.Get(DataSize);

    public void SetPhantomSize(int size)
    {
        size = Math.Clamp(size, 0, 64);
        SyncedData.Set(DataSize, size);
        Attributes?.GetInstance(EntityAttributes.AttackDamage)?.SetBaseValue(6 + size);
    }

    public BlockPos? GetAnchorPoint() => _anchorPoint;

    public void SetAnchorPoint(BlockPos? anchor) => _anchorPoint = anchor;

    public override double Width => (Type?.Width ?? 0.9f) * (1.0 + 0.15 * GetPhantomSize());

    public override double Height => (Type?.Height ?? 0.5f) * (1.0 + 0.15 * GetPhantomSize());

    public override bool IsFlapping() => (TickCount + EntityId * 3) % TICKS_PER_FLAP == 0;

    public override bool IsIgnoringBlockTriggers => true;

    //FinalizeSpawn sets the phantom circling anchor above the spawn column, maps to vanilla Phantom.finalizeSpawn
    public override SpawnGroupData? FinalizeSpawn(ServerLevel level, EntitySpawnReason spawnReason,
        SpawnGroupData? groupData)
    {
        _anchorPoint = BlockPosition().Offset(0, 5, 0);
        SetPhantomSize(0);
        return base.FinalizeSpawn(level, spawnReason, groupData);
    }

    protected override void RegisterGoals()
    {
        TargetSelector.AddGoal(1, new NearestAttackableTargetGoal(this, typeof(Player), true));
    }

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level) return;
        if (_attackCooldown > 0) _attackCooldown--;
        var target = GetTarget() ?? MonsterSupport.FindNearestPlayer(this, level, 64.0);
        if (target is not null && !ReferenceEquals(target, GetTarget())) SetTarget(target);
        target = GetTarget();
        if (target is null || !target.IsAlive())
        {
            _attackPhase = AttackPhase.Circle;
            _nextSweepTick = 10;
            var anchor = _anchorPoint ??= BlockPosition().Offset(0, 5, 0);
            MoveTowardPoint(new Vec3(anchor.X + 0.5, anchor.Y + 2.0, anchor.Z + 0.5), 0.1);
            return;
        }
        if (_attackPhase == AttackPhase.Circle)
        {
            if (_nextSweepTick > 0) _nextSweepTick--;
            if (_nextSweepTick <= 0 && MonsterSupport.HasLineOfSight(this, target))
            {
                _attackPhase = AttackPhase.Swoop;
                _nextSweepTick = (8 + GetRandom().NextInt(4)) * 20;
                _anchorPoint = target.BlockPosition().Offset(0, 20 + GetRandom().NextInt(20), 0);
                PlaySound(SoundEvents.PhantomSwoop, 10.0f, 0.95f + GetRandom().NextFloat() * 0.1f);
            }
            var anchor = _anchorPoint ??= target.BlockPosition().Offset(0, 10 + GetRandom().NextInt(10), 0);
            MoveTowardPoint(new Vec3(anchor.X + 0.5, anchor.Y + 0.5, anchor.Z + 0.5), 0.2);
            return;
        }
        var targetCenter = new Vec3(target.Pos.X, target.Pos.Y + target.Height * 0.5, target.Pos.Z);
        if (BoundingBox.Inflate(0.2, 0.2, 0.2).Intersects(target.BoundingBox))
        {
            DoHurtTarget(level, target);
            level.LevelEvent(1039, BlockPosition(), 0);
            _attackPhase = AttackPhase.Circle;
            _nextSweepTick = 100;
            _anchorPoint = target.BlockPosition().Offset(0, 10 + GetRandom().NextInt(10), 0);
        }
        else if (HorizontalCollision)
        {
            _attackPhase = AttackPhase.Circle;
            _nextSweepTick = 100;
        }
        else
        {
            MoveTowardPoint(targetCenter, 0.6);
        }
    }

    private void MoveTowardPoint(Vec3 point, double speed)
    {
        var dx = point.X - Pos.X;
        var dy = point.Y - Pos.Y;
        var dz = point.Z - Pos.Z;
        var length = Math.Sqrt(dx * dx + dy * dy + dz * dz);
        if (length > 1.0E-4)
            SetDeltaMovement(new Vec3(dx / length * speed, dy / length * speed, dz / length * speed));
    }

    public override SoundEvent? GetAmbientSound() => SoundEvents.PhantomAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.PhantomHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.PhantomDeath;

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("Size", GetPhantomSize());
        if (_anchorPoint is { } anchor)
        {
            tag.PutInt("AnchorX", anchor.X);
            tag.PutInt("AnchorY", anchor.Y);
            tag.PutInt("AnchorZ", anchor.Z);
        }
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetPhantomSize(tag.GetIntOr("Size", 0));
        if (tag.Contains("AnchorX"))
            _anchorPoint = new BlockPos(tag.GetIntOr("AnchorX", 0), tag.GetIntOr("AnchorY", 0),
                tag.GetIntOr("AnchorZ", 0));
    }
}
