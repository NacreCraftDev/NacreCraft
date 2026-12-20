using NacreCraft.Game.World.Entity;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//GolemSensor detects an iron golem among the nearby living entities and keeps the memory for 599 ticks
//Maps to vanilla net.minecraft.world.entity.ai.sensing.GolemSensor
public sealed class GolemSensor : Sensor<LivingEntity>
{
    private const int GolemScanRate = 200;
    private const int MemoryTimeToLive = 599;

    public GolemSensor() : base(GolemScanRate)
    {
    }

    public GolemSensor(int scanRate) : base(scanRate)
    {
    }

    protected override void DoTickTyped(ServerLevel level, LivingEntity body) => CheckForNearbyGolem(body);

    public override IReadOnlyCollection<MemoryModuleType> Requires()
        => new MemoryModuleType[] { MemoryModuleType.NearestLivingEntities, MemoryModuleType.GolemDetectedRecently };

    public static void CheckForNearbyGolem(LivingEntity body)
    {
        var memory = body.GetBrain().GetMemory(MemoryModuleType.NearestLivingEntities);
        if (!memory.IsPresent) return;
        var golemPresent = memory.Get().Any(entity =>
            entity.Type is { } type && type.Id.Namespace == "minecraft" && type.Id.Path == "iron_golem");
        if (golemPresent) GolemDetected(body);
    }

    public static void GolemDetected(LivingEntity body)
        => body.GetBrain().SetMemoryWithExpiry(MemoryModuleType.GolemDetectedRecently, true, MemoryTimeToLive);
}
