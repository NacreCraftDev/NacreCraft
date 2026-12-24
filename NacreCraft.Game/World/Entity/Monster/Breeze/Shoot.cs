using NacreCraft.Game.Server;
using NacreCraft.Game.Util;
using NacreCraft.Game.World.Level;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;
using MemoryStatus = NacreCraft.Game.World.Entity.Ai.Memory.MemoryStatus;

namespace NacreCraft.Game.World.Entity.Monster;

//Shoot the breeze's wind-charge shot, maps to vanilla net.minecraft.world.entity.monster.breeze.Shoot
public sealed class Shoot : Ai.Behavior.Behavior<Breeze>
{
    private const int AttackRangeMaxSqrt = 256;
    private const int UncertaintyBase = 5;
    private const int UncertaintyMultiplier = 4;
    private const float ProjectileMovementScale = 0.7f;
    private const int ShootInitialDelayTicks = 15;
    private const int ShootRecoverDelayTicks = 4;
    private const int ShootCooldownTicks = 10;

    public Shoot() : base(new Dictionary<MemoryModuleType, MemoryStatus>
    {
        [MemoryModuleType.AttackTarget] = MemoryStatus.ValuePresent,
        [MemoryModuleType.BreezeShootCooldown] = MemoryStatus.ValueAbsent,
        [MemoryModuleType.BreezeShootCharging] = MemoryStatus.ValueAbsent,
        [MemoryModuleType.BreezeShootRecovering] = MemoryStatus.ValueAbsent,
        [MemoryModuleType.BreezeShoot] = MemoryStatus.ValuePresent,
        [MemoryModuleType.WalkTarget] = MemoryStatus.ValueAbsent,
        [MemoryModuleType.BreezeJumpTarget] = MemoryStatus.ValueAbsent,
    }, ShootInitialDelayTicks + 1 + ShootRecoverDelayTicks)
    {
    }

    protected override bool CheckExtraStartConditionsTyped(ServerLevel level, Breeze breeze)
    {
        if (breeze.GetPose() != Pose.Standing) return false;
        var target = breeze.GetBrain().GetMemory(MemoryModuleType.AttackTarget);
        if (!target.IsPresent) return false;
        var withinRange = IsTargetWithinRange(breeze, target.Get());
        if (!withinRange) breeze.GetBrain().EraseMemory(MemoryModuleType.BreezeShoot);
        return withinRange;
    }

    protected override bool CanStillUseTyped(ServerLevel level, Breeze breeze, long timestamp)
    {
        var brain = breeze.GetBrain();
        return brain.HasMemoryValue(MemoryModuleType.AttackTarget) && brain.HasMemoryValue(MemoryModuleType.BreezeShoot);
    }

    protected override void StartTyped(ServerLevel level, Breeze breeze, long timestamp)
    {
        var brain = breeze.GetBrain();
        if (brain.GetMemory(MemoryModuleType.AttackTarget).IsPresent) breeze.SetPose(Pose.Shooting);
        brain.SetMemoryWithExpiry(MemoryModuleType.BreezeShootCharging, Unit.Instance, ShootInitialDelayTicks);
        breeze.PlaySound(SoundEvents.BreezeInhale, 1.0f, 1.0f);
    }

    protected override void StopTyped(ServerLevel level, Breeze breeze, long timestamp)
    {
        if (breeze.GetPose() == Pose.Shooting) breeze.SetPose(Pose.Standing);
        var brain = breeze.GetBrain();
        brain.SetMemoryWithExpiry(MemoryModuleType.BreezeShootCooldown, Unit.Instance, ShootCooldownTicks);
        brain.EraseMemory(MemoryModuleType.BreezeShoot);
    }

    protected override void TickTyped(ServerLevel level, Breeze breeze, long timestamp)
    {
        var brain = breeze.GetBrain();
        var targetMemory = brain.GetMemory(MemoryModuleType.AttackTarget);
        if (!targetMemory.IsPresent) return;
        var target = targetMemory.Get();
        breeze.GetLookControl().SetLookAt(target.Pos);
        if (brain.HasMemoryValue(MemoryModuleType.BreezeShootCharging)
            || brain.HasMemoryValue(MemoryModuleType.BreezeShootRecovering))
            return;
        brain.SetMemoryWithExpiry(MemoryModuleType.BreezeShootRecovering, Unit.Instance, ShootRecoverDelayTicks);
        var xd = target.Pos.X - breeze.Pos.X;
        var yd = target.Pos.Y + (target.IsPassenger ? 0.8 : 0.3) * target.Height - breeze.GetFiringYPosition();
        var zd = target.Pos.Z - breeze.Pos.Z;
        var charge = new BreezeWindCharge(breeze, level);
        var difficultyId = Difficulty.ByName(level.DifficultyName)?.Id ?? Difficulty.Normal.Id;
        charge.Shoot(xd, yd, zd, ProjectileMovementScale, UncertaintyBase - difficultyId * UncertaintyMultiplier);
        level.AddEntity(charge);
        breeze.PlaySound(SoundEvents.BreezeShoot, 1.5f, 1.0f);
    }

    private static bool IsTargetWithinRange(Breeze body, LivingEntity target)
        => body.Pos.DistanceToSqr(target.Pos) < AttackRangeMaxSqrt;
}
