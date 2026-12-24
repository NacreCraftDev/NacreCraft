using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Entity;

//AbstractWindCharge shared wind charge behavior, maps to vanilla net.minecraft.world.entity.projectile.hurtingprojectile.windcharge.AbstractWindCharge
//Flies without gravity or drag, deals one point on an entity hit and bursts on impact or after leaving the build height
public abstract class AbstractWindCharge : AbstractHurtingProjectile
{
    //ExplosionDamageCalculator shared burst rules: entities are never damaged and immune blocks stay, knockback is the default
    //Maps to vanilla AbstractWindCharge.EXPLOSION_DAMAGE_CALCULATOR using the blocks_wind_charge_explosions immune tag
    public static readonly ExplosionDamageCalculator ExplosionDamageCalculator =
        new SimpleExplosionDamageCalculator(true, false, null, BuiltInRegistries.BLOCK.Get(BlockTags.BlocksWindChargeExplosions));

    //JumpScale vertical launch multiplier used by wind-charge jumps, maps to vanilla JUMP_SCALE
    public const double JumpScale = 0.25;

    //DamageSourceFactory builds wind charge and blast damage sources without the level holding a factory
    protected static readonly DamageSources DamageSourceFactory = new(BuiltInRegistries.DAMAGE_TYPE);

    private LivingEntity? _owner;

    protected AbstractWindCharge(EntityType<object> type) : base(type)
    {
    }

    protected AbstractWindCharge(EntityType<object> type, double x, double y, double z, Vec3 direction)
        : base(type, x, y, z, direction)
    {
    }

    protected AbstractWindCharge(EntityType<object> type, LivingEntity owner, ServerLevel level, double x, double y,
        double z) : base(type)
    {
        Level = level;
        _owner = owner;
        SetOwner(owner);
        SetPos(x, y, z);
    }

    //MakeBoundingBox offsets the wind charge box downward by 0.15 like vanilla
    public override AABB MakeBoundingBox(Vec3 pos)
    {
        var width = Type?.Width ?? 0.3125f;
        var height = Type?.Height ?? 0.3125f;
        var half = width / 2.0f;
        return new AABB(pos.X - half, pos.Y - 0.15f, pos.Z - half,
            pos.X + half, pos.Y - 0.15f + height, pos.Z + half);
    }

    //Inertia wind charges keep their full speed, maps to vanilla getInertia 1.0f
    public override double Inertia => 1.0;

    //ShouldBurn wind charges do not ignite in fire, maps to vanilla shouldBurn false
    public override bool ShouldBurn => false;

    //CanHitEntity wind charges pass through end crystals and other wind charges, maps to vanilla canHitEntity
    public override bool CanHitEntity(NacreCraft.Registry.Entity entity)
        => entity is not AbstractWindCharge && entity.Type != EntityTypes.END_CRYSTAL && base.CanHitEntity(entity);

    public override void Tick()
    {
        //Leaving the top of the world bursts the charge, maps to the maxY + 30 check in vanilla tick
        if (Level is ServerLevel level && Mth.Floor(Pos.Y) > level.MaxBuildHeight + 30)
        {
            Explode(Pos);
            Discard();
            return;
        }
        base.Tick();
    }

    protected override void OnHitEntity(ProjectileHitResult hit)
    {
        base.OnHitEntity(hit);
        if (Level is not ServerLevel level || hit.Entity is not { } target) return;
        var owner = ResolveOwner(level);
        if (owner is not null && target is LivingEntity targetLiving)
            owner.SetLastHurtMob(targetLiving);
        var source = DamageSourceFactory.WindCharge(this, owner);
        if (target is LivingEntity living)
            living.HurtServer(level, source, 1.0f);
        else if (target is EndCrystal crystal)
            crystal.HurtServer(level, source, 1.0f);
        else
            target.Hurt(1.0f, Pos);
        Explode(Pos);
    }

    protected override void OnHitBlock(ProjectileHitResult hit)
    {
        base.OnHitBlock(hit);
        if (Level is not ServerLevel) return;
        var normal = new Vec3(hit.Direction.StepX * 0.25, hit.Direction.StepY * 0.25,
            hit.Direction.StepZ * 0.25);
        Explode(hit.Location.Add(normal));
    }

    protected override void OnHit(ProjectileHitResult hit)
    {
        base.OnHit(hit);
        if (Level is ServerLevel) Discard();
    }

    //ResolveOwner recovers the living owner from the direct field or the level entity index
    public LivingEntity? ResolveOwner(ServerLevel? level = null)
    {
        if (_owner is { IsRemoved: false }) return _owner;
        level ??= Level as ServerLevel;
        if (OwnerUuid is { } uuid && level is not null)
        {
            if (level.GetEntity(uuid) is LivingEntity owner) _owner = owner;
            return _owner;
        }
        return null;
    }

    protected abstract void Explode(Vec3 position);

    //PlayBurstSoundFallback plays the burst sound through the level only when the packet layer is absent
    protected static void PlayBurstSoundFallback(ServerLevel level, Vec3 position, SoundEvent sound)
        => ServerExplosion.PlayBurstSoundFallback(level, position, sound);
}
