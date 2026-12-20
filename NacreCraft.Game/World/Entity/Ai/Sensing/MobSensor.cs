using NacreCraft.Game.World.Entity;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//MobSensor detects a matching nearby mob and stores a timed boolean memory, maps to vanilla net.minecraft.world.entity.ai.sensing.MobSensor
public class MobSensor<T> : Sensor<T> where T : LivingEntity
{
    private readonly Func<T, LivingEntity, bool> _mobTest;
    private readonly Func<T, bool> _readyTest;
    private readonly NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<bool> _toSet;
    private readonly int _memoryTimeToLive;

    public MobSensor(int scanRate, Func<T, LivingEntity, bool> mobTest, Func<T, bool> readyTest,
        NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<bool> toSet, int memoryTimeToLive) : base(scanRate)
    {
        _mobTest = mobTest;
        _readyTest = readyTest;
        _toSet = toSet;
        _memoryTimeToLive = memoryTimeToLive;
    }

    protected override void DoTickTyped(ServerLevel level, T body)
    {
        if (!_readyTest(body)) ClearMemory(body);
        else CheckForMobsNearby(body);
    }

    public override IReadOnlyCollection<MemoryModuleType> Requires() => new MemoryModuleType[] { MemoryModuleType.NearestLivingEntities };

    public void CheckForMobsNearby(T body)
    {
        var memory = body.GetBrain().GetMemory(MemoryModuleType.NearestLivingEntities);
        if (!memory.IsPresent) return;
        if (memory.Get().Any(entity => _mobTest(body, entity))) MobDetected(body);
    }

    public void MobDetected(T body)
        => body.GetBrain().SetMemoryWithExpiry(_toSet, true, _memoryTimeToLive);

    public void ClearMemory(T body) => body.GetBrain().EraseMemory(_toSet);
}
