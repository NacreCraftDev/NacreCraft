using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//StopAttackingIfTargetInvalid clears the ATTACK_TARGET memory when the target is no longer valid
//Maps to vanilla net.minecraft.world.entity.ai.behavior.StopAttackingIfTargetInvalid
public static class StopAttackingIfTargetInvalid
{
    private const int TimeoutToGetWithinAttackRange = 200;

    public delegate bool StopAttackCondition(ServerLevel level, LivingEntity target);

    public delegate void TargetErasedCallback(ServerLevel level, Mob body, LivingEntity target);

    public static BehaviorControl Create() => Create((_, _) => false, (_, _, _) => { }, true);

    public static BehaviorControl Create(StopAttackCondition stopAttackingWhen)
        => Create(stopAttackingWhen, (_, _, _) => { }, true);

    public static BehaviorControl Create(StopAttackCondition stopAttackingWhen, TargetErasedCallback onTargetErased,
        bool canGrowTiredOfTryingToReachTarget)
        => new StopAttackingTrigger(stopAttackingWhen, onTargetErased, canGrowTiredOfTryingToReachTarget);

    private sealed class StopAttackingTrigger(
        StopAttackCondition stopAttackingWhen,
        TargetErasedCallback onTargetErased,
        bool canGrowTiredOfTryingToReachTarget) : OneShot
    {
        public override IReadOnlyCollection<MemoryModuleType> GetRequiredMemories()
            => new MemoryModuleType[] { MemoryModuleType.AttackTarget, MemoryModuleType.CantReachWalkTargetSince };

        public override bool Trigger(ServerLevel level, LivingEntity body, long timestamp)
        {
            if (body is not Mob mob) return false;
            var brain = mob.GetBrain();
            var targetMemory = brain.GetMemory(MemoryModuleType.AttackTarget);
            if (!targetMemory.IsPresent) return false;
            var target = targetMemory.Get();
            var tiredOfTryingToReach = false;
            if (canGrowTiredOfTryingToReachTarget)
            {
                var cantReach = brain.GetMemory(MemoryModuleType.CantReachWalkTargetSince);
                tiredOfTryingToReach = cantReach.IsPresent && level.GameTime - cantReach.Get() > TimeoutToGetWithinAttackRange;
            }
            if (!mob.CanAttack(target) || tiredOfTryingToReach || !target.IsAlive()
                || !ReferenceEquals(target.Level, mob.Level) || stopAttackingWhen(level, target))
            {
                onTargetErased(level, mob, target);
                brain.EraseMemory(MemoryModuleType.AttackTarget);
            }
            return true;
        }
    }
}
