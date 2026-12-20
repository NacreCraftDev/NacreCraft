using NacreCraft.Game.World.Effect;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Entity.Monster.Skeleton;

//Parched a desert skeleton with weakness arrows and a longer attack interval, maps to vanilla net.minecraft.world.entity.monster.skeleton.Parched
//Weakness immunity is not wired
public class Parched : AbstractSkeleton
{
    public Parched(EntityType<object> type) : base(type)
    {
    }

    protected override int GetAttackInterval() => 70;

    protected override AbstractArrow GetArrow()
    {
        var arrow = base.GetArrow();
        arrow.AddEffect(new MobEffectInstance(MobEffects.WEAKNESS, 600, 0, false, true));
        return arrow;
    }

    public override SoundEvent? GetAmbientSound() => SoundEvents.ParchedAmbient;
    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => SoundEvents.ParchedHurt;
    public override SoundEvent? GetDeathSound() => SoundEvents.ParchedDeath;
    public override SoundEvent? GetStepSound() => SoundEvents.ParchedStep;

    public override bool CanBeAffected(MobEffectInstance effect)
        => !ReferenceEquals(effect.Effect.Value, MobEffects.WEAKNESS.Value) && base.CanBeAffected(effect);
}
