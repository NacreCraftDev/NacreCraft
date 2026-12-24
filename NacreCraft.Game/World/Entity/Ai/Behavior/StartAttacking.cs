using NacreCraft.Codec;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//StartAttacking picks a target through a finder and stores it in the ATTACK_TARGET memory
//Maps to vanilla net.minecraft.world.entity.ai.behavior.StartAttacking
public static class StartAttacking
{
    public delegate bool StartAttackingCondition(ServerLevel level, LivingEntity body);

    public delegate Optional<LivingEntity> TargetFinder(ServerLevel level, LivingEntity body);

    public static BehaviorControl Create<T>(Func<ServerLevel, T, Optional<LivingEntity>> targetFinder)
        where T : Mob
        => Create((_, _) => true, targetFinder);

    public static BehaviorControl Create<T>(Func<ServerLevel, T, bool> canAttackPredicate,
        Func<ServerLevel, T, Optional<LivingEntity>> targetFinder) where T : Mob
        => new StartAttackingTrigger<T>(canAttackPredicate, targetFinder);

    private sealed class StartAttackingTrigger<T>(
        Func<ServerLevel, T, bool> canAttackPredicate,
        Func<ServerLevel, T, Optional<LivingEntity>> targetFinder) : OneShot where T : Mob
    {
        public override IReadOnlyCollection<MemoryModuleType> GetRequiredMemories()
            => new MemoryModuleType[] { MemoryModuleType.AttackTarget, MemoryModuleType.CantReachWalkTargetSince };

        public override bool Trigger(ServerLevel level, LivingEntity body, long timestamp)
        {
            if (body is not T mob) return false;
            if (!canAttackPredicate(level, mob)) return false;
            var target = targetFinder(level, mob);
            if (!target.IsPresent) return false;
            var targetEntity = target.Get();
            if (!mob.CanAttack(targetEntity)) return false;
            var brain = mob.GetBrain();
            brain.SetMemory(MemoryModuleType.AttackTarget, targetEntity);
            brain.EraseMemory(MemoryModuleType.CantReachWalkTargetSince);
            return true;
        }
    }
}
