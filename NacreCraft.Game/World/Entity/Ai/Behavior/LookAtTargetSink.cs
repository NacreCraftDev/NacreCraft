using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;
using MemoryStatus = NacreCraft.Game.World.Entity.Ai.Memory.MemoryStatus;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//LookAtTargetSink makes the mob look at its LOOK_TARGET memory until it disappears or becomes invisible
//Maps to vanilla net.minecraft.world.entity.ai.behavior.LookAtTargetSink
public sealed class LookAtTargetSink : Behavior<Mob>
{
    public LookAtTargetSink(int minDuration, int maxDuration)
        : base(new Dictionary<MemoryModuleType, MemoryStatus>
        {
            [MemoryModuleType.LookTarget] = MemoryStatus.ValuePresent,
        }, minDuration, maxDuration)
    {
    }

    protected override bool CanStillUseTyped(ServerLevel level, Mob body, long timestamp)
    {
        var target = body.GetBrain().GetMemory(MemoryModuleType.LookTarget);
        return target.IsPresent && target.Get().IsVisibleBy(body);
    }

    protected override void StopTyped(ServerLevel level, Mob body, long timestamp)
        => body.GetBrain().EraseMemory(MemoryModuleType.LookTarget);

    protected override void TickTyped(ServerLevel level, Mob body, long timestamp)
    {
        var target = body.GetBrain().GetMemory(MemoryModuleType.LookTarget);
        if (target.IsPresent) body.GetLookControl().SetLookAt(target.Get().CurrentPosition());
    }
}
