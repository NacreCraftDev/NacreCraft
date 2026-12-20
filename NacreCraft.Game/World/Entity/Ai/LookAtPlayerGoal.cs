using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai;

//LookAtPlayerGoal makes a mob look at a nearby player or living entity, maps to vanilla net.minecraft.world.entity.ai.goal.LookAtPlayerGoal
//The vanilla targeting conditions are reduced to a nearest-entity scan
public class LookAtPlayerGoal : Goal
{
    public const float DefaultProbability = 0.02f;

    protected readonly Mob Mob;
    protected NacreCraft.Registry.Entity? LookAt;
    protected readonly float LookDistance;
    private int _lookTime;
    protected readonly float Probability;
    private readonly bool _onlyHorizontal;
    private readonly Type _lookAtType;

    public LookAtPlayerGoal(Mob mob, Type lookAtType, float lookDistance)
        : this(mob, lookAtType, lookDistance, DefaultProbability)
    {
    }

    public LookAtPlayerGoal(Mob mob, Type lookAtType, float lookDistance, float probability)
        : this(mob, lookAtType, lookDistance, probability, false)
    {
    }

    public LookAtPlayerGoal(Mob mob, Type lookAtType, float lookDistance, float probability, bool onlyHorizontal)
    {
        Mob = mob;
        _lookAtType = lookAtType;
        LookDistance = lookDistance;
        Probability = probability;
        _onlyHorizontal = onlyHorizontal;
        SetFlags(Flag.Look);
    }

    public override bool CanUse()
    {
        if (Mob.GetRandom().NextFloat() >= Probability) return false;
        LookAt = FindNearest();
        return LookAt is not null;
    }

    private NacreCraft.Registry.Entity? FindNearest()
    {
        if (Mob.Level is not ServerLevel level) return null;
        var candidates = level.GetEntitiesOfClass<LivingEntity>(Mob.BoundingBox.Inflate(LookDistance, 3.0, LookDistance),
            entity => !ReferenceEquals(entity, Mob) && _lookAtType.IsInstanceOfType(entity)
                      && !(_lookAtType == typeof(Player) && entity.IsPassenger));
        NacreCraft.Registry.Entity? nearest = null;
        var closest = double.MaxValue;
        foreach (var candidate in candidates)
        {
            if (candidate.IsRemoved) continue;
            var distance = Mob.Pos.DistanceToSqr(candidate.Pos);
            if (distance >= closest) continue;
            closest = distance;
            nearest = candidate;
        }
        return nearest;
    }

    public override bool CanContinueToUse()
    {
        if (LookAt is null || LookAt.IsRemoved || _lookTime <= 0) return false;
        if (LookAt is LivingEntity living && living.IsDeadOrDying) return false;
        return Mob.Pos.DistanceToSqr(LookAt.Pos) <= LookDistance * LookDistance;
    }

    public override void Start() => _lookTime = AdjustedTickDelay(40 + Mob.GetRandom().NextInt(40));

    public override void Stop() => LookAt = null;

    public override void Tick()
    {
        if (LookAt is null) return;
        var targetY = _onlyHorizontal ? Mob.Pos.Y + Mob.EyeHeight : LookAt.Pos.Y + LookAt.EyeHeight;
        Mob.GetLookControl().SetLookAt(LookAt.Pos.X, targetY, LookAt.Pos.Z);
        _lookTime--;
    }
}
