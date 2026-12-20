using NacreCraft.Game.World.Effect;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster.Spider;

//CaveSpider a smaller spider that poisons on hit, maps to vanilla net.minecraft.world.entity.monster.spider.CaveSpider
public class CaveSpider : Spider
{
    public CaveSpider(EntityType<object> type) : base(type)
    {
    }

    public override bool DoHurtTarget(ServerLevel level, LivingEntity target)
    {
        if (!base.DoHurtTarget(level, target)) return false;
        target.AddEffect(new MobEffectInstance(MobEffects.POISON, 7 * 20, 0, false, true));
        return true;
    }

    public override SoundEvent? GetAmbientSound() => SoundEvents.CaveSpiderAmbient;
    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => SoundEvents.CaveSpiderHurt;
    public override SoundEvent? GetDeathSound() => SoundEvents.CaveSpiderDeath;
}
