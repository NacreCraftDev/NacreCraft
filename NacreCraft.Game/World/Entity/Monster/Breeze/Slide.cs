using NacreCraft.Game.Server;
using NacreCraft.Game.Util;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Entity.Ai.Util;
using NacreCraft.Primitives;
using NacreCraft.Storage;
using NacreCraft.Util;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;
using MemoryStatus = NacreCraft.Game.World.Entity.Ai.Memory.MemoryStatus;

namespace NacreCraft.Game.World.Entity.Monster;

//Slide the breeze's circling slide around its target, maps to vanilla net.minecraft.world.entity.monster.breeze.Slide
public sealed class Slide : Ai.Behavior.Behavior<Breeze>
{
    public Slide() : base(new Dictionary<MemoryModuleType, MemoryStatus>
    {
        [MemoryModuleType.AttackTarget] = MemoryStatus.ValuePresent,
        [MemoryModuleType.WalkTarget] = MemoryStatus.ValueAbsent,
        [MemoryModuleType.BreezeJumpCooldown] = MemoryStatus.ValueAbsent,
        [MemoryModuleType.BreezeShoot] = MemoryStatus.ValueAbsent,
    })
    {
    }

    protected override bool CheckExtraStartConditionsTyped(ServerLevel level, Breeze breeze)
        => breeze.OnGround && !breeze.IsInWater && breeze.GetPose() == Pose.Standing;

    protected override void StartTyped(ServerLevel level, Breeze breeze, long timestamp)
    {
        var enemyMemory = breeze.GetBrain().GetMemory(MemoryModuleType.AttackTarget);
        if (!enemyMemory.IsPresent) return;
        var enemy = enemyMemory.Get();
        var isWithinInnerRing = breeze.WithinInnerCircleRange(enemy.Pos);
        Vec3? position = null;
        if (isWithinInnerRing)
        {
            var away = DefaultRandomPos.GetPosAway(breeze, 5, 5, enemy.Pos);
            if (away is { } awayPos && BreezeUtil.HasLineOfSight(breeze, awayPos)
                && enemy.Pos.DistanceToSqr(awayPos) > enemy.Pos.DistanceToSqr(breeze.Pos))
                position = awayPos;
        }
        if (position is null)
            position = breeze.GetRandom().NextBoolean()
                ? BreezeUtil.RandomPointBehindTarget(enemy, breeze.GetRandom())
                : RandomPointInMiddleCircle(breeze, enemy);
        breeze.GetBrain().SetMemory(MemoryModuleType.WalkTarget,
            new WalkTarget(BlockPosContaining(position.Value), 0.6f, 1));
    }

    private static Vec3 RandomPointInMiddleCircle(Breeze breeze, LivingEntity enemy)
    {
        var direction = enemy.Pos.Subtract(breeze.Pos);
        var distance = direction.Length() - Mth.Lerp(breeze.GetRandom().NextDouble(), 8.0, 4.0);
        var target = direction.Normalize().Multiply(distance);
        return breeze.Pos.Add(target);
    }

    private static BlockPos BlockPosContaining(Vec3 position)
        => new(Mth.Floor(position.X), Mth.Floor(position.Y), Mth.Floor(position.Z));
}
