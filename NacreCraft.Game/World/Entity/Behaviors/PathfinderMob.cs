using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Primitives;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity;

//PathfinderMob a mob that walks with a path navigator, maps to vanilla net.minecraft.world.entity.PathfinderMob
//The walk target value defaults to flat; species override it for land random position weighting
public abstract class PathfinderMob : Mob
{
    protected const float DefaultWalkTargetValue = 0f;

    protected PathfinderMob(NacreCraft.Registry.EntityType<object> type) : base(type)
    {
    }

    //GetWalkTargetValue the desirability of standing on a block, maps to vanilla getWalkTargetValue
    public virtual float GetWalkTargetValue(BlockPos pos) => DefaultWalkTargetValue;

    public virtual float GetWalkTargetValue(BlockPos pos, ServerLevel level) => DefaultWalkTargetValue;

    //CheckSpawnRules whether the spawn position is acceptable, maps to vanilla checkSpawnRules
    public override bool CheckSpawnRules(ServerLevel level, EntitySpawnReason spawnReason)
        => GetWalkTargetValue(BlockPosition()) >= 0f;

    //IsPathFinding whether a path is being followed, maps to vanilla isPathFinding
    public bool IsPathFinding() => Level is ServerLevel && !GetNavigation().IsDone();

    //IsPanicking whether the brain panic memory is set or a PanicGoal is running, maps to vanilla isPanicking
    public bool IsPanicking()
    {
        var brain = GetBrainOrNull();
        if (brain is not null && brain.HasMemoryValue(MemoryModuleType.IsPanicking)) return true;
        foreach (var wrapped in GoalSelector.GetAvailableGoals())
            if (wrapped.IsRunning && wrapped.Goal is PanicGoal)
                return true;
        return false;
    }

    //ShouldStayCloseToLeashHolder whether leash following pulls the mob toward its holder
    protected virtual bool ShouldStayCloseToLeashHolder() => true;

    //FollowLeashSpeed the speed used while following a leash holder
    protected virtual double FollowLeashSpeed() => 1.0;
}
