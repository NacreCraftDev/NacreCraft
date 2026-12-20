using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Entity.Ai.Util;
using NacreCraft.Primitives;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//RandomStroll sets a random land/fly/swim walk target once and then stops, maps to vanilla net.minecraft.world.entity.ai.behavior.RandomStroll
public static class RandomStroll
{
    private const int MaxXzDist = 10;
    private const int MaxYDist = 7;

    public static OneShot Stroll(float speedModifier) => Stroll(speedModifier, true);

    public static OneShot Stroll(float speedModifier, bool mayStrollFromWater)
        => StrollFlyOrSwim(speedModifier, body => LandRandomPos.GetPos(body, MaxXzDist, MaxYDist),
            mayStrollFromWater ? static _ => true : static body => !body.IsInWater);

    public static BehaviorControl Stroll(float speedModifier, int maxHorizontalDistance, int maxVerticalDistance)
        => StrollFlyOrSwim(speedModifier, body => LandRandomPos.GetPos(body, maxHorizontalDistance, maxVerticalDistance),
            static _ => true);

    public static BehaviorControl Fly(float speedModifier)
        => StrollFlyOrSwim(speedModifier, body =>
        {
            var view = body.GetViewVector(0.0f);
            return AirAndWaterRandomPos.GetPos(body, MaxXzDist, MaxYDist, -2, view.X, view.Z, Math.PI / 2.0);
        }, static _ => true);

    public static BehaviorControl Swim(float speedModifier)
        => StrollFlyOrSwim(speedModifier, body => BehaviorUtils.GetRandomSwimmablePos(body, MaxXzDist, MaxYDist),
            static body => body.IsInWater);

    private static OneShot StrollFlyOrSwim(float speedModifier, Func<PathfinderMob, Vec3?> fetchTargetPos,
        Func<PathfinderMob, bool> canRun)
        => new RandomStrollTrigger(speedModifier, fetchTargetPos, canRun);

    private sealed class RandomStrollTrigger(float speedModifier, Func<PathfinderMob, Vec3?> fetchTargetPos,
        Func<PathfinderMob, bool> canRun) : OneShot
    {
        public override bool Trigger(ServerLevel level, LivingEntity body, long timestamp)
        {
            if (body is not PathfinderMob mob || !canRun(mob)) return false;
            var brain = mob.GetBrain();
            if (brain.HasMemoryValue(MemoryModuleType.WalkTarget)) return false;
            var targetPos = fetchTargetPos(mob);
            if (targetPos is { } position)
                brain.SetMemory(MemoryModuleType.WalkTarget, new WalkTarget(position, speedModifier, 0));
            else
                brain.EraseMemory(MemoryModuleType.WalkTarget);
            return true;
        }
    }
}
