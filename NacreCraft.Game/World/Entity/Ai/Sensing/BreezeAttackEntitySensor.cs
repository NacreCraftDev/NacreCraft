using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//BreezeAttackEntitySensor extends the living entity scan with the nearest attackable non-creative target
//Maps to vanilla net.minecraft.world.entity.ai.sensing.BreezeAttackEntitySensor; Breeze species logic itself is P5
public sealed class BreezeAttackEntitySensor : NearestLivingEntitySensor<LivingEntity>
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

        var target = living.Get()
            .Where(entity => entity is not Player player || (!player.IsSpectator() && player.GameMode != GameType.Creative.Id))
            .Where(entity => IsEntityAttackable(level, body, entity))
            .FirstOrDefault();
        if (target is not null) brain.SetMemory(MemoryModuleType.NearestAttackable, target);
        else brain.EraseMemory(MemoryModuleType.NearestAttackable);
    }
}
