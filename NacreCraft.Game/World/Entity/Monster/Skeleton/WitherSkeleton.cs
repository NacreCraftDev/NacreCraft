using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Pathfinder;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster.Skeleton;

//WitherSkeleton a tall skeleton whose melee hits apply Wither, maps to vanilla net.minecraft.world.entity.monster.skeleton.WitherSkeleton
//Piglin targeting and fire-immune arrows are not wired
public class WitherSkeleton : AbstractSkeleton
{
    public WitherSkeleton(EntityType<object> type) : base(type)
    {
        SetPathfindingMalus(PathType.LAVA, 8.0f);
        EquipMainHand("stone_sword");
    }

    public override bool DoHurtTarget(ServerLevel level, LivingEntity target)
    {
        if (!base.DoHurtTarget(level, target)) return false;
        target.AddEffect(new MobEffectInstance(MobEffects.WITHER, 200, 0, false, true));
        return true;
    }

    public override SoundEvent? GetAmbientSound() => SoundEvents.WitherSkeletonAmbient;
    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => SoundEvents.WitherSkeletonHurt;
    public override SoundEvent? GetDeathSound() => SoundEvents.WitherSkeletonDeath;
    public override SoundEvent? GetStepSound() => SoundEvents.WitherSkeletonStep;

    public override bool CanBeAffected(MobEffectInstance effect)
        => !ReferenceEquals(effect.Effect.Value, MobEffects.WITHER.Value) && base.CanBeAffected(effect);
}
