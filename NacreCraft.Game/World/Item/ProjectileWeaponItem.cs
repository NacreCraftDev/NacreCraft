using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Items;

//ProjectileWeaponItem base for bows/crossbows, maps to vanilla net.minecraft.world.item.ProjectileWeaponItem
//Ammo lookup walks the player's menu inventory, and draw/shoot helpers create arrows, spectral arrows, tipped arrows and firework rockets
public abstract class ProjectileWeaponItem(string name) : Item, IItemBehaviour
{
    private readonly string _name = name;

    public override int GetDefaultMaxStackSize() => 1;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    public virtual InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
        => InteractionResult.Consume;

    public virtual int GetUseDuration(ItemStack stack, LivingEntity user) => 72000;

    public virtual ItemUseAnimation GetUseAnimation(ItemStack stack) => ItemUseAnimation.Bow;

    public virtual ItemStack FinishUsing(ServerLevel level, Player player, ItemStack stack) => stack;

    public virtual void OnUseTick(ServerLevel level, LivingEntity user, ItemStack stack, int remainingTicks) { }

    public virtual bool ReleaseUsing(ServerLevel level, Player player, ItemStack stack, int remainingTicks) => false;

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

    //FindProjectile locates usable ammo in the ServerPlayer menu inventory or the plain Player inventory and offhand
    public static ItemStack FindProjectile(Player player, Predicate<ItemStack> valid)
    {
        if (player is ServerPlayer serverPlayer)
        {
            for (var i = 0; i < serverPlayer.Inventory.Size; i++)
            {
                var stack = serverPlayer.Inventory.GetItem(i);
                if (valid(stack)) return stack;
            }
            return ItemStack.Empty;
        }
        foreach (var stack in player.Inventory.NonEquipmentItems)
            if (valid(stack)) return stack;
        var off = player.GetItemBySlot(EquipmentSlot.OFFHAND);
        return valid(off) ? off : ItemStack.Empty;
    }

    //TakeProjectile removes one ammo item unless the shooter is creative and returns the unit stack that is fired
    protected static ItemStack TakeProjectile(ItemStack ammo, Player player)
    {
        var fired = ammo.CopyWithCount(1);
        if (!player.HasInfiniteMaterials()) ammo.Shrink(1);
        return fired;
    }

    //CreateProjectileFor builds the projectile entity for an arrow, spectral arrow, tipped arrow or firework rocket
    public static Projectile? CreateProjectileFor(ServerLevel level, ItemStack projectileStack,
        NacreCraft.Registry.Entity shooter, bool shotAtAngle = false)
    {
        var path = projectileStack.GetItem().Id.Path;
        switch (path)
        {
            case "spectral_arrow":
            {
                var arrow = new SpectralArrow(EntityTypes.SPECTRAL_ARROW);
                arrow.SetOwner(shooter);
                return arrow;
            }
            case "tipped_arrow":
            {
                var arrow = new Arrow(EntityTypes.ARROW);
                arrow.SetOwner(shooter);
                if (projectileStack.Get<object>(DataComponents.POTION_CONTENTS) is PotionContents contents)
                {
                    foreach (var effect in contents.GetAllEffects())
                        arrow.AddEffect(new MobEffectInstance(effect));
                }
                return arrow;
            }
            case "firework_rocket":
                return new FireworkRocketEntity(EntityTypes.FIREWORK_ROCKET, projectileStack, shooter,
                    shooter.Pos.X, shooter.Pos.Y + (shooter is LivingEntity living ? living.EyeHeight : 1.62) - 0.15,
                    shooter.Pos.Z, shotAtAngle);
            case "arrow":
            {
                var arrow = new Arrow(EntityTypes.ARROW);
                arrow.SetOwner(shooter);
                return arrow;
            }
            default:
                return null;
        }
    }

    //ShootProjectile spawns and launches one projectile along the shooter's look vector
    public static bool ShootProjectile(ServerLevel level, Projectile projectile, Player shooter, float power,
        float uncertainty)
    {
        if (projectile is not FireworkRocketEntity)
        {
            projectile.Pos = new Vec3(shooter.Pos.X, shooter.Pos.Y + shooter.EyeHeight - 0.1, shooter.Pos.Z);
            projectile.SetOwner(shooter);
        }
        var look = shooter.GetViewVector(1f);
        projectile.Shoot(look.X, look.Y, look.Z, power, uncertainty);
        level.AddEntity(projectile);
        return true;
    }

    //GetPowerForTime bow charge curve, maps to vanilla BowItem.getPowerForTime
    public static float GetPowerForTime(int timeHeld)
    {
        var power = timeHeld / 20.0f;
        power = (power * power + power * 2.0f) / 3.0f;
        return power > 1.0f ? 1.0f : power;
    }
}

//BowItem bow, maps to vanilla net.minecraft.world.item.BowItem
public sealed class BowItem(string name) : ProjectileWeaponItem(name)
{
    private DataComponentMap? _components;
    public override DataComponentMap Components
        => _components ??= DataComponentMap.Builder()
            .Set<object>(DataComponents.MAX_DAMAGE, 384)
            .Build();

    public override Predicate<ItemStack> GetAllSupportedProjectiles() => ArrowOnly;

    public override int GetDefaultProjectileRange() => 15;

    public override InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
    {
        var ammo = FindProjectile(player, GetAllSupportedProjectiles());
        if (!ammo.IsEmpty() || player.HasInfiniteMaterials()) return InteractionResult.Consume;
        return InteractionResult.Fail;
    }

    public override bool ReleaseUsing(ServerLevel level, Player player, ItemStack stack, int remainingTicks)
    {
        var ammo = FindProjectile(player, GetAllSupportedProjectiles());
        if (ammo.IsEmpty() && !player.HasInfiniteMaterials()) return false;
        var timeHeld = GetUseDuration(stack, player) - remainingTicks;
        var power = GetPowerForTime(timeHeld);
        if (power < 0.1f) return false;
        var projectileStack = ammo.IsEmpty() ? new ItemStack(BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("arrow"))!.BuiltInRegistryHolder, 1, DataComponentPatch.Empty)
            : TakeProjectile(ammo, player);
        if (CreateProjectileFor(level, projectileStack, player) is not { } projectile) return false;
        ShootProjectile(level, projectile, player, power * 3.0f, 1.0f);
        var pitch = 1.0f / (level.Random.NextFloat() * 0.4f + 1.2f) + power * 0.5f;
        level.PlaySound(SoundEvents.ArrowShoot, SoundSource.Players, player.BlockPosition(), 1.0f, pitch);
        ItemUtils.HurtAndBreak(stack, 1, player);
        if (player is ServerPlayer serverPlayer)
        {
            serverPlayer.AwardStat(NacreCraft.Game.Stats.Stats.ItemUsed.Get(this));
            serverPlayer.ContainerMenu?.BroadcastChanges();
        }
        return true;
    }
}

//CrossbowItem crossbow, maps to vanilla net.minecraft.world.item.CrossbowItem
//Charge for 25 ticks to load one arrow or firework; using a charged crossbow fires the loaded projectile immediately
public sealed class CrossbowItem(string name) : ProjectileWeaponItem(name)
{
    public const int ChargeTicks = 25;
    private DataComponentMap? _components;

    public override DataComponentMap Components
        => _components ??= DataComponentMap.Builder()
            .Set<object>(DataComponents.MAX_DAMAGE, 465)
            .Set<object>(DataComponents.CHARGED_PROJECTILES, ChargedProjectiles.Empty)
            .Build();

    public override Predicate<ItemStack> GetAllSupportedProjectiles() => ArrowOnly;

    public override Predicate<ItemStack> GetSupportedHeldProjectiles() => ArrowOrFirework;

    public override int GetDefaultProjectileRange() => 8;

    public override ItemUseAnimation GetUseAnimation(ItemStack stack) => ItemUseAnimation.Crossbow;

    private static ChargedProjectiles GetCharged(ItemStack stack)
        => stack.Get<object>(DataComponents.CHARGED_PROJECTILES) as ChargedProjectiles
           ?? ChargedProjectiles.Empty;

    public static bool IsCharged(ItemStack stack) => GetCharged(stack).Items.Count > 0;

    public override InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
    {
        if (IsCharged(stack))
        {
            PerformShooting(level, player, hand, stack);
            return InteractionResult.Consume;
        }
        var ammo = FindProjectile(player, ArrowOrFirework);
        if (!ammo.IsEmpty() || player.HasInfiniteMaterials()) return InteractionResult.Consume;
        return InteractionResult.Fail;
    }

    public override void OnUseTick(ServerLevel level, LivingEntity user, ItemStack stack, int remainingTicks)
    {
        if (user is not Player player) return;
        var elapsed = GetUseDuration(stack, player) - remainingTicks;
        var position = player.BlockPosition();
        if (elapsed == 5)
            level.PlaySound(SoundEvents.CrossbowLoadingStart, SoundSource.Players, position, 0.5f, 1f);
        else if (elapsed == 12)
            level.PlaySound(SoundEvents.CrossbowLoadingMiddle, SoundSource.Players, position, 0.5f, 1f);
        if (elapsed < ChargeTicks || IsCharged(stack)) return;
        if (!TryLoadProjectiles(player, stack)) return;
        level.PlaySound(SoundEvents.CrossbowLoadingEnd, SoundSource.Players, position, 1.0f,
            1.0f / (level.Random.NextFloat() * 0.5f + 1.0f) + 0.2f);
        if (player is ServerPlayer serverPlayer) serverPlayer.ContainerMenu?.BroadcastChanges();
    }

    public override int GetUseDuration(ItemStack stack, LivingEntity user) => 72000;

    public override bool ReleaseUsing(ServerLevel level, Player player, ItemStack stack, int remainingTicks)
    {
        var elapsed = GetUseDuration(stack, player) - remainingTicks;
        return elapsed >= ChargeTicks && IsCharged(stack);
    }

    private static bool TryLoadProjectiles(Player player, ItemStack stack)
    {
        var ammo = FindProjectile(player, ArrowOrFirework);
        if (ammo.IsEmpty() && !player.HasInfiniteMaterials()) return false;
        var projectileStack = ammo.IsEmpty()
            ? new ItemStack(BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("arrow"))!.BuiltInRegistryHolder, 1, DataComponentPatch.Empty)
            : TakeProjectile(ammo, player);
        if (projectileStack.IsEmpty()) return false;
        stack.Set<object>(DataComponents.CHARGED_PROJECTILES,
            ChargedProjectiles.Of(ItemStackTemplateExtensions.FromNonEmptyStack(projectileStack)));
        return true;
    }

    private void PerformShooting(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
    {
        var charged = GetCharged(stack);
        if (charged.Items.Count == 0) return;
        stack.Set<object>(DataComponents.CHARGED_PROJECTILES, ChargedProjectiles.Empty);
        var sound = SoundEvents.CrossbowShoot;
        var index = 0;
        foreach (var template in charged.Items)
        {
            var projectileStack = template.Create();
            var firework = projectileStack.GetItem().Id.Path == "firework_rocket";
            if (CreateProjectileFor(level, projectileStack, player, firework) is not { } projectile) continue;
            var power = firework ? 1.6f : 3.15f;
            ShootProjectile(level, projectile, player, power, 1.0f);
            if (projectile is AbstractArrow arrow)
            {
                //Crossbow projectiles use the dedicated hit sound in vanilla; the arrow entity has no custom sound field, so keep the shot sound generic
                _ = arrow;
            }
            ItemUtils.HurtAndBreak(stack, firework ? 3 : 1, player);
            if (stack.IsEmpty()) break;
            index++;
        }
        level.PlaySound(sound, SoundSource.Players, player.BlockPosition(), 1.0f,
            1.0f / (level.Random.NextFloat() * 0.5f + 1.8f) + (index > 1 ? 0.63f : 0f));
        if (player is ServerPlayer serverPlayer)
        {
            serverPlayer.AwardStat(NacreCraft.Game.Stats.Stats.ItemUsed.Get(this));
            serverPlayer.ContainerMenu?.BroadcastChanges();
        }
    }
}
