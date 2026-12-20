using NacreCraft.Game.World.Entity;
using NacreCraft.Registry;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//NearestBedSensor finds the closest home POI for a baby villager, maps to vanilla net.minecraft.world.entity.ai.sensing.NearestBedSensor
public sealed class NearestBedSensor : Sensor<Mob>
{
    private const int ScanRate = 20;
    private const int SearchRadius = 48;

    public NearestBedSensor() : base(ScanRate)
    {
    }

    public override IReadOnlyCollection<MemoryModuleType> Requires() => new MemoryModuleType[] { MemoryModuleType.NearestBed };

    protected override void DoTickTyped(ServerLevel level, Mob body)
    {
        if (!body.IsBaby) return;
        var brain = body.GetBrain();
        var poiManager = level.PoiManagerOrNull;
        if (poiManager is null)
        {
            brain.EraseMemory(MemoryModuleType.NearestBed);
            return;
        }

        var bed = poiManager.FindClosest(type => type.Id == PoiTypes.HOME.Identifier, body.BlockPosition(), SearchRadius);
        if (bed is null) brain.EraseMemory(MemoryModuleType.NearestBed);
        else brain.SetMemory(MemoryModuleType.NearestBed, bed.Pos);
    }
}
