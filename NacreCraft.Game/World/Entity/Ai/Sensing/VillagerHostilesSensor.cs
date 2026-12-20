using NacreCraft.Game.World.Entity;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//VillagerHostilesSensor finds the nearest visible hostile within its type-specific acceptable distance
//Maps to vanilla net.minecraft.world.entity.ai.sensing.VillagerHostilesSensor
public sealed class VillagerHostilesSensor : NearestVisibleLivingEntitySensor
{
    private static readonly Dictionary<string, float> AcceptableDistanceFromHostiles = new(StringComparer.Ordinal)
    {
        ["drowned"] = 8.0f,
        ["evoker"] = 12.0f,
        ["husk"] = 8.0f,
        ["illusioner"] = 12.0f,
        ["pillager"] = 15.0f,
        ["ravager"] = 12.0f,
        ["vex"] = 8.0f,
        ["vindicator"] = 10.0f,
        ["zoglin"] = 10.0f,
        ["zombie"] = 8.0f,
        ["zombie_villager"] = 8.0f,
    };

    protected override bool IsMatchingEntity(ServerLevel level, LivingEntity body, LivingEntity mob)
        => IsHostile(mob) && IsClose(body, mob);

    private static bool IsClose(LivingEntity body, LivingEntity mob)
    {
        var distThreshold = AcceptableDistanceFromHostiles[TypePath(mob)!];
        return mob.Pos.DistanceToSqr(body.Pos) <= distThreshold * distThreshold;
    }

    protected override NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<LivingEntity> GetMemoryToSet() => MemoryModuleType.NearestHostile;

    private static bool IsHostile(LivingEntity entity)
    {
        var path = TypePath(entity);
        return path is not null && AcceptableDistanceFromHostiles.ContainsKey(path);
    }

    private static string? TypePath(LivingEntity entity)
        => entity.Type is { } type && type.Id.Namespace == "minecraft" ? type.Id.Path : null;
}
