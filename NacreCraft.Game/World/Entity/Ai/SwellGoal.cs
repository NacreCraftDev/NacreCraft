using NacreCraft.Game.World.Entity.Monster;

namespace NacreCraft.Game.World.Entity.Ai;

//SwellGoal makes a creeper swell while its target stays close, maps to vanilla net.minecraft.world.entity.ai.goal.SwellGoal
public class SwellGoal : Goal
{
    private readonly Creeper _creeper;
    private LivingEntity? _target;

    public SwellGoal(Creeper creeper)
    {
        _creeper = creeper;
        SetFlags(Flag.Move);
    }

    public override bool CanUse()
    {
        var target = _creeper.GetTarget();
        return _creeper.GetSwellDir() > 0
               || target is not null && !target.IsDeadOrDying && _creeper.Pos.DistanceToSqr(target.Pos) < 9.0;
    }

    public override void Start()
    {
        _creeper.GetNavigation().Stop();
        _target = _creeper.GetTarget();
    }

    public override void Stop() => _target = null;

    public override bool RequiresUpdateEveryTick() => true;

    public override void Tick()
    {
        if (_target is null || _target.IsDeadOrDying)
        {
            _creeper.SetSwellDir(-1);
            return;
        }
        _creeper.SetSwellDir(_creeper.Pos.DistanceToSqr(_target.Pos) > 49.0 ? -1 : 1);
    }
}
