using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Primitives;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//StrollAroundPoi picks a random point near a remembered POI and walks there
//Maps to vanilla net.minecraft.world.entity.ai.behavior.StrollAroundPoi
public static class StrollAroundPoi
{
    public static BehaviorControl Create(NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<GlobalPos> memory,
        float speedModifier, int maxDistance) => new StrollAroundTrigger(memory, speedModifier, maxDistance);

    private sealed class StrollAroundTrigger(NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<GlobalPos> memory,
        float speedModifier, int maxDistance) : OneShot
    {
        public override bool Trigger(ServerLevel level, LivingEntity body, long timestamp)
        {
            var value = body.GetBrain().GetMemory(memory);
            if (!value.IsPresent) return false;
            var center = value.Get().Pos;
            var dx = body.GetRandom().NextInt(maxDistance * 2 + 1) - maxDistance;
            var dz = body.GetRandom().NextInt(maxDistance * 2 + 1) - maxDistance;
            var target = center.Offset(dx, 0, dz);
            body.GetBrain().SetMemory(MemoryModuleType.WalkTarget, new WalkTarget(target, speedModifier, 0));
            return true;
        }
    }
}
