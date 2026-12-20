using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Entity.Monster;

//EnderMan a teleporting neutral monster angered by being stared at, maps to vanilla net.minecraft.world.entity.monster.EnderMan
public class EnderMan : Monster, NeutralMob
{
    private long _persistentAngerEndTime = NeutralMob.NoAngerEndTime;
    private EntityReference<LivingEntity>? _persistentAngerTarget;
    private int _targetChangeTime;
    private BlockState? _carriedBlock;

    public EnderMan(EntityType<object> type) : base(type)
    {
    }

    ServerLevel NeutralMob.Level => Level as ServerLevel ?? throw new InvalidOperationException("EnderMan has no server level");

    public long GetPersistentAngerEndTime() => _persistentAngerEndTime;

    public void SetPersistentAngerEndTime(long endTime) => _persistentAngerEndTime = endTime;

    public EntityReference<LivingEntity>? GetPersistentAngerTarget() => _persistentAngerTarget;

    public void SetPersistentAngerTarget(EntityReference<LivingEntity>? persistentAngerTarget)
        => _persistentAngerTarget = persistentAngerTarget;

    public void StartPersistentAngerTimer()
    {
        var now = Level is ServerLevel level ? level.GameTime : 0;
        SetPersistentAngerEndTime(now + 400 + GetRandom().NextInt(400));
    }

    public override bool IsSensitiveToWater => true;

    public BlockState? GetCarriedBlock() => _carriedBlock;

    public void SetCarriedBlock(BlockState? state)
        => _carriedBlock = state is { IsAir: false } blockState ? blockState : null;

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(0, new FloatGoal(this));
        GoalSelector.AddGoal(2, new MeleeAttackGoal(this, 1.0, false));
        GoalSelector.AddGoal(7, new WaterAvoidingRandomStrollGoal(this, 1.0));
        GoalSelector.AddGoal(8, new LookAtPlayerGoal(this, typeof(Player), 8.0f));
        GoalSelector.AddGoal(8, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new HurtByTargetGoal(this));
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(Player), true));
    }

    public override void SetTarget(LivingEntity? target)
    {
        base.SetTarget(target);
        if (target is null)
        {
            _targetChangeTime = 0;
            return;
        }
        _targetChangeTime = TickCount;
    }

    public override void Tick()
    {
        base.Tick();
        if (Level is not ServerLevel level) return;
        if (GetTarget() is null && TickCount % 10 == 0)
        {
            foreach (var player in level.GetEntitiesOfClass<Player>(BoundingBox.Inflate(64.0, 16.0, 64.0),
                         candidate => !candidate.IsSpectator() && candidate.IsAlive()))
            {
                var view = player.GetViewVector(1f).Normalize();
                var to = new Vec3(Pos.X - player.Pos.X, Pos.Y + EyeHeight - (player.Pos.Y + player.EyeHeight),
                    Pos.Z - player.Pos.Z);
                if (to.LengthSqr() < 1.0E-4) continue;
                if (view.Dot(to.Normalize()) < 0.99) continue;
                SetTarget(player);
                PlaySound(SoundEvents.EndermanStare, 1.0f, 1.0f);
                StartPersistentAngerTimer();
                SetPersistentAngerTarget(EntityReference<LivingEntity>.Of(player));
                break;
            }
        }
    }

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level) return;
        //Daylight aggro reset: a target changed long ago and under open sky teleports the enderman away
        if (IsDay(level) && TickCount >= _targetChangeTime + 600 && level.CanSeeSky(BlockPosition())
            && GetRandom().NextFloat() * 30.0f < 1.0f)
        {
            SetTarget(null);
            TeleportRandomly(level);
        }
        if (level.GameRules?.GetBool(GameRules.MobGriefing) == false) return;
        if (_carriedBlock is null)
        {
            if (GetRandom().NextInt(20) == 0) TryTakeBlock(level);
        }
        else if (GetRandom().NextInt(2000) == 0)
        {
            TryPlaceBlock(level);
        }
    }

    private static bool IsDay(ServerLevel level)
    {
        var time = level.DayTime % 24000;
        return time >= 0 && time < 12000;
    }

    private void TryTakeBlock(ServerLevel level)
    {
        var random = GetRandom();
        var x = Mth.Floor(Pos.X - 2.0 + random.NextDouble() * 4.0);
        var y = Mth.Floor(Pos.Y + random.NextDouble() * 3.0);
        var z = Mth.Floor(Pos.Z - 2.0 + random.NextDouble() * 4.0);
        var pos = new BlockPos(x, y, z);
        if (level.GetBlockState(pos) is not { } state || !state.Is(BlockTags.EndermanHoldable)) return;
        var from = Pos.Add(0.0, EyeHeight, 0.0);
        var to = new Vec3(x + 0.5, y + 0.5, z + 0.5);
        if (level is PersistentServerLevel persistent
            && NacreCraft.Game.Server.ServerBlockRaycast.Clip(persistent, from, to) is not null) return;
        level.SetBlock(pos, Blocks.AIR.DefaultBlockState, 3);
        level.GameEvent(this, GameEvent.BlockDestroy, pos);
        SetCarriedBlock(state.Owner.DefaultBlockState);
    }

    private void TryPlaceBlock(ServerLevel level)
    {
        if (_carriedBlock is not { } carried) return;
        var random = GetRandom();
        var x = Mth.Floor(Pos.X - 1.0 + random.NextDouble() * 2.0);
        var y = Mth.Floor(Pos.Y + random.NextDouble() * 2.0);
        var z = Mth.Floor(Pos.Z - 1.0 + random.NextDouble() * 2.0);
        var pos = new BlockPos(x, y, z);
        if (level.GetBlockState(pos) is not { IsAir: true }) return;
        var below = pos.Offset(0, -1, 0);
        if (level.GetBlockState(below) is not { } belowState || belowState.IsAir) return;
        if (belowState.Owner.Id == Identifier.WithDefaultNamespace("bedrock")) return;
        if (belowState.Owner is not BlockBehaviour belowBehaviour
            || !belowBehaviour.IsCollisionShapeFullBlock(belowState, EmptyBlockGetter.Instance, below)) return;
        if (carried.Owner is not BlockBehaviour carriedBehaviour
            || !carriedBehaviour.CanSurvive(level, pos, carried)) return;
        var box = new AABB(x, y, z, x + 1, y + 1, z + 1);
        if (level.GetEntitiesOfClass<LivingEntity>(box,
                candidate => !ReferenceEquals(candidate, this) && candidate.IsAlive()).Count > 0) return;
        level.SetBlock(pos, carried, 3);
        level.GameEvent(this, GameEvent.BlockPlace, pos);
        SetCarriedBlock(null);
    }

    public override bool HurtServer(ServerLevel level, DamageSource source, float amount)
    {
        if (source.Is(DamageTypeTags.IS_PROJECTILE))
        {
            for (var attempt = 0; attempt < 64; attempt++)
                if (TeleportRandomly(level)) return true;
            return false;
        }
        if (!base.HurtServer(level, source, amount)) return false;
        if (source.CausingEntity is not LivingEntity && !IsDeadOrDying && GetRandom().NextInt(10) != 0)
            TeleportRandomly(level);
        return true;
    }

    private bool TeleportRandomly(ServerLevel level)
    {
        for (var attempt = 0; attempt < 4; attempt++)
        {
            var x = Pos.X + (GetRandom().NextInt(32) - 16);
            var y = Pos.Y + (GetRandom().NextInt(32) - 16);
            var z = Pos.Z + (GetRandom().NextInt(32) - 16);
            if (level.GetBlockState(new BlockPos(Mth.Floor(x), Mth.Floor(y), Mth.Floor(z))) is { IsAir: false })
                continue;
            PlaySound(SoundEvents.EndermanTeleport, 1f, 1f);
            if (RandomTeleport(x, y, z, true)) return true;
        }
        return false;
    }

    public override SoundEvent? GetAmbientSound() => SoundEvents.EndermanAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.EndermanHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.EndermanDeath;

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        if (_persistentAngerEndTime != NeutralMob.NoAngerEndTime)
            tag.PutLong(NeutralMob.TagAngerEndTime, _persistentAngerEndTime);
        _persistentAngerTarget?.Store(tag, NeutralMob.TagAngryAt);
        if (_carriedBlock is { } carried)
            tag.Store("carriedBlockState", BlockStateCodec.Instance, NbtOps.Instance, carried);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        _persistentAngerEndTime = tag.GetLongOr(NeutralMob.TagAngerEndTime, NeutralMob.NoAngerEndTime);
        _persistentAngerTarget = EntityReference<LivingEntity>.Read(tag, NeutralMob.TagAngryAt);
        var carried = tag.Read("carriedBlockState", BlockStateCodec.Instance, NbtOps.Instance);
        SetCarriedBlock(carried.IsPresent ? carried.Get() : null);
    }
}
