using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//SetWalkTargetFromLookTarget converts a present LOOK_TARGET into a WALK_TARGET once
//Maps to vanilla net.minecraft.world.entity.ai.behavior.SetWalkTargetFromLookTarget
public static class SetWalkTargetFromLookTarget
{
    public static OneShot Create(float speedModifier, int closeEnoughDistance)
        => Create(static _ => true, _ => speedModifier, closeEnoughDistance);

    public static OneShot Create(Func<LivingEntity, bool> canSetWalkTargetPredicate,
        Func<LivingEntity, float> speedModifier, int closeEnoughDistance)
        => new SetWalkTargetTrigger(canSetWalkTargetPredicate, speedModifier, closeEnoughDistance);

    private sealed class SetWalkTargetTrigger(Func<LivingEntity, bool> canSetWalkTargetPredicate,
        Func<LivingEntity, float> speedModifier, int closeEnoughDistance) : OneShot
    {
        public override bool Trigger(ServerLevel level, LivingEntity body, long timestamp)
        {
            if (!canSetWalkTargetPredicate(body)) return false;
            var brain = body.GetBrain();
            if (brain.HasMemoryValue(MemoryModuleType.WalkTarget)) return false;
            var lookTarget = brain.GetMemory(MemoryModuleType.LookTarget);
            if (!lookTarget.IsPresent) return false;
            brain.SetMemory(MemoryModuleType.WalkTarget,
                new WalkTarget(lookTarget.Get(), speedModifier(body), closeEnoughDistance));
            return true;
        }
    }
}
