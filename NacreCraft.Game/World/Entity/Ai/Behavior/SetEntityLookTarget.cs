using NacreCraft.Game.World.Entity;
using NacreCraft.Registry;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//SetEntityLookTarget makes the mob look at the closest visible entity of the requested type
//Maps to vanilla net.minecraft.world.entity.ai.behavior.SetEntityLookTarget
public static class SetEntityLookTarget
{
    public static BehaviorControl Create(EntityType<object> type, float maxDistance)
        => new SetLookTargetTrigger(type, maxDistance);

    private sealed class SetLookTargetTrigger(EntityType<object> type, float maxDistance) : OneShot
    {
        public override bool Trigger(ServerLevel level, LivingEntity body, long timestamp)
        {
            var visible = body.GetBrain().GetMemory(MemoryModuleType.NearestVisibleLivingEntities);
            if (!visible.IsPresent) return false;
            var found = visible.Get().FindClosest(entity =>
                ReferenceEquals(entity.Type, type) && body.Pos.DistanceToSqr(entity.Pos) <= maxDistance * maxDistance);
            if (!found.IsPresent) return false;
            body.GetBrain().SetMemory(MemoryModuleType.LookTarget, new EntityTracker(found.Get(), true));
            return true;
        }
    }
}
