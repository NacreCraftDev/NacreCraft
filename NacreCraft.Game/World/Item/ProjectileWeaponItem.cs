using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Entity;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Items;

//ProjectileWeaponItem base for bows/crossbows, maps to vanilla net.minecraft.world.item.ProjectileWeaponItem
//Charging uses the shared use lifecycle; releasing without a projectile-item shoot pipeline consumes nothing yet
public abstract class ProjectileWeaponItem(string name) : Item, IItemBehaviour
{
    private readonly string _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Use starts charging when the weapon has usable ammo
    public virtual InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
        => InteractionResult.Consume;

    public virtual int GetUseDuration(ItemStack stack, LivingEntity user) => 72000;

    public virtual ItemUseAnimation GetUseAnimation(ItemStack stack) => ItemUseAnimation.Bow;

    public ItemStack FinishUsing(ServerLevel level, Player player, ItemStack stack) => stack;

    public bool ReleaseUsing(ServerLevel level, Player player, ItemStack stack, int remainingTicks) => false;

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
