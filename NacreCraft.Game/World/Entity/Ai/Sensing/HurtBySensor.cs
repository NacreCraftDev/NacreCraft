using NacreCraft.Game.World.Entity;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//HurtBySensor mirrors the last damage source and its living attacker into memory
//Maps to vanilla net.minecraft.world.entity.ai.sensing.HurtBySensor
public class HurtBySensor : Sensor<LivingEntity>
{
    public override IReadOnlyCollection<MemoryModuleType> Requires()
        => new MemoryModuleType[] { MemoryModuleType.HurtBy, MemoryModuleType.HurtByEntity };

    protected override void DoTickTyped(ServerLevel level, LivingEntity body)
    {
        var brain = body.GetBrain();
        var damageSource = body.LastDamageSource;
        if (damageSource is not null)
        {
            brain.SetMemory(MemoryModuleType.HurtBy, damageSource);
            if (damageSource.CausingEntity is LivingEntity attacker)
                brain.SetMemory(MemoryModuleType.HurtByEntity, attacker);
        }
        else
        {
            brain.EraseMemory(MemoryModuleType.HurtBy);
        }

        var hurtBy = brain.GetMemory(MemoryModuleType.HurtByEntity);
        if (hurtBy.IsPresent)
        {
            var entity = hurtBy.Get();
            if (!entity.IsAlive() || !ReferenceEquals(entity.Level, level))
                brain.EraseMemory(MemoryModuleType.HurtByEntity);
        }
    }
}
