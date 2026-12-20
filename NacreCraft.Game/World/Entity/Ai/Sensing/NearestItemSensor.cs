using NacreCraft.Game.World.Entity;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//NearestItemSensor finds the closest wanted item within 32 blocks and writes NEAREST_VISIBLE_WANTED_ITEM
//Maps to vanilla net.minecraft.world.entity.ai.sensing.NearestItemSensor
public sealed class NearestItemSensor : Sensor<Mob>
{
    private const double XZRange = 32.0;
    private const double YRange = 16.0;
    public const int MaxDistanceToWantedItem = 32;

    public override IReadOnlyCollection<MemoryModuleType> Requires() => new MemoryModuleType[] { MemoryModuleType.NearestVisibleWantedItem };

    protected override void DoTickTyped(ServerLevel level, Mob body)
    {
        var brain = body.GetBrain();
        var items = level.GetEntitiesOfClass<ItemEntity>(body.BoundingBox.Inflate(XZRange, YRange, XZRange))
            .OrderBy(item => body.Pos.DistanceToSqr(item.Pos))
            .Where(item => body.WantsToPickUp(level, item.Item))
            .Where(item => body.Pos.DistanceToSqr(item.Pos) < MaxDistanceToWantedItem * MaxDistanceToWantedItem)
            .Where(item => body.HasLineOfSight(item))
            .ToList();
        if (items.Count > 0) brain.SetMemory(MemoryModuleType.NearestVisibleWantedItem, items[0]);
        else brain.EraseMemory(MemoryModuleType.NearestVisibleWantedItem);
    }
}
