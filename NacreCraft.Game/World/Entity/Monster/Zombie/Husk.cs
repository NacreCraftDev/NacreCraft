using NacreCraft.Game.World.Damage;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Entity.Monster.Zombie;

//Husk a desert zombie that does not burn in sunlight, maps to vanilla net.minecraft.world.entity.monster.zombie.Husk
public class Husk : Zombie
{
    public Husk(EntityType<object> type) : base(type)
    {
    }

    protected override bool ShouldBurnInDay => false;

    public override SoundEvent? GetAmbientSound() => SoundEvents.HuskAmbient;
    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.HuskHurt;
    public override SoundEvent? GetDeathSound() => SoundEvents.HuskDeath;
    public override SoundEvent? GetStepSound() => SoundEvents.HuskStep;
}
