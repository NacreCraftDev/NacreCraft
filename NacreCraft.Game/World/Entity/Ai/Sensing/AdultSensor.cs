using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//AdultSensor finds the nearest visible adult of the same entity type
//Maps to vanilla net.minecraft.world.entity.ai.sensing.AdultSensor
public class AdultSensor : Sensor<LivingEntity>
{
    public override IReadOnlyCollection<MemoryModuleType> Requires()
        => new MemoryModuleType[] { MemoryModuleType.NearestVisibleAdult, MemoryModuleType.NearestVisibleLivingEntities };

    protected override void DoTickTyped(ServerLevel level, LivingEntity body)
    {
        var visible = body.GetBrain().GetMemory(MemoryModuleType.NearestVisibleLivingEntities);
        if (visible.IsPresent) SetNearestVisibleAdult(body, visible.Get());
    }

    protected virtual void SetNearestVisibleAdult(LivingEntity body, NearestVisibleLivingEntities visibleLivingEntities)
    {
        var adult = visibleLivingEntities.FindClosest(entity =>
            ReferenceEquals(entity.Type, body.Type) && !entity.IsBaby);
        body.GetBrain().SetMemory(MemoryModuleType.NearestVisibleAdult, adult);
    }
}

//AdultSensorAnyType finds the nearest visible adult among followable friendly mobs
//Maps to vanilla net.minecraft.world.entity.ai.sensing.AdultSensorAnyType
public sealed class AdultSensorAnyType : AdultSensor
{
    //Vanilla tag entity_type/followable_friendly_mobs, checked by entity type id because NC does not bind entity type tags yet
    private static readonly HashSet<string> FollowableFriendlyMobs = new(StringComparer.Ordinal)
    {
        "armadillo", "bee", "camel", "cat", "chicken", "cow", "donkey", "fox", "goat", "happy_ghast", "horse",
        "skeleton_horse", "llama", "mule", "ocelot", "panda", "parrot", "pig", "polar_bear", "rabbit", "sheep",
        "sniffer", "strider", "villager", "wolf",
    };

    protected override void SetNearestVisibleAdult(LivingEntity body, NearestVisibleLivingEntities visibleLivingEntities)
    {
        var adult = visibleLivingEntities.FindClosest(entity =>
            entity.Type is { } type && type.Id.Namespace == "minecraft" && FollowableFriendlyMobs.Contains(type.Id.Path)
            && !entity.IsBaby);
        body.GetBrain().SetMemory(MemoryModuleType.NearestVisibleAdult, adult);
    }
}
