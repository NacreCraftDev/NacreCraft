using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Entity.Ai.Util;
using NacreCraft.Game.World.Level;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//BehaviorUtils shared brain behavior helpers, maps to vanilla net.minecraft.world.entity.ai.behavior.BehaviorUtils
public static class BehaviorUtils
{
    public static void LockGazeAndWalkToEachOther(LivingEntity entity1, LivingEntity entity2, float speedModifier,
        int closeEnoughDistance)
    {
        LookAtEachOther(entity1, entity2);
        SetWalkAndLookTargetMemories(entity1, entity2, speedModifier, closeEnoughDistance);
        SetWalkAndLookTargetMemories(entity2, entity1, speedModifier, closeEnoughDistance);
    }

    public static bool EntityIsVisible(Brain brain, LivingEntity targetEntity)
    {
        var memory = brain.GetMemory(MemoryModuleType.NearestVisibleLivingEntities);
        return memory.IsPresent && memory.Get().Contains(targetEntity);
    }

    public static bool TargetIsValid(Brain brain, NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<LivingEntity> memory,
        Func<LivingEntity, bool> targetPredicate)
    {
        var value = brain.GetMemory(memory);
        return value.IsPresent && targetPredicate(value.Get()) && value.Get().IsAlive()
               && EntityIsVisible(brain, value.Get());
    }

    public static void LookAtEachOther(LivingEntity entity1, LivingEntity entity2)
    {
        LookAtEntity(entity1, entity2);
        LookAtEntity(entity2, entity1);
    }

    public static void LookAtEntity(LivingEntity looker, LivingEntity targetEntity)
        => looker.GetBrain().SetMemory(MemoryModuleType.LookTarget, new EntityTracker(targetEntity, true));

    public static void SetWalkAndLookTargetMemories(LivingEntity walker, NacreCraft.Registry.Entity targetEntity,
        float speedModifier, int closeEnoughDistance)
        => SetWalkAndLookTargetMemories(walker, new EntityTracker(targetEntity, true), speedModifier, closeEnoughDistance);

    public static void SetWalkAndLookTargetMemories(LivingEntity walker, BlockPos targetPos, float speedModifier,
        int closeEnoughDistance)
        => SetWalkAndLookTargetMemories(walker, new BlockPosTracker(targetPos), speedModifier, closeEnoughDistance);

    public static void SetWalkAndLookTargetMemories(LivingEntity walker, PositionTracker target, float speedModifier,
        int closeEnoughDistance)
    {
        var walkTarget = new WalkTarget(target, speedModifier, closeEnoughDistance);
        walker.GetBrain().SetMemory(MemoryModuleType.LookTarget, target);
        walker.GetBrain().SetMemory(MemoryModuleType.WalkTarget, walkTarget);
    }

    public static bool CanSee(LivingEntity body, LivingEntity target)
    {
        var brain = body.GetBrain();
        if (!brain.HasMemoryValue(MemoryModuleType.NearestVisibleLivingEntities)) return false;
        return brain.GetMemory(MemoryModuleType.NearestVisibleLivingEntities).Get().Contains(target);
    }

    public static bool IsBreeding(LivingEntity body)
        => body.GetBrain().HasMemoryValue(MemoryModuleType.BreedTarget);

    public static Vec3? GetRandomSwimmablePos(PathfinderMob body, int maxHorizontalDistance, int maxVerticalDistance)
    {
        var targetPos = DefaultRandomPos.GetPos(body, maxHorizontalDistance, maxVerticalDistance);
        for (var count = 0; targetPos is { } pos && count < 10; count++)
        {
            var blockPos = new BlockPos((int)Math.Floor(pos.X), (int)Math.Floor(pos.Y), (int)Math.Floor(pos.Z));
            if (body.Level is ServerLevel level && level.GetBlockState(blockPos) is { } state
                && state.IsPathfindable(PathComputationType.WATER))
                return targetPos;
            targetPos = DefaultRandomPos.GetPos(body, maxHorizontalDistance, maxVerticalDistance);
        }
        return targetPos;
    }
}
