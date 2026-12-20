using NacreCraft.Game.World.Entity.Monster;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai;

//RangedBowAttackGoal keeps distance and fires ranged attacks on an interval, maps to vanilla net.minecraft.world.entity.ai.goal.RangedBowAttackGoal
//Bow charging/using-item state is not ported; the goal fires directly from the ranged attack interface
public class RangedBowAttackGoal : Goal
{
    private readonly Mob _mob;
    private readonly double _speedModifier;
    private int _attackIntervalMin;
    private readonly float _attackRadiusSqr;
    private int _seeTime;
    private bool _strafingClockwise;
    private bool _strafingBackwards;
    private int _attackTime = -1;
    private int _strafingTime = -1;

    public RangedBowAttackGoal(Mob mob, double speedModifier, int attackIntervalMin, float attackRadius)
    {
        _mob = mob;
        _speedModifier = speedModifier;
        _attackIntervalMin = attackIntervalMin;
        _attackRadiusSqr = attackRadius * attackRadius;
        SetFlags(Flag.Move | Flag.Look);
    }

    public void SetMinAttackInterval(int ticks) => _attackIntervalMin = ticks;

    public override bool CanUse() => _mob.GetTarget() is not null;

    public override bool CanContinueToUse() => CanUse() || !_mob.GetNavigation().IsDone();

    public override void Start() => _mob.SetAggressive(true);

    public override void Stop()
    {
        _mob.SetAggressive(false);
        _seeTime = 0;
        _attackTime = -1;
    }

    public override bool RequiresUpdateEveryTick() => true;

    public override void Tick()
    {
        var target = _mob.GetTarget();
        if (target is null) return;
        var distanceSqr = _mob.Pos.DistanceToSqr(target.Pos);
        //Sensing is not ported; treat the target as visible when in range
        var hasLineOfSight = distanceSqr <= _attackRadiusSqr;
        _seeTime = hasLineOfSight ? _seeTime + 1 : _seeTime - 1;
        if (distanceSqr > _attackRadiusSqr || _seeTime < 20)
        {
            _mob.GetNavigation().MoveTo(target, _speedModifier);
            _strafingTime = -1;
        }
        else
        {
            _mob.GetNavigation().Stop();
            _strafingTime++;
        }
        if (_strafingTime >= 20)
        {
            if (_mob.GetRandom().NextFloat() < 0.3) _strafingClockwise = !_strafingClockwise;
            if (_mob.GetRandom().NextFloat() < 0.3) _strafingBackwards = !_strafingBackwards;
            _strafingTime = 0;
        }
        if (_strafingTime > -1)
        {
            if (distanceSqr > _attackRadiusSqr * 0.75f) _strafingBackwards = false;
            else if (distanceSqr < _attackRadiusSqr * 0.25f) _strafingBackwards = true;
            _mob.GetMoveControl().Strafe(_strafingBackwards ? -0.5f : 0.5f, _strafingClockwise ? 0.5f : -0.5f);
            _mob.GetLookControl().SetLookAt(target, 30f, 30f);
        }
        else
        {
            _mob.GetLookControl().SetLookAt(target, 30f, 30f);
        }
        _attackTime--;
        if (_attackTime > 0 || _seeTime < -60) return;
        if (_mob is RangedAttackMob ranged) ranged.PerformRangedAttack(target, 1.0f);
        _attackTime = _attackIntervalMin;
    }
}
