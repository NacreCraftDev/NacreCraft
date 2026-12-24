using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Particle;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity;

//WindCharge wind charge projectile, maps to vanilla net.minecraft.world.entity.projectile.hurtingprojectile.windcharge.WindCharge
//The burst only pushes entities (knockback 1.22) and triggers block-like entities through the TRIGGER_BLOCK interaction
public sealed class WindCharge : AbstractWindCharge
{
    //Radius burst radius, maps to vanilla RADIUS 1.2f
    public const float Radius = 1.2f;

    //ExplosionDamageCalculator burst rules: non-immune blocks pass, entities are never damaged, knockback is 1.22
    //Maps to vanilla WindCharge.EXPLOSION_DAMAGE_CALCULATOR using the blocks_wind_charge_explosions immune tag
    private static readonly SimpleExplosionDamageCalculator BurstDamageCalculator =
        new(true, false, 1.22f, BuiltInRegistries.BLOCK.Get(BlockTags.BlocksWindChargeExplosions));

    //NoDeflectTicks ticks at the start during which the charge cannot be deflected, maps to vanilla noDeflectTicks 5
    private int _noDeflectTicks = 5;

    public WindCharge(EntityType<object> type) : base(type)
    {
    }

    public WindCharge(EntityType<object> type, double x, double y, double z, Vec3 direction)
        : base(type, x, y, z, direction)
    {
    }

    public WindCharge(EntityType<object> type, LivingEntity owner, ServerLevel level, double x, double y, double z)
        : base(type, owner, level, x, y, z)
    {
    }

    public override void Tick()
    {
        base.Tick();
        if (_noDeflectTicks > 0) _noDeflectTicks--;
    }

    public override bool Deflect(ProjectileDeflection deflection, NacreCraft.Registry.Entity? deflectingEntity,
        NacreCraft.Registry.Entity? newOwner, bool byAttack)
    {
        if (_noDeflectTicks > 0) return false;
        return base.Deflect(deflection, deflectingEntity, newOwner, byAttack);
    }

    protected override void Explode(Vec3 position)
    {
        if (Level is not ServerLevel level) return;
        var source = DamageSourceFactory.Explosion(this, ResolveOwner(level));
        new ServerExplosion(level, this, source, BurstDamageCalculator, position, Radius, false,
            BlockInteraction.TriggerBlock).Explode(new SimpleParticleOption(ParticleTypes.GustEmitterSmall),
            new SimpleParticleOption(ParticleTypes.GustEmitterLarge), SoundEvents.WindChargeBurst);
        PlayBurstSoundFallback(level, position, SoundEvents.WindChargeBurst);
    }
}
