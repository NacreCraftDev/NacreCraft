using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity;

//Fireball a fireball carrying an item stack, maps to vanilla net.minecraft.world.entity.projectile.hurtingprojectile.Fireball
//The stack is what the client renders and what the server reads for the item form; NC has no synced data yet, so it is a plain field
public abstract class Fireball : AbstractHurtingProjectile, ItemSupplier
{
    private ItemStack _item;

    protected Fireball(EntityType<object> type) : base(type)
    {
        _item = ItemSupplier.DefaultStack("fire_charge");
    }

    protected Fireball(EntityType<object> type, double x, double y, double z, Vec3 direction) : base(type, x, y, z, direction)
    {
        _item = ItemSupplier.DefaultStack("fire_charge");
    }

    protected Fireball(EntityType<object> type, LivingEntity owner, Vec3 direction) : base(type, owner, direction)
    {
        _item = ItemSupplier.DefaultStack("fire_charge");
    }

    public ItemStack GetItem() => _item;

    public void SetItem(ItemStack stack) => _item = stack.IsEmpty() ? ItemSupplier.DefaultStack("fire_charge") : stack.CopyWithCount(1);
}

//LargeFireball a ghast fireball, maps to vanilla net.minecraft.world.entity.projectile.hurtingprojectile.LargeFireball
//The hit runs the server explosion engine with mob griefing deciding whether blocks are destroyed
public sealed class LargeFireball : Fireball
{
    public LargeFireball(EntityType<object> type) : base(type)
    {
    }

    public LargeFireball(EntityType<object> type, LivingEntity owner, Vec3 direction, int explosionPower)
        : base(type, owner, direction)
    {
        ExplosionPower = explosionPower;
    }

    public int ExplosionPower { get; private set; } = 1;

    public void SetExplosionPower(int power) => ExplosionPower = power;

    protected override void OnHit(ProjectileHitResult hit)
    {
        if (Level is not ServerLevel level) return;
        var griefing = level.GameRules?.GetBool(NacreCraft.Game.World.Level.GameRules.MobGriefing) ?? true;
        var interaction = griefing ? BlockInteraction.Destroy : BlockInteraction.Keep;
        var damageSource = new DamageSources(BuiltInRegistries.DAMAGE_TYPE).Fireball(this, GetOwnerLiving());
        new ServerExplosion(level, this, damageSource, null, Pos, ExplosionPower, true, interaction).Explode();
        Discard();
    }

    private LivingEntity? GetOwnerLiving()
        => OwnerUuid is { } uuid && Level is ServerLevel level ? level.GetEntity(uuid) as LivingEntity : null;
}
