using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai.Targeting;

//TargetingConditions reusable target selection predicate, maps to vanilla net.minecraft.world.entity.ai.targeting.TargetingConditions
//Follows vanilla range, line-of-sight, invisibility and combat checks; team/visibility edge cases degrade only where NC has no backing data
public sealed class TargetingConditions
{
    public delegate bool Selector(LivingEntity target, ServerLevel level);

    public static readonly TargetingConditions Default = ForCombat();

    private const double MinVisibilityDistanceForInvisibleTarget = 2.0;

    private readonly bool _isCombat;
    private double _range = -1.0;
    private bool _checkLineOfSight = true;
    private bool _testInvisible = true;
    private Selector? _selector;

    private TargetingConditions(bool isCombat) => _isCombat = isCombat;

    public static TargetingConditions ForCombat() => new(true);

    public static TargetingConditions ForNonCombat() => new(false);

    public TargetingConditions Copy()
    {
        var clone = _isCombat ? ForCombat() : ForNonCombat();
        clone._range = _range;
        clone._checkLineOfSight = _checkLineOfSight;
        clone._testInvisible = _testInvisible;
        clone._selector = _selector;
        return clone;
    }

    public TargetingConditions Range(double range)
    {
        _range = range;
        return this;
    }

    public TargetingConditions IgnoreLineOfSight()
    {
        _checkLineOfSight = false;
        return this;
    }

    public TargetingConditions IgnoreInvisibilityTesting()
    {
        _testInvisible = false;
        return this;
    }

    public TargetingConditions WithSelector(Selector selector)
    {
        _selector = selector;
        return this;
    }

    public bool Test(ServerLevel level, LivingEntity? targeter, LivingEntity target)
    {
        if (ReferenceEquals(targeter, target) || !target.CanBeSeenByAnyone()) return false;
        if (_selector is not null && !_selector(target, level)) return false;
        if (targeter is null)
        {
            if (!_isCombat) return true;
            if (!target.CanBeSeenAsEnemy() || IsPeaceful(level)) return false;
            return true;
        }

        if (_isCombat && (!targeter.CanAttack(target) || targeter.IsAlliedTo(target))) return false;
        if (_range > 0.0)
        {
            var modifier = _testInvisible ? target.GetVisibilityPercent(targeter) : 1.0;
            var visibilityDistance = Math.Max(_range * modifier, MinVisibilityDistanceForInvisibleTarget);
            var distanceToSqr = targeter.Pos.DistanceToSqr(target.Pos);
            if (distanceToSqr > visibilityDistance * visibilityDistance) return false;
        }

        if (!_checkLineOfSight || targeter is not Mob mob) return true;
        return mob.GetSensing().HasLineOfSight(target);
    }

    private static bool IsPeaceful(ServerLevel level)
        => string.Equals(level.DifficultyName, Difficulty.Peaceful.Name, StringComparison.OrdinalIgnoreCase);
}
