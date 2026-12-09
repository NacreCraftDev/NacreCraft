using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Level.Block.Dispenser;
using NacreCraft.Primitives;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items;

//ExperienceBottleItem bottle o' enchanting, maps to vanilla net.minecraft.world.item.ExperienceBottleItem
public sealed class ExperienceBottleItem(string name) : ProjectileItemBase(name)
{
    protected override Projectile CreateProjectile() => new ThrownExperienceBottle(EntityTypes.EXPERIENCE_BOTTLE);
}

//FireworkRocketItem firework rocket, maps to vanilla net.minecraft.world.item.FireworkRocketItem
//The elytra-attached boost and the shot-at-angle form are not selectable yet; the item throws a normal rocket
public sealed class FireworkRocketItem(string name) : ProjectileItemBase(name)
{
    protected override Projectile CreateProjectile() => new FireworkRocketEntity(EntityTypes.FIREWORK_ROCKET);

    public override DispenseConfig CreateDispenseConfig() => new(
        (source, direction) => Blocks.DispenserBlock.GetDispensePosition(source, 0.5, new Vec3(0.0, 0.1, 0.0)),
        6.0f,
        1.1f,
        null);
}

//ThrowablePotionItem base for splash/lingering potions, maps to vanilla net.minecraft.world.item.ThrowablePotionItem
public abstract class ThrowablePotionItem(string name) : ProjectileItemBase(name)
{
    protected override float ThrowPower => 0.5f;

    protected override float ThrowUncertainty => 1.0f;
}

//SplashPotionItem splash potion, maps to vanilla net.minecraft.world.item.SplashPotionItem
public sealed class SplashPotionItem(string name) : ThrowablePotionItem(name)
{
    protected override Projectile CreateProjectile() => new ThrownSplashPotion(EntityTypes.SPLASH_POTION);
}

//LingeringPotionItem lingering potion, maps to vanilla net.minecraft.world.item.LingeringPotionItem
public sealed class LingeringPotionItem(string name) : ThrowablePotionItem(name)
{
    protected override Projectile CreateProjectile() => new ThrownLingeringPotion(EntityTypes.LINGERING_POTION);
}

//SpectralArrowItem spectral arrow, maps to vanilla net.minecraft.world.item.SpectralArrowItem
public sealed class SpectralArrowItem(string name) : ProjectileItemBase(name)
{
    protected override Projectile CreateProjectile() => new SpectralArrow(EntityTypes.SPECTRAL_ARROW);
}

//TippedArrowItem tipped arrow, maps to vanilla net.minecraft.world.item.TippedArrowItem
public sealed class TippedArrowItem(string name) : ProjectileItemBase(name)
{
    protected override Projectile CreateProjectile() => new Arrow(EntityTypes.ARROW);
}

//TridentItem thrown trident, maps to vanilla net.minecraft.world.item.TridentItem
//Melee/riptide behavior is not ported; throwing uses the loyal trident entity
public sealed class TridentItem(string name) : ProjectileItemBase(name)
{
    protected override Projectile CreateProjectile() => new ThrownTrident(EntityTypes.TRIDENT);

    public override DispenseConfig CreateDispenseConfig() => new(
        (source, direction) => Blocks.DispenserBlock.GetDispensePosition(source, 0.5, new Vec3(0.0, 0.1, 0.0)),
        6.0f,
        1.1f,
        null);
}

//BowItem bow, maps to vanilla net.minecraft.world.item.BowItem
public sealed class BowItem(string name) : ProjectileWeaponItem(name)
{
    public override Predicate<ItemStack> GetAllSupportedProjectiles() => ArrowOnly;

    public override int GetDefaultProjectileRange() => 15;
}

//CrossbowItem crossbow, maps to vanilla net.minecraft.world.item.CrossbowItem
public sealed class CrossbowItem(string name) : ProjectileWeaponItem(name)
{
    public override Predicate<ItemStack> GetAllSupportedProjectiles() => ArrowOrFirework;

    public override int GetDefaultProjectileRange() => 8;

    public override ItemUseAnimation GetUseAnimation(ItemStack stack) => ItemUseAnimation.Crossbow;
}
