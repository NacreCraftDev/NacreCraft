namespace NacreCraft.Game.World.Entity.Ai;

//FloatGoal keeps a mob afloat by jumping while in water or lava, maps to vanilla net.minecraft.world.entity.ai.goal.FloatGoal
//NC fluid checks are still stubs, so the goal stays dormant until the fluid layer reports water/lava
public class FloatGoal : Goal
{
    private readonly Mob _mob;

    public FloatGoal(Mob mob)
    {
        _mob = mob;
        SetFlags(Flag.Jump);
    }

    public override bool CanUse()
    {
        _mob.GetNavigation().SetCanFloat(true);
        return _mob.IsInWater || _mob.IsInLava;
    }

    public override bool RequiresUpdateEveryTick() => true;

    public override void Tick()
    {
        if (_mob.GetRandom().NextFloat() < 0.8f) _mob.GetJumpControl().Jump();
    }
}
