using NacreCraft.Game.Util;
using NacreCraft.Game.World.Entity;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//IsInWaterSensor records whether the body is in water, maps to vanilla net.minecraft.world.entity.ai.sensing.IsInWaterSensor
public class IsInWaterSensor : Sensor<LivingEntity>
{
    public override IReadOnlyCollection<MemoryModuleType> Requires() => new MemoryModuleType[] { MemoryModuleType.IsInWater };

    protected override void DoTickTyped(ServerLevel level, LivingEntity body)
    {
        if (body.IsInWater) body.GetBrain().SetMemory(MemoryModuleType.IsInWater, Unit.Instance);
        else body.GetBrain().EraseMemory(MemoryModuleType.IsInWater);
    }
}
