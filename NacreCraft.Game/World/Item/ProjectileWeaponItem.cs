using NacreCraft.Game.World.Entity;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items;

//ProjectileWeaponItem base for bows/crossbows, maps to vanilla net.minecraft.world.item.ProjectileWeaponItem
//The shoot/createProjectile pipeline waits for the projectile-item integration; ammo predicates and ranges are ported
public abstract class ProjectileWeaponItem(string name) : Item
{
    private readonly string _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    public static readonly Predicate<ItemStack> ArrowOnly = stack =>
        !stack.IsEmpty() && stack.GetItem().Id.Path is "arrow" or "spectral_arrow" or "tipped_arrow";

    public static readonly Predicate<ItemStack> ArrowOrFirework = stack =>
        ArrowOnly(stack) || (!stack.IsEmpty() && stack.GetItem().Id.Path == "firework_rocket");

    public abstract Predicate<ItemStack> GetAllSupportedProjectiles();

    public abstract int GetDefaultProjectileRange();

    public virtual Predicate<ItemStack> GetSupportedHeldProjectiles() => GetAllSupportedProjectiles();

    //GetHeldProjectile the first matching stack in the main or off hand, maps to vanilla getHeldProjectile
    public static ItemStack GetHeldProjectile(LivingEntity entity, Predicate<ItemStack> valid)
    {
        var main = entity.GetItemBySlot(EquipmentSlot.MAINHAND);
        if (valid(main)) return main;
        var off = entity.GetItemBySlot(EquipmentSlot.OFFHAND);
        return valid(off) ? off : ItemStack.Empty;
    }
}
