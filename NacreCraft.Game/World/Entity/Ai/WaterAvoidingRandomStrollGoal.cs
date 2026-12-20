using NacreCraft.Primitives;

namespace NacreCraft.Game.World.Entity.Ai;

//WaterAvoidingRandomStrollGoal strolls without choosing water targets, maps to vanilla net.minecraft.world.entity.ai.goal.WaterAvoidingRandomStrollGoal
//NC has no LandRandomPos water filtering yet, so both branches use the stable ground-destination scan
public class WaterAvoidingRandomStrollGoal : RandomStrollGoal
{
    public const float Probability = 0.001f;
    private readonly float _probability;

    public WaterAvoidingRandomStrollGoal(PathfinderMob mob, double speedModifier)
        : this(mob, speedModifier, Probability)
    {
    }

    public WaterAvoidingRandomStrollGoal(PathfinderMob mob, double speedModifier, float probability)
        : base(mob, speedModifier)
    {
        _probability = probability;
    }

    protected override Vec3? GetPosition()
    {
        //LandRandomPos and its water avoidance are not ported; the shared scan only picks stable destinations
        _ = _probability;
        return base.GetPosition();
    }
}
