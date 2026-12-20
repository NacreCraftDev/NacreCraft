using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Primitives;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//StrollToPoiList walks to one remembered secondary POI, maps to vanilla net.minecraft.world.entity.ai.behavior.StrollToPoiList
public static class StrollToPoiList
{
    public static BehaviorControl Create(NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<List<GlobalPos>> memory,
        float speedModifier, int closeEnoughDistance, int maxDistance,
        NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<GlobalPos>? primaryMemory = null)
        => new StrollToListTrigger(memory, speedModifier, closeEnoughDistance, maxDistance, primaryMemory);

    private sealed class StrollToListTrigger(
        NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<List<GlobalPos>> memory, float speedModifier,
        int closeEnoughDistance, int maxDistance,
        NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<GlobalPos>? primaryMemory) : OneShot
    {
        public override bool Trigger(ServerLevel level, LivingEntity body, long timestamp)
        {
            var value = body.GetBrain().GetMemory(memory);
            if (!value.IsPresent || value.Get().Count == 0) return false;
            var candidates = value.Get()
                .Where(pos => body.BlockPosition().AsVec3i().DistSqr(pos.Pos.AsVec3i()) <= maxDistance * maxDistance)
                .ToList();
            if (candidates.Count == 0) return false;
            var target = candidates[body.GetRandom().NextInt(candidates.Count)].Pos;
            body.GetBrain().SetMemory(MemoryModuleType.WalkTarget, new WalkTarget(target, speedModifier, closeEnoughDistance));
            return true;
        }
    }
}
