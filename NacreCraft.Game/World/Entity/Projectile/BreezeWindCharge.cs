using NacreCraft.Game.World.Entity.Monster;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Particle;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity;

//BreezeWindCharge the larger wind charge fired by a breeze, maps to vanilla net.minecraft.world.entity.projectile.hurtingprojectile.windcharge.BreezeWindCharge
public sealed class BreezeWindCharge : AbstractWindCharge
{
    //Radius burst radius, maps to vanilla RADIUS 3.0f
    public const float Radius = 3.0f;

    public BreezeWindCharge(EntityType<object> type) : base(type)
    {
    }

    public BreezeWindCharge(Breeze breeze, ServerLevel level)
        : base(EntityTypes.BREEZE_WIND_CHARGE, breeze, level, breeze.Pos.X, breeze.GetFiringYPosition(), breeze.Pos.Z)
    {
    }

    protected override void Explode(Vec3 position)
    {
        if (Level is not ServerLevel level) return;
        var source = DamageSourceFactory.Explosion(this, ResolveOwner(level));
        new ServerExplosion(level, this, source, ExplosionDamageCalculator, position, Radius, false,
            BlockInteraction.TriggerBlock).Explode(new SimpleParticleOption(ParticleTypes.GustEmitterSmall),
            new SimpleParticleOption(ParticleTypes.GustEmitterLarge), SoundEvents.BreezeWindChargeBurst);
        PlayBurstSoundFallback(level, position, SoundEvents.BreezeWindChargeBurst);
    }
}
