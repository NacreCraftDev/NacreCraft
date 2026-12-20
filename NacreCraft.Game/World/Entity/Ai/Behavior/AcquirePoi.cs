using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//AcquirePoi finds a matching point of interest and stores its global position
//Maps to the POI acquisition path of vanilla net.minecraft.world.entity.ai.behavior.AcquirePoi
public static class AcquirePoi
{
    public static BehaviorControl Create(Predicate<Holder<PoiType>> poiTypePredicate,
        NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<GlobalPos> memoryToSet, bool onlyIfAbsent,
        NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<GlobalPos>? potentialMemory = null)
        => new AcquirePoiTrigger(poiTypePredicate, memoryToSet, onlyIfAbsent, potentialMemory);

    private sealed class AcquirePoiTrigger(Predicate<Holder<PoiType>> poiTypePredicate,
        NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<GlobalPos> memoryToSet, bool onlyIfAbsent,
        NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<GlobalPos>? potentialMemory) : OneShot
    {
        public override bool Trigger(ServerLevel level, LivingEntity body, long timestamp)
        {
            var brain = body.GetBrain();
            if (onlyIfAbsent && brain.HasMemoryValue(memoryToSet)) return false;
            var manager = level.PoiManagerOrNull;
            if (manager is null) return false;
            var record = manager.FindClosest(type =>
                poiTypePredicate(BuiltInRegistries.POINT_OF_INTEREST_TYPE.WrapAsHolder(type)),
                body.BlockPosition(), 48);
            if (record is null) return false;
            var globalPos = GlobalPos.Of(level.Dimension, record.Pos);
            if (potentialMemory is not null && !brain.HasMemoryValue(potentialMemory))
                brain.SetMemory(potentialMemory, globalPos);
            brain.SetMemory(memoryToSet, globalPos);
            return true;
        }
    }
}
