using NacreCraft.Storage;
using AnimalEntity = NacreCraft.Game.World.Entity.Animal.Animal;

namespace NacreCraft.Game.World.Entity.Ai;

//FollowParentGoal makes a baby follow the nearest adult of its kind, maps to vanilla net.minecraft.world.entity.ai.goal.FollowParentGoal
public class FollowParentGoal : Goal
{
    public const int HorizontalScanRange = 8;
    public const int VerticalScanRange = 4;
    public const int DontFollowIfCloserThan = 3;

    private readonly AnimalEntity _animal;
    private AnimalEntity? _parent;
    private readonly double _speedModifier;
    private int _timeToRecalcPath;

    public FollowParentGoal(AnimalEntity animal, double speedModifier)
    {
        _animal = animal;
        _speedModifier = speedModifier;
    }

    public override bool CanUse()
    {
        if (_animal.GetAge() >= 0) return false;
        if (_animal.Level is not ServerLevel level) return false;
        var candidates = level.GetEntitiesOfClass<AnimalEntity>(_animal.BoundingBox.Inflate(
            HorizontalScanRange, VerticalScanRange, HorizontalScanRange));
        AnimalEntity? closest = null;
        var closestDistance = double.MaxValue;
        foreach (var candidate in candidates)
        {
            if (ReferenceEquals(candidate, _animal) || candidate.GetType() != _animal.GetType()) continue;
            if (candidate.GetAge() < 0) continue;
            var distance = _animal.Pos.DistanceToSqr(candidate.Pos);
            if (distance > closestDistance) continue;
            closestDistance = distance;
            closest = candidate;
        }
        if (closest is null || closestDistance < 9.0) return false;
        _parent = closest;
        return true;
    }

    public override bool CanContinueToUse()
    {
        if (_animal.GetAge() >= 0 || _parent is null || _parent.IsRemoved) return false;
        var distance = _animal.Pos.DistanceToSqr(_parent.Pos);
        return distance >= 9.0 && distance <= 256.0;
    }

    public override void Start() => _timeToRecalcPath = 0;

    public override void Stop() => _parent = null;

    public override void Tick()
    {
        if (_parent is null) return;
        if (--_timeToRecalcPath > 0) return;
        _timeToRecalcPath = AdjustedTickDelay(10);
        _animal.GetNavigation().MoveTo(_parent, _speedModifier);
    }
}
