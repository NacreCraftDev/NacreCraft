using NacreCraft.Primitives;

namespace NacreCraft.Game.World.Entity.Ai;

//LeapAtTargetGoal jumps toward the current target, maps to vanilla net.minecraft.world.entity.ai.goal.LeapAtTargetGoal
public class LeapAtTargetGoal : Goal
{
    private readonly Mob _mob;
    private readonly float _yd;
    private LivingEntity? _target;

    public LeapAtTargetGoal(Mob mob, float yd)
    {
        _mob = mob;
        _yd = yd;
        SetFlags(Flag.Jump | Flag.Move);
    }

    public override bool CanUse()
    {
        if (_mob.HasControllingPassenger()) return false;
        _target = _mob.GetTarget();
        if (_target is null) return false;
        var distanceSqr = _mob.Pos.DistanceToSqr(_target.Pos);
        return distanceSqr >= 4.0 && distanceSqr <= 16.0 && _mob.OnGround
               && _mob.GetRandom().NextInt(ReducedTickDelay(5)) == 0;
    }

    public override bool CanContinueToUse() => !_mob.OnGround;

    public override void Start()
    {
        if (_target is null) return;
        var delta = new Vec3(_target.Pos.X - _mob.Pos.X, 0.0, _target.Pos.Z - _mob.Pos.Z);
        if (delta.LengthSqr() > 1.0E-7)
            delta = delta.Normalize().Multiply(0.4).Add(_mob.Velocity.Multiply(0.2));
        _mob.Velocity = new Vec3(delta.X, _yd, delta.Z);
    }
}
