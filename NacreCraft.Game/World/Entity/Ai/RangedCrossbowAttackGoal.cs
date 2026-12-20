using NacreCraft.Game.World.Entity.Monster;

namespace NacreCraft.Game.World.Entity.Ai;

//RangedCrossbowAttackGoal charges a crossbow and fires at a target, maps to vanilla net.minecraft.world.entity.ai.goal.RangedCrossbowAttackGoal
//Charge time and movement are simplified to a fixed 25-tick charge and straight chase; multishot ammo selection is not wired
public sealed class RangedCrossbowAttackGoal : Goal
{
    private readonly Mob _mob;
    private readonly double _speedModifier;
    private readonly float _attackRadiusSqr;
    private bool _charging;
    private int _chargeTicks;
    private int _attackCooldown;

    public RangedCrossbowAttackGoal(Mob mob, double speedModifier, float attackRadius)
    {
        _mob = mob;
        _speedModifier = speedModifier;
        _attackRadiusSqr = attackRadius * attackRadius;
        SetFlags(Flag.Move | Flag.Look);
    }

    public override bool CanUse()
    {
        var target = _mob.GetTarget();
        return target is not null && target.IsAlive();
    }

    public override bool CanContinueToUse() => CanUse();

    public override bool RequiresUpdateEveryTick() => true;

    public override void Start()
    {
        _charging = false;
        _chargeTicks = 0;
        _attackCooldown = 0;
    }

    public override void Stop()
    {
        if (_mob is CrossbowAttackMob crossbow) crossbow.SetChargingCrossbow(false);
        _charging = false;
    }

    public override void Tick()
    {
        var target = _mob.GetTarget();
        if (target is null || !target.IsAlive()) return;
        _mob.LookControl.SetLookAt(target);
        var distanceSqr = _mob.Pos.DistanceToSqr(target.Pos);
        var hasLineOfSight = _mob.HasLineOfSight(target);
        if (distanceSqr > _attackRadiusSqr || !hasLineOfSight)
        {
            if (!_charging) _mob.GetNavigation().MoveTo(target, _speedModifier);
            return;
        }
        if (_attackCooldown > 0) _attackCooldown--;
        if (_mob is not CrossbowAttackMob handler) return;
        if (_charging)
        {
            _chargeTicks--;
            if (_chargeTicks > 0) return;
            _charging = false;
            handler.PerformCrossbowAttack(_mob, 1.0f);
            _attackCooldown = 30;
            return;
        }
        if (_attackCooldown > 0) return;
        _charging = true;
        _chargeTicks = 25;
        handler.SetChargingCrossbow(true);
    }
}
