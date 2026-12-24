using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.Util;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Pathfinder;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;
using MemoryStatus = NacreCraft.Game.World.Entity.Ai.Memory.MemoryStatus;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;

namespace NacreCraft.Game.World.Entity.Monster;

//LongJump the breeze's charge-and-leap attack, maps to vanilla net.minecraft.world.entity.monster.breeze.LongJump
public sealed class LongJump : Ai.Behavior.Behavior<Breeze>
{
    private const int RequiredAirBlocksAbove = 4;
    private const int JumpCooldownTicks = 10;
    private const int JumpCooldownWhenHurtTicks = 2;
    private const int InhalingDurationTicks = 10;
    private const float MaxJumpVelocityMultiplier = 0.058333334f;

    private static readonly int[] AllowedAngles = { 40, 55, 60, 75, 80 };

    public LongJump() : base(new Dictionary<MemoryModuleType, MemoryStatus>
    {
        [MemoryModuleType.AttackTarget] = MemoryStatus.ValuePresent,
        [MemoryModuleType.BreezeJumpCooldown] = MemoryStatus.ValueAbsent,
        [MemoryModuleType.BreezeJumpInhaling] = MemoryStatus.Registered,
        [MemoryModuleType.BreezeJumpTarget] = MemoryStatus.Registered,
        [MemoryModuleType.BreezeShoot] = MemoryStatus.ValueAbsent,
        [MemoryModuleType.WalkTarget] = MemoryStatus.ValueAbsent,
        [MemoryModuleType.BreezeLeavingWater] = MemoryStatus.Registered,
    }, 200)
    {
    }

    public static bool CanRun(ServerLevel level, Breeze breeze)
    {
        if (!breeze.OnGround && !breeze.IsInWater) return false;
        if (Ai.Behavior.Swim<Breeze>.ShouldSwim(breeze)) return false;
        var brain = breeze.GetBrain();
        if (brain.CheckMemory(MemoryModuleType.BreezeJumpTarget, MemoryStatus.ValuePresent)) return true;
        var targetMemory = brain.GetMemory(MemoryModuleType.AttackTarget);
        if (!targetMemory.IsPresent) return false;
        var attackTarget = targetMemory.Get();
        if (OutOfAggroRange(breeze, attackTarget))
        {
            brain.EraseMemory(MemoryModuleType.AttackTarget);
            return false;
        }
        if (TooCloseForJump(breeze, attackTarget)) return false;
        if (!CanJumpFromCurrentPosition(level, breeze)) return false;
        var targetPos = SnapToSurface(breeze, BreezeUtil.RandomPointBehindTarget(attackTarget, breeze.GetRandom()));
        if (targetPos is null) return false;
        var below = level.GetBlockState(targetPos.Value.Offset(0, -1, 0));
        if (IsBlockDangerous(breeze, below)) return false;
        if (!BreezeUtil.HasLineOfSight(breeze, Vec3.AtCenterOf(targetPos.Value))
            && !BreezeUtil.HasLineOfSight(breeze, Vec3.AtCenterOf(targetPos.Value.Offset(0, RequiredAirBlocksAbove, 0))))
            return false;
        brain.SetMemory(MemoryModuleType.BreezeJumpTarget, targetPos.Value);
        return true;
    }

    protected override bool CheckExtraStartConditionsTyped(ServerLevel level, Breeze breeze) => CanRun(level, breeze);

    protected override bool CanStillUseTyped(ServerLevel level, Breeze breeze, long timestamp)
        => breeze.GetPose() != Pose.Standing && !breeze.GetBrain().HasMemoryValue(MemoryModuleType.BreezeJumpCooldown);

    protected override void StartTyped(ServerLevel level, Breeze breeze, long timestamp)
    {
        var brain = breeze.GetBrain();
        if (brain.CheckMemory(MemoryModuleType.BreezeJumpInhaling, MemoryStatus.ValueAbsent))
            brain.SetMemoryWithExpiry(MemoryModuleType.BreezeJumpInhaling, Unit.Instance, InhalingDurationTicks);
        breeze.SetPose(Pose.Inhaling);
        breeze.PlaySound(SoundEvents.BreezeCharge, SoundSource.Hostile, 1.0f, 1.0f);
        var target = brain.GetMemory(MemoryModuleType.BreezeJumpTarget);
        if (target.IsPresent) breeze.GetLookControl().SetLookAt(Vec3.AtCenterOf(target.Get()));
    }

    protected override void TickTyped(ServerLevel level, Breeze breeze, long timestamp)
    {
        var brain = breeze.GetBrain();
        var inWater = breeze.IsInWater;
        if (!inWater && brain.CheckMemory(MemoryModuleType.BreezeLeavingWater, MemoryStatus.ValuePresent))
            brain.EraseMemory(MemoryModuleType.BreezeLeavingWater);
        if (IsFinishedInhaling(breeze))
        {
            var target = brain.GetMemory(MemoryModuleType.BreezeJumpTarget);
            var vector = target.IsPresent
                ? CalculateOptimalJumpVector(breeze, breeze.GetRandom(), Vec3.AtBottomCenterOf(target.Get()))
                : Optional<Vec3>.Empty();
            if (!vector.IsPresent)
            {
                breeze.SetPose(Pose.Standing);
                return;
            }
            if (inWater) brain.SetMemory(MemoryModuleType.BreezeLeavingWater, Unit.Instance);
            breeze.PlaySound(SoundEvents.BreezeJump, 1.0f, 1.0f);
            breeze.SetPose(Pose.LongJumping);
            breeze.SetDiscardFriction(true);
            breeze.Velocity = vector.Get();
        }
        else if (IsFinishedJumping(breeze))
        {
            breeze.PlaySound(SoundEvents.BreezeLand, 1.0f, 1.0f);
            breeze.SetPose(Pose.Standing);
            breeze.SetDiscardFriction(false);
            var wasHurt = brain.HasMemoryValue(MemoryModuleType.HurtBy);
            brain.SetMemoryWithExpiry(MemoryModuleType.BreezeJumpCooldown, Unit.Instance,
                wasHurt ? JumpCooldownWhenHurtTicks : JumpCooldownTicks);
            brain.SetMemoryWithExpiry(MemoryModuleType.BreezeShoot, Unit.Instance, 100);
        }
    }

    protected override void StopTyped(ServerLevel level, Breeze breeze, long timestamp)
    {
        var pose = breeze.GetPose();
        if (pose is Pose.LongJumping or Pose.Inhaling) breeze.SetPose(Pose.Standing);
        var brain = breeze.GetBrain();
        brain.EraseMemory(MemoryModuleType.BreezeJumpTarget);
        brain.EraseMemory(MemoryModuleType.BreezeJumpInhaling);
        brain.EraseMemory(MemoryModuleType.BreezeLeavingWater);
    }

    private static bool IsFinishedInhaling(Breeze breeze)
        => !breeze.GetBrain().HasMemoryValue(MemoryModuleType.BreezeJumpInhaling)
           && breeze.GetPose() == Pose.Inhaling;

    private static bool IsFinishedJumping(Breeze breeze)
    {
        var isJumping = breeze.GetPose() == Pose.LongJumping;
        var landedOnGround = breeze.OnGround;
        var landedInWater = breeze.IsInWater
            && breeze.GetBrain().CheckMemory(MemoryModuleType.BreezeLeavingWater, MemoryStatus.ValueAbsent);
        return isJumping && (landedOnGround || landedInWater);
    }

    private static BlockPos? SnapToSurface(LivingEntity entity, Vec3 target)
    {
        if (entity.Level is not ServerLevel level) return null;
        var down = ServerBlockRaycast.Clip(level, target, target.Add(0.0, -10.0, 0.0));
        if (down is { } downHit)
            return new BlockPos(Mth.Floor(downHit.Location.X), Mth.Floor(downHit.Location.Y),
                Mth.Floor(downHit.Location.Z)).Offset(0, 1, 0);
        var up = ServerBlockRaycast.Clip(level, target, target.Add(0.0, 10.0, 0.0));
        if (up is { } upHit)
            return new BlockPos(Mth.Floor(upHit.Location.X), Mth.Floor(upHit.Location.Y),
                Mth.Floor(upHit.Location.Z)).Offset(0, 1, 0);
        return null;
    }

    private static bool OutOfAggroRange(Breeze breeze, LivingEntity attackTarget)
    {
        var range = breeze.GetAttributeValue(EntityAttributes.FollowRange);
        return !attackTarget.Pos.CloserThan(breeze.Pos, range);
    }

    private static bool TooCloseForJump(Breeze breeze, LivingEntity attackTarget)
        => attackTarget.Pos.DistanceTo(breeze.Pos) - 4.0 <= 0.0;

    private static bool CanJumpFromCurrentPosition(ServerLevel level, Breeze breeze)
    {
        var currentPos = breeze.BlockPosition();
        if (level.GetBlockState(currentPos) is { } current && current.Owner.Id.Path == "honey_block") return false;
        for (var i = 1; i <= RequiredAirBlocksAbove; i++)
        {
            var offsetPos = currentPos.Offset(0, i, 0);
            if (level.GetBlockState(offsetPos) is not { } state) return false;
            if (state.IsAir || level.GetFluidState(offsetPos).IsWater) continue;
            return false;
        }
        return true;
    }

    private static bool IsBlockDangerous(Breeze breeze, BlockState? state)
    {
        if (state is not { } blockState) return false;
        if (!(breeze.Type?.FireImmune ?? false) && NodeEvaluator.IsBurningBlock(blockState)) return true;
        return blockState.Owner.Id.Path is "wither_rose" or "sweet_berry_bush" or "cactus" or "powder_snow";
    }

    private static Optional<Vec3> CalculateOptimalJumpVector(Breeze body, RandomSource random, Vec3 targetPos)
    {
        var allowedAngles = new List<int>(AllowedAngles);
        for (var i = allowedAngles.Count - 1; i > 0; i--)
        {
            var j = random.NextInt(i + 1);
            (allowedAngles[i], allowedAngles[j]) = (allowedAngles[j], allowedAngles[i]);
        }
        var maxJumpVelocity = MaxJumpVelocityMultiplier * (float)body.GetAttributeValue(EntityAttributes.FollowRange);
        foreach (var angle in allowedAngles)
        {
            var velocity = Ai.Behavior.LongJumpUtil.CalculateJumpVectorForAngle(body, targetPos, maxJumpVelocity, angle,
                false);
            if (!velocity.IsPresent) continue;
            var vector = velocity.Get();
            if (body.HasEffect(MobEffects.JUMP_BOOST))
            {
                var jumpEffectAmplifier = vector.Normalize().Y * body.GetJumpBoostPower();
                return Optional<Vec3>.Of(vector.Add(0.0, jumpEffectAmplifier, 0.0));
            }
            return velocity;
        }
        return Optional<Vec3>.Empty();
    }
}
