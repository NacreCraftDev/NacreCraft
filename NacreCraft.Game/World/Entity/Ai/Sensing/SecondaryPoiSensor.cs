using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;
using VillagerEntity = NacreCraft.Game.World.Entity.Npc.Villager.Villager;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//SecondaryPoiSensor scans the villager profession's secondary points of interest, maps to vanilla net.minecraft.world.entity.ai.sensing.SecondaryPoiSensor
public sealed class SecondaryPoiSensor : Sensor<VillagerEntity>
{
    private const int ScanRate = 40;

    public SecondaryPoiSensor() : base(ScanRate)
    {
    }

    public override IReadOnlyCollection<MemoryModuleType> Requires()
        => new MemoryModuleType[] { MemoryModuleType.SecondaryJobSite };

    protected override void DoTickTyped(ServerLevel level, VillagerEntity body)
    {
        var brain = body.GetBrain();
        var profession = body.GetVillagerData().Profession.Value;
        if (profession.SecondaryPoi.Count == 0)
        {
            brain.EraseMemory(MemoryModuleType.SecondaryJobSite);
            return;
        }

        var center = body.BlockPosition();
        var found = new List<GlobalPos>();
        for (var x = -4; x <= 4; x++)
        for (var y = -2; y <= 2; y++)
        for (var z = -4; z <= 4; z++)
        {
            var pos = center.Offset(x, y, z);
            if (level.GetBlockState(pos) is not { } state) continue;
            if (profession.SecondaryPoi.Contains(state.Owner))
                found.Add(GlobalPos.Of(level.Dimension, pos));
        }

        if (found.Count > 0) brain.SetMemory(MemoryModuleType.SecondaryJobSite, found);
        else brain.EraseMemory(MemoryModuleType.SecondaryJobSite);
    }
}
