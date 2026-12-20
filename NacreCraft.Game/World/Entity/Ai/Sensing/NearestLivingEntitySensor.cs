using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Storage;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//NearestLivingEntitySensor gathers nearby living entities sorted by distance and prepares their visibility view
//Maps to vanilla net.minecraft.world.entity.ai.sensing.NearestLivingEntitySensor
public class NearestLivingEntitySensor<T> : Sensor<T> where T : LivingEntity
{
    public override IReadOnlyCollection<MemoryModuleType> Requires()
        => new MemoryModuleType[] { MemoryModuleType.NearestLivingEntities, MemoryModuleType.NearestVisibleLivingEntities };

    protected override void DoTickTyped(ServerLevel level, T body)
    {
        var followRange = body.GetAttributeValue(EntityAttributes.FollowRange);
        var box = body.BoundingBox.Inflate(followRange, followRange, followRange);
        var living = level.GetEntitiesOfClass<LivingEntity>(box,
                entity => !ReferenceEquals(entity, body) && entity.IsAlive())
            .OrderBy(entity => body.Pos.DistanceToSqr(entity.Pos))
            .ToList();
        var brain = body.GetBrain();
        brain.SetMemory(MemoryModuleType.NearestLivingEntities, living);
        brain.SetMemory(MemoryModuleType.NearestVisibleLivingEntities,
            new NearestVisibleLivingEntities(level, body, living));
    }
}
