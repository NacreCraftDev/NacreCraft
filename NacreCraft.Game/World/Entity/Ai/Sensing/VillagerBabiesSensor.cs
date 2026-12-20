using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//VillagerBabiesSensor collects visible baby villagers, maps to vanilla net.minecraft.world.entity.ai.sensing.VillagerBabiesSensor
public sealed class VillagerBabiesSensor : Sensor<LivingEntity>
{
    public override IReadOnlyCollection<MemoryModuleType> Requires() => new MemoryModuleType[] { MemoryModuleType.VisibleVillagerBabies };

    protected override void DoTickTyped(ServerLevel level, LivingEntity body)
    {
        var visible = body.GetBrain().GetMemory(MemoryModuleType.NearestVisibleLivingEntities);
        var babies = visible.IsPresent
            ? visible.Get().FindAll(IsVillagerBaby).ToList()
            : new List<LivingEntity>();
        body.GetBrain().SetMemory(MemoryModuleType.VisibleVillagerBabies, babies);
    }

    private static bool IsVillagerBaby(LivingEntity entity)
        => entity.IsBaby && entity.Type is { } type && type.Id.Namespace == "minecraft" && type.Id.Path == "villager";
}
