using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Items;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity;

//ThrownLingeringPotion a lingering potion, maps to vanilla net.minecraft.world.entity.projectile.throwableitemprojectile.ThrownLingeringPotion
//On impact it spawns a radius-3 cloud lasting 600 ticks; the cloud applies the potion effects every second
public sealed class ThrownLingeringPotion : AbstractThrownPotion
{
    public ThrownLingeringPotion(EntityType<object> type) : base(type)
    {
    }

    public ThrownLingeringPotion(EntityType<object> type, LivingEntity owner, ItemStack item) : base(type, owner, item)
    {
    }

    protected override void OnHitAsPotion(ServerLevel level, ItemStack potionItem, ProjectileHitResult hit)
    {
        var cloud = new AreaEffectCloud(level, Pos.X, Pos.Y, Pos.Z);
        if (level.GetEntity(OwnerUuid ?? Guid.Empty) is LivingEntity owner) cloud.SetOwner(owner);
        cloud.SetRadius(3.0f);
        cloud.SetRadiusOnUse(-0.5f);
        cloud.SetDuration(600);
        cloud.SetWaitTime(10);
        cloud.SetRadiusPerTick(-cloud.GetRadius() / cloud.GetDuration());
        cloud.ApplyImplicitComponents(potionItem);
        level.AddEntity(cloud);
    }
}
