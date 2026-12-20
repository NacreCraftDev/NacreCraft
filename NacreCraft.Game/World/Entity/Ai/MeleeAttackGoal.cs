using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai;

//MeleeAttackGoal walks up to its target and hits it on a cooldown, maps to vanilla net.minecraft.world.entity.ai.goal.MeleeAttackGoal
//Line-of-sight sensing is not available; reach and the attack cooldown drive the hits
public class MeleeAttackGoal : Goal
{
    private const long CooldownBetweenCanUseChecks = 20;
    private const int AttackInterval = 20;

    protected readonly PathfinderMob Mob;
    private readonly double _speedModifier;
    private readonly bool _followingTargetEvenIfNotSeen;
    private int _ticksUntilNextPathRecalculation;
    private int _ticksUntilNextAttack;
    private long _lastCanUseCheck;

    public MeleeAttackGoal(PathfinderMob mob, double speedModifier, bool followingTargetEvenIfNotSeen)
    {
        Mob = mob;
        _speedModifier = speedModifier;
        _followingTargetEvenIfNotSeen = followingTargetEvenIfNotSeen;
        SetFlags(Flag.Move | Flag.Look);
    }

    public override bool CanUse()
    {
        var time = Mob.Level is ServerLevel level ? level.GameTime : 0;
        if (time - _lastCanUseCheck < CooldownBetweenCanUseChecks && time != 0) return false;
        _lastCanUseCheck = time;
        var target = Mob.GetTarget();
        if (target is null || !Mob.CanAttack(target)) return false;
        return Mob.IsWithinMeleeAttackRange(target) || Mob.GetNavigation().CreatePath(target, 0) is not null;
    }

    public override bool CanContinueToUse()
    {
        var target = Mob.GetTarget();
        if (target is null || !Mob.CanAttack(target)) return false;
        return _followingTargetEvenIfNotSeen || !Mob.GetNavigation().IsDone();
    }

    public override void Start()
    {
        if (Mob.GetTarget() is { } target && !Mob.IsWithinMeleeAttackRange(target))
            Mob.GetNavigation().MoveTo(target, _speedModifier);
        Mob.SetAggressive(true);
        _ticksUntilNextPathRecalculation = 0;
        _ticksUntilNextAttack = 0;
    }

    public override void Stop()
    {
        var target = Mob.GetTarget();
        if (target is not Player player || !player.HasInfiniteMaterials())
            Mob.SetTarget(null);
        Mob.SetAggressive(false);
        Mob.GetNavigation().Stop();
    }

    public override bool RequiresUpdateEveryTick() => true;

    public override void Tick()
    {
        var target = Mob.GetTarget();
        if (target is null) return;
        Mob.GetLookControl().SetLookAt(target, 30f, 30f);
        _ticksUntilNextPathRecalculation = Math.Max(_ticksUntilNextPathRecalculation - 1, 0);
        if (_ticksUntilNextPathRecalculation <= 0 && !Mob.IsWithinMeleeAttackRange(target))
        {
            _ticksUntilNextPathRecalculation = 4 + Mob.GetRandom().NextInt(7);
            if (!Mob.GetNavigation().MoveTo(target, _speedModifier))
                _ticksUntilNextPathRecalculation += 15;
            _ticksUntilNextPathRecalculation = AdjustedTickDelay(_ticksUntilNextPathRecalculation);
        }
        _ticksUntilNextAttack = Math.Max(_ticksUntilNextAttack - 1, 0);
        CheckAndPerformAttack(target);
    }

    protected virtual void CheckAndPerformAttack(LivingEntity target)
    {
        if (!CanPerformAttack(target)) return;
        ResetAttackCooldown();
        if (Mob.Level is ServerLevel level) Mob.DoHurtTarget(level, target);
    }

    protected void ResetAttackCooldown() => _ticksUntilNextAttack = AdjustedTickDelay(AttackInterval);

    protected bool IsTimeToAttack() => _ticksUntilNextAttack <= 0;

    protected virtual bool CanPerformAttack(LivingEntity target)
        => IsTimeToAttack() && Mob.IsWithinMeleeAttackRange(target);

    protected int GetTicksUntilNextAttack() => _ticksUntilNextAttack;

    protected int GetAttackInterval() => AdjustedTickDelay(AttackInterval);
}
