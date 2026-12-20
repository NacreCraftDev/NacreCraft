using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Primitives;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//StrollToPoi walks to a remembered POI, maps to vanilla net.minecraft.world.entity.ai.behavior.StrollToPoi
public static class StrollToPoi
{
    public static BehaviorControl Create(NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<GlobalPos> memory,
        float speedModifier, int closeEnoughDistance, int maxDistance) => new StrollToPoiTrigger(memory, speedModifier,
        closeEnoughDistance, maxDistance);

    private sealed class StrollToPoiTrigger(NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<GlobalPos> memory,
        float speedModifier, int closeEnoughDistance, int maxDistance) : OneShot
    {
        public override bool Trigger(ServerLevel level, LivingEntity body, long timestamp)
        {
            var value = body.GetBrain().GetMemory(memory);
            if (!value.IsPresent) return false;
            var pos = value.Get().Pos;
            if (body.BlockPosition().AsVec3i().DistSqr(pos.AsVec3i()) > maxDistance * maxDistance) return false;
            body.GetBrain().SetMemory(MemoryModuleType.WalkTarget, new WalkTarget(pos, speedModifier, closeEnoughDistance));
            return true;
        }
    }
}
