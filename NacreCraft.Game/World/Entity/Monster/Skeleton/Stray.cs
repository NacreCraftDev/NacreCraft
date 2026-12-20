using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Entity.Monster.Skeleton;

//Stray a cold skeleton whose arrows slow, maps to vanilla net.minecraft.world.entity.monster.skeleton.Stray
public class Stray : AbstractSkeleton
{
    public Stray(EntityType<object> type) : base(type)
    {
    }

    protected override AbstractArrow GetArrow()
    {
        var arrow = base.GetArrow();
        arrow.AddEffect(new MobEffectInstance(MobEffects.SLOWNESS, 600, 0, false, true));
        return arrow;
    }

    public override SoundEvent? GetAmbientSound() => SoundEvents.StrayAmbient;
    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => SoundEvents.StrayHurt;
    public override SoundEvent? GetDeathSound() => SoundEvents.StrayDeath;
    public override SoundEvent? GetStepSound() => SoundEvents.StrayStep;
}
