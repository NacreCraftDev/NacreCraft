using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//NearestVisibleLivingEntitySensor base for sensors that pick one visible entity into a memory slot
//Maps to vanilla net.minecraft.world.entity.ai.sensing.NearestVisibleLivingEntitySensor
public abstract class NearestVisibleLivingEntitySensor : Sensor<LivingEntity>
{
    protected abstract bool IsMatchingEntity(ServerLevel level, LivingEntity body, LivingEntity mob);

    protected abstract NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<LivingEntity> GetMemoryToSet();

    public override IReadOnlyCollection<MemoryModuleType> Requires()
        => new MemoryModuleType[] { GetMemoryToSet(), MemoryModuleType.NearestVisibleLivingEntities };

    protected override void DoTickTyped(ServerLevel level, LivingEntity body)
    {
        var brain = body.GetBrain();
        brain.SetMemory(GetMemoryToSet(), GetNearestEntity(level, body));
    }

    private Optional<LivingEntity> GetNearestEntity(ServerLevel level, LivingEntity body)
    {
        var visible = GetVisibleEntities(body);
        if (!visible.IsPresent) return Optional<LivingEntity>.Empty();
        return visible.Get().FindClosest(entity => IsMatchingEntity(level, body, entity));
    }

    protected Optional<NearestVisibleLivingEntities> GetVisibleEntities(LivingEntity body)
        => body.GetBrain().GetMemory(MemoryModuleType.NearestVisibleLivingEntities);
}
