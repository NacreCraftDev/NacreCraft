using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//WardenEntitySensor extends the living entity scan with the nearest attackable target, preferring players
//Maps to vanilla net.minecraft.world.entity.ai.sensing.WardenEntitySensor; Warden species logic itself is P5
public sealed class WardenEntitySensor : NearestLivingEntitySensor<LivingEntity>
{
    public override IReadOnlyCollection<MemoryModuleType> Requires()
        => base.Requires().Append(MemoryModuleType.NearestAttackable).ToArray();

    protected override void DoTickTyped(ServerLevel level, LivingEntity body)
    {
        base.DoTickTyped(level, body);
        var brain = body.GetBrain();
        var living = brain.GetMemory(MemoryModuleType.NearestLivingEntities);
        if (!living.IsPresent)
        {
            brain.EraseMemory(MemoryModuleType.NearestAttackable);
            return;
        }

        var candidates = living.Get().Where(entity => IsEntityAttackable(level, body, entity)).ToList();
        var closest = candidates.FirstOrDefault(IsPlayer) ?? candidates.FirstOrDefault();
        if (closest is not null) brain.SetMemory(MemoryModuleType.NearestAttackable, closest);
        else brain.EraseMemory(MemoryModuleType.NearestAttackable);
    }

    private static bool IsPlayer(LivingEntity entity)
        => entity.Type is { } type && type.Id.Namespace == "minecraft" && type.Id.Path == "player";
}
