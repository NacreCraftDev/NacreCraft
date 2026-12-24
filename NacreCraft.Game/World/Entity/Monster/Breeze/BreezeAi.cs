using NacreCraft.Codec;
using NacreCraft.Game.Util;
using NacreCraft.Game.World.Entity.Ai.Behavior;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Entity.Ai.Sensing;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;
using MemoryStatus = NacreCraft.Game.World.Entity.Ai.Memory.MemoryStatus;
using Activity = NacreCraft.Game.World.Entity.Ai.Activity;

namespace NacreCraft.Game.World.Entity.Monster;

//BreezeAi the breeze's brain activity layout, maps to vanilla net.minecraft.world.entity.monster.breeze.BreezeAi
public static class BreezeAi
{
    public const float SpeedMultiplierWhenSliding = 0.6f;
    public const float JumpCircleInnerRadius = 4.0f;
    public const float JumpCircleMiddleRadius = 8.0f;
    public const float JumpCircleOuterRadius = 24.0f;

    public static List<Ai.ActivityData> GetActivities(Breeze breeze)
        => new()
        {
            InitCoreActivity(),
            InitIdleActivity(),
            InitFightActivity(breeze),
        };

    private static Ai.ActivityData InitCoreActivity()
        => Ai.ActivityData.Create(Activity.Core, 0, new BehaviorControl[]
        {
            new Swim<Breeze>(0.8f),
            new LookAtTargetSink(45, 90),
        });

    private static Ai.ActivityData InitIdleActivity()
        => Ai.ActivityData.Create(Activity.Idle, new (int Priority, BehaviorControl Behavior)[]
        {
            (0, StartAttacking.Create<Breeze>((_, breeze) =>
                breeze.GetBrain().GetMemory(MemoryModuleType.NearestAttackable))),
            (1, StartAttacking.Create<Breeze>((_, breeze) =>
            {
                var hurtBy = breeze.GetBrain().GetMemory(MemoryModuleType.HurtBy);
                return hurtBy.IsPresent && hurtBy.Get().CausingEntity is LivingEntity attacker
                    ? Optional<LivingEntity>.Of(attacker)
                    : Optional<LivingEntity>.Empty();
            })),
            (2, new SlideToTargetSink(20, 40)),
            (3, new RunOne(new (BehaviorControl Behavior, int Weight)[]
            {
                (new DoNothing(20, 100), 1),
                (RandomStroll.Stroll(0.6f), 2),
            })),
        });

    private static Ai.ActivityData InitFightActivity(Breeze body)
    {
        var wasAttackable = Sensor.WasEntityAttackableLastNTicks(body, 100);
        return Ai.ActivityData.Create(Activity.Fight, new (int Priority, BehaviorControl Behavior)[]
        {
            (0, StopAttackingIfTargetInvalid.Create((level, target) => !wasAttackable(level, target))),
            (1, new Shoot()),
            (2, new LongJump()),
            (3, new ShootWhenStuck()),
            (4, new Slide()),
        }, new (MemoryModuleType Memory, MemoryStatus Status)[]
        {
            (MemoryModuleType.AttackTarget, MemoryStatus.ValuePresent),
            (MemoryModuleType.WalkTarget, MemoryStatus.ValueAbsent),
        });
    }

    public static void UpdateActivity(Breeze body)
        => body.GetBrain().SetActiveActivityToFirstValid(new[] { Activity.Fight, Activity.Idle });

    //SlideToTargetSink moves toward the walk target while sliding and schedules a shot after stopping
    //Maps to vanilla net.minecraft.world.entity.monster.breeze.BreezeAi.SlideToTargetSink
    public sealed class SlideToTargetSink : MoveToTargetSink
    {
        public SlideToTargetSink(int minTimeout, int maxTimeout) : base(minTimeout, maxTimeout)
        {
        }

        protected override void StartTyped(ServerLevel level, Mob body, long timestamp)
        {
            base.StartTyped(level, body, timestamp);
            body.PlaySound(SoundEvents.BreezeSlide, 1.0f, 1.0f);
            body.SetPose(Pose.Sliding);
        }

        protected override void StopTyped(ServerLevel level, Mob body, long timestamp)
        {
            base.StopTyped(level, body, timestamp);
            body.SetPose(Pose.Standing);
            var brain = body.GetBrain();
            if (brain.HasMemoryValue(MemoryModuleType.AttackTarget))
                brain.SetMemoryWithExpiry(MemoryModuleType.BreezeShoot, Unit.Instance, 60);
        }
    }
}
