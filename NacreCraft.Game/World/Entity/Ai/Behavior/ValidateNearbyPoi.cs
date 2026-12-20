using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//ValidateNearbyPoi checks that a remembered POI still exists and matches the profession predicate
//Maps to vanilla net.minecraft.world.entity.ai.behavior.ValidateNearbyPoi
public static class ValidateNearbyPoi
{
    public static BehaviorControl Create(Predicate<Holder<PoiType>> poiTypePredicate,
        NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<GlobalPos> memory)
        => new ValidatePoiTrigger(poiTypePredicate, memory);

    private sealed class ValidatePoiTrigger(Predicate<Holder<PoiType>> poiTypePredicate,
        NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<GlobalPos> memory) : OneShot
    {
        public override bool Trigger(ServerLevel level, LivingEntity body, long timestamp)
        {
            var brain = body.GetBrain();
            var value = brain.GetMemory(memory);
            if (!value.IsPresent) return false;
            var manager = level.PoiManagerOrNull;
            if (manager is null)
            {
                brain.EraseMemory(memory);
                return false;
            }

            var type = manager.GetType(value.Get().Pos);
            if (type is null || !poiTypePredicate(BuiltInRegistries.POINT_OF_INTEREST_TYPE.WrapAsHolder(type)))
            {
                brain.EraseMemory(memory);
                return false;
            }
            return true;
        }
    }
}
