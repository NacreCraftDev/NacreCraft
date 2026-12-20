using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Primitives;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//SetWalkTargetFromBlockMemory sets a walk target from a GlobalPos memory, maps to vanilla net.minecraft.world.entity.ai.behavior.SetWalkTargetFromBlockMemory
public static class SetWalkTargetFromBlockMemory
{
    public static BehaviorControl Create(NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<GlobalPos> memory,
        float speedModifier, int closeEnoughDistance, int maxDistanceToCheck, int maxManhattanDistance)
        => new SetWalkTargetTrigger(memory, speedModifier, closeEnoughDistance,
            Math.Max(maxDistanceToCheck, maxManhattanDistance));

    private sealed class SetWalkTargetTrigger(NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<GlobalPos> memory,
        float speedModifier, int closeEnoughDistance, int maxDistance) : OneShot
    {
        public override bool Trigger(ServerLevel level, LivingEntity body, long timestamp)
        {
            var value = body.GetBrain().GetMemory(memory);
            if (!value.IsPresent) return false;
            var target = value.Get().Pos;
            if (body.Pos.DistanceToSqr(Vec3.AtBottomCenterOf(target)) > maxDistance * maxDistance) return false;
            body.GetBrain().SetMemory(MemoryModuleType.WalkTarget, new WalkTarget(target, speedModifier, closeEnoughDistance));
            return true;
        }
    }
}
