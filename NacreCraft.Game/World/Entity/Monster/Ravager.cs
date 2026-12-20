using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Entity.Raid;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Entity.Monster;

//Ravager a large illager beast that charges and roars, maps to vanilla net.minecraft.world.entity.monster.Ravager
//Mounting and the destroyed-block charge path are not wired yet
public class Ravager : Raider
{
    private int _attackCooldown;
    private int _roarCooldown;
    private int _attackTick;
    private int _stunnedTick;
    private int _roarTick;

    public Ravager(EntityType<object> type) : base(type)
    {
    }

    public override void ApplyRaidBuffs(ServerLevel level, int wave, bool isCaptain)
    {
    }

    public override SoundEvent GetCelebrateSound() => SoundEvents.RavagerCelebrate;

    public override bool CanBeLeader() => false;

    public int GetAttackTick() => _attackTick;

    public int GetStunnedTick() => _stunnedTick;

    public int GetRoarTick() => _roarTick;

    public void SetStunned(int ticks)
    {
        if (ticks <= 0) return;
        _stunnedTick = ticks;
        PlaySound(SoundEvents.RavagerStunned, 1.0f, 1.0f);
    }

    public override bool DoHurtTarget(ServerLevel level, LivingEntity target)
    {
        _attackTick = 10;
        BroadcastEntityEvent(4);
        PlaySound(SoundEvents.RavagerAttack, 1.0f, 1.0f);
        return base.DoHurtTarget(level, target);
    }

    //HasLineOfSight is blocked while stunned or roaring, maps to vanilla Ravager.hasLineOfSight
    public override bool HasLineOfSight(NacreCraft.Registry.Entity? other)
        => _stunnedTick <= 0 && _roarTick <= 0 && base.HasLineOfSight(other);

    //BlockedByItem stuns or knocks the ravager when a player blocks its melee hit, maps to vanilla Ravager.blockedByItem
    protected override void BlockedByItem(LivingEntity defender, DamageSource source, float damage)
    {
        if (_roarTick != 0) return;
        if (GetRandom().NextDouble() < 0.5)
        {
            SetStunned(40);
            BroadcastEntityEvent(39);
            var dx = Pos.X - defender.Pos.X;
            var dz = Pos.Z - defender.Pos.Z;
            var length = Math.Sqrt(dx * dx + dz * dz);
            if (length > 1.0E-4)
                defender.Push(new Vec3(dx / length * 0.5, 0.0, dz / length * 0.5));
        }
        else
        {
            var dx = defender.Pos.X - Pos.X;
            var dz = defender.Pos.Z - Pos.Z;
            var dd = Math.Max(dx * dx + dz * dz, 0.001);
            defender.SetDeltaMovement(new Vec3(Velocity.X + dx / dd * 4.0, 0.2, Velocity.Z + dz / dd * 4.0));
        }
    }

    protected override void RegisterGoals()
    {
        base.RegisterGoals();
        GoalSelector.AddGoal(0, new FloatGoal(this));
        GoalSelector.AddGoal(2, new MeleeAttackGoal(this, 1.0, false));
        GoalSelector.AddGoal(5, new WaterAvoidingRandomStrollGoal(this, 0.4));
        GoalSelector.AddGoal(6, new LookAtPlayerGoal(this, typeof(Player), 6.0f));
        GoalSelector.AddGoal(6, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new HurtByTargetGoal(this));
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(Player), true));
    }

    public override void Tick()
    {
        base.Tick();
        if (_attackCooldown > 0) _attackCooldown--;
        if (_roarCooldown > 0) _roarCooldown--;
        if (_attackTick > 0) _attackTick--;
        if (_stunnedTick > 0)
        {
            _stunnedTick--;
            if (_stunnedTick == 0 && Level is ServerLevel stunLevel)
            {
                PlaySound(SoundEvents.RavagerRoar, 1.0f, 1.0f);
                _roarTick = 20;
            }
        }
        if (_roarTick > 0)
        {
            _roarTick--;
            if (_roarTick == 10 && Level is ServerLevel roarLevel) Roar(roarLevel);
        }
    }

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level) return;
        if (level.GameRules?.GetBool(GameRules.MobGriefing) == true && HorizontalCollision)
        {
            var destroyed = false;
            var box = BoundingBox.Inflate(0.2, 0.2, 0.2);
            for (var x = Mth.Floor(box.Min.X); x <= Mth.Floor(box.Max.X); x++)
            for (var y = Mth.Floor(box.Min.Y); y <= Mth.Floor(box.Max.Y); y++)
            for (var z = Mth.Floor(box.Min.Z); z <= Mth.Floor(box.Max.Z); z++)
            {
                var blockPos = new BlockPos(x, y, z);
                if (level.GetBlockState(blockPos) is not { } blockState || !blockState.Is(BlockTags.Leaves)) continue;
                level.BlockUpdateSink?.DestroyBlock(blockPos, true,
                    NacreCraft.Storage.Updates.BlockUpdateFlags.UpdateLimitDefault);
                destroyed = true;
            }
            if (!destroyed && OnGround)
            {
                OnGround = false;
                SetDeltaMovement(new Vec3(Velocity.X, 0.42, Velocity.Z));
            }
        }
        if (_stunnedTick > 0 || _roarTick > 0) return;
        var target = GetTarget() ?? MonsterSupport.FindNearestPlayer(this, level, 32.0);
        if (target is not null && !ReferenceEquals(target, GetTarget())) SetTarget(target);
        target = GetTarget();
        if (target is null) return;
        LookControl.SetLookAt(target);
        var distance = Pos.DistanceToSqr(target.Pos);
        if (distance < 36.0 && _roarCooldown <= 0 && MonsterSupport.HasLineOfSight(this, target))
        {
            _roarCooldown = 100;
            PlaySound(SoundEvents.RavagerRoar, 1f, 1f);
            Roar(level);
        }
        if (distance < 6.0 && _attackCooldown <= 0)
        {
            _attackCooldown = 20;
            DoHurtTarget(level, target);
        }
    }

    //Roar damages and knocks back nearby living entities, maps to vanilla Ravager.roar
    private void Roar(ServerLevel level)
    {
        if (!IsAlive()) return;
        var griefing = level.GameRules?.GetBool(GameRules.MobGriefing) ?? true;
        foreach (var victim in level.GetEntitiesOfClass<LivingEntity>(BoundingBox.Inflate(4.0, 4.0, 4.0),
                     candidate => candidate != this && candidate.IsAlive()
                                  && (griefing || candidate is not NacreCraft.Game.World.Entity.Decoration.ArmorStand)))
        {
            if (victim is not NacreCraft.Game.World.Entity.Monster.Illager.AbstractIllager)
                victim.HurtServer(level, DamageSources().MobAttack(this), 6.0f);
            if (victim is Player) continue;
            var dx = victim.Pos.X - Pos.X;
            var dz = victim.Pos.Z - Pos.Z;
            var dd = Math.Max(dx * dx + dz * dz, 0.001);
            victim.SetDeltaMovement(new Vec3(Velocity.X + dx / dd * 4.0, 0.2, Velocity.Z + dz / dd * 4.0));
        }
        level.GameEvent(this, GameEvent.EntityAction, BlockPosition());
        BroadcastEntityEvent(69);
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("AttackTick", _attackTick);
        tag.PutInt("StunTick", _stunnedTick);
        tag.PutInt("RoarTick", _roarTick);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        _attackTick = tag.GetIntOr("AttackTick", 0);
        _stunnedTick = tag.GetIntOr("StunTick", 0);
        _roarTick = tag.GetIntOr("RoarTick", 0);
    }

    public override SoundEvent? GetAmbientSound() => SoundEvents.RavagerAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.RavagerHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.RavagerDeath;

    public override SoundEvent? GetStepSound() => SoundEvents.RavagerStep;
}
