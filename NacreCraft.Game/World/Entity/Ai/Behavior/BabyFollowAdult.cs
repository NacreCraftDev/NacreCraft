using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//BabyFollowAdult makes a baby follow a nearby adult when it falls outside the follow range
//Maps to vanilla net.minecraft.world.entity.ai.behavior.BabyFollowAdult
public static class BabyFollowAdult
{
    public static OneShot Create(UniformInt followRange, float speedModifier)
        => Create(followRange, _ => speedModifier, MemoryModuleType.NearestVisibleAdult, false);

    public static OneShot Create(UniformInt followRange, Func<LivingEntity, float> speedModifier,
        NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<LivingEntity> nearestVisibleType, bool targetEye)
        => new BabyFollowTrigger(followRange, speedModifier, nearestVisibleType, targetEye);

    private sealed class BabyFollowTrigger(UniformInt followRange, Func<LivingEntity, float> speedModifier,
        NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType<LivingEntity> nearestVisibleType, bool targetEye) : OneShot
    {
        public override bool Trigger(ServerLevel level, LivingEntity body, long timestamp)
        {
            if (!body.IsBaby) return false;
            var brain = body.GetBrain();
            if (brain.HasMemoryValue(MemoryModuleType.WalkTarget)) return false;
            var nearest = brain.GetMemory(nearestVisibleType);
            if (!nearest.IsPresent) return false;
            var adult = nearest.Get();
            var distanceSqr = body.Pos.DistanceToSqr(adult.Pos);
            var max = followRange.MaxInclusive + 1;
            var min = followRange.MinInclusive;
            if (distanceSqr >= max * max || distanceSqr < min * min) return false;
            brain.SetMemory(MemoryModuleType.LookTarget, new EntityTracker(adult, true));
            brain.SetMemory(MemoryModuleType.WalkTarget,
                new WalkTarget(new EntityTracker(adult, targetEye, targetEye), speedModifier(body), min - 1));
            return true;
        }
    }
}
