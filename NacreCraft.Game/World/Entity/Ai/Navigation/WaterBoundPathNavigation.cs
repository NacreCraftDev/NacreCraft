using NacreCraft.Game.World.Pathfinder;
using NacreCraft.Primitives;

namespace NacreCraft.Game.World.Entity.Ai.Navigation;

//WaterBoundPathNavigation navigation for fish and other fully aquatic mobs, maps to vanilla net.minecraft.world.entity.ai.navigation.WaterBoundPathNavigation
//Only water cells are pathable through SwimNodeEvaluator; the mobile position sits half a block above the entity origin like vanilla
public class WaterBoundPathNavigation : PathNavigation
{
    private readonly bool _allowBreaching;

    public WaterBoundPathNavigation(Mob mob, NacreCraft.Storage.ServerLevel level, bool allowBreaching = false)
        : base(mob, level)
    {
        _allowBreaching = allowBreaching;
    }

    protected override PathFinder CreatePathFinder(int maxVisitedNodes)
    {
        NodeEvaluator = new SwimNodeEvaluator(_allowBreaching);
        return new PathFinder(NodeEvaluator, maxVisitedNodes);
    }

    protected override bool CanUpdatePath() => Mob.IsInWater;

    protected override Vec3 GetTempMobPos() => new(Mob.Pos.X, Mob.Pos.Y + 0.5, Mob.Pos.Z);

    public override bool CanNavigateGround() => false;
}

//AmphibiousPathNavigation navigation for axolotls and frogs, maps to vanilla net.minecraft.world.entity.ai.navigation.AmphibiousPathNavigation
//Uses AmphibiousNodeEvaluator so both walking and water cells are pathable
public class AmphibiousPathNavigation : PathNavigation
{
    protected AmphibiousNodeEvaluator AuditEvaluator = null!;

    public AmphibiousPathNavigation(Mob mob, NacreCraft.Storage.ServerLevel level) : base(mob, level)
    {
    }

    protected override PathFinder CreatePathFinder(int maxVisitedNodes)
    {
        AuditEvaluator = CreateNodeEvaluator();
        NodeEvaluator = AuditEvaluator;
        return new PathFinder(NodeEvaluator, maxVisitedNodes);
    }

    protected virtual AmphibiousNodeEvaluator CreateNodeEvaluator() => new(true);

    protected override bool CanUpdatePath() => Mob.OnGround || Mob.IsInWater || Mob.IsPassenger;

    protected override Vec3 GetTempMobPos() => Mob.Pos;

    public override bool CanNavigateGround() => true;
}
