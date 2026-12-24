using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items.Enchanting;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Level.Block.Dispenser;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;
using ChatComponent = NacreCraft.Network.Chat.Component;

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
    public override int GetDefaultMaxStackSize() => 1;

    protected override Projectile CreateProjectile() => new ThrownSplashPotion(EntityTypes.SPLASH_POTION);
}

//LingeringPotionItem lingering potion, maps to vanilla net.minecraft.world.item.LingeringPotionItem
public sealed class LingeringPotionItem(string name) : ThrowablePotionItem(name)
{
    public override int GetDefaultMaxStackSize() => 1;

    protected override Projectile CreateProjectile() => new ThrownLingeringPotion(EntityTypes.LINGERING_POTION);
}

//SpectralArrowItem spectral arrow, maps to vanilla net.minecraft.world.item.SpectralArrowItem
public sealed class SpectralArrowItem(string name) : ProjectileItemBase(name)
{
    protected override Projectile CreateProjectile() => new SpectralArrow(EntityTypes.SPECTRAL_ARROW);

    public override AbstractArrow CreateArrow(ServerLevel level, ItemStack stack, LivingEntity owner,
        ItemStack firedFromWeapon)
    {
        var arrow = new SpectralArrow(EntityTypes.SPECTRAL_ARROW);
        arrow.SetOwner(owner);
        arrow.Pos = new Vec3(owner.Pos.X, owner.Pos.Y + owner.EyeHeight - 0.1, owner.Pos.Z);
        return arrow;
    }

    public override Projectile AsProjectile(Vec3 position, ItemStack stack)
    {
        var arrow = new SpectralArrow(EntityTypes.SPECTRAL_ARROW);
        arrow.Pos = position;
        return arrow;
    }
}

//TippedArrowItem tipped arrow, maps to vanilla net.minecraft.world.item.TippedArrowItem
public sealed class TippedArrowItem(string name) : ProjectileItemBase(name)
{
    private DataComponentMap? _components;

    public override DataComponentMap Components
        => _components ??= DataComponentMap.Builder()
            .Set<object>(DataComponents.POTION_CONTENTS, new PotionContents(
                Optional<Holder<NacreCraft.Registry.Potion>>.Of(Potions.POISON), Optional<int>.Empty(),
                Array.Empty<MobEffectInstance>(), Optional<string>.Empty()))
            .Set<object>(DataComponents.POTION_DURATION_SCALE, 0.125f)
            .Build();

    protected override Projectile CreateProjectile() => new Arrow(EntityTypes.ARROW);

    public override AbstractArrow CreateArrow(ServerLevel level, ItemStack stack, LivingEntity owner,
        ItemStack firedFromWeapon)
    {
        var arrow = new Arrow(EntityTypes.ARROW);
        arrow.SetOwner(owner);
        arrow.Pos = new Vec3(owner.Pos.X, owner.Pos.Y + owner.EyeHeight - 0.1, owner.Pos.Z);
        if (stack.Get<object>(DataComponents.POTION_CONTENTS) is PotionContents contents)
            foreach (var effect in contents.GetAllEffects())
                arrow.AddEffect(new MobEffectInstance(effect));
        return arrow;
    }

    public ChatComponent GetName(ItemStack stack)
    {
        if (stack.Get<object>(DataComponents.POTION_CONTENTS) is PotionContents contents)
        {
            var suffix = contents.CustomName.IsPresent
                ? contents.CustomName.Get()
                : contents.Potion.IsPresent && contents.Potion.Get().Value is NacreCraft.Game.World.Effect.Potion potion
                    ? potion.Name
                    : "empty";
            return ChatComponent.Translatable(DescriptionId + ".effect." + suffix);
        }
        if (stack.Get<object>(DataComponents.CUSTOM_NAME) is ChatComponent custom) return custom;
        return ChatComponent.Translatable(DescriptionId);
    }
}

//TridentItem thrown trident, maps to vanilla net.minecraft.world.item.TridentItem
//Holding use charges a throw; releasing after ten ticks throws the trident or launches a riptide spin attack when enchanted
public sealed class TridentItem(string name) : ProjectileItemBase(name), IItemBehaviour
{
    public const int ThrowThresholdTime = 10;
    public const int UseDuration = 72000;
    public const float ProjectileShootPower = 2.5f;

    private DataComponentMap? _components;

    public override int GetDefaultMaxStackSize() => 1;

    public override DataComponentMap Components
        => _components ??= DataComponentMap.Builder().Set<object>(DataComponents.MAX_DAMAGE, 250).Build();

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
    {
        if (NextDamageWillBreak(stack)) return InteractionResult.Fail;
        var spinStrength = EnchantmentHelper.GetTridentSpinAttackStrength(stack, player);
        if (spinStrength > 0.0f && !player.IsInWaterOrRain(level)) return InteractionResult.Fail;
        if (player is ServerPlayer serverPlayer) serverPlayer.StartUsingItem(hand);
        return InteractionResult.Consume;
    }

    public int GetUseDuration(ItemStack stack, LivingEntity user) => UseDuration;

    public ItemUseAnimation GetUseAnimation(ItemStack stack) => ItemUseAnimation.Trident;

    public bool ReleaseUsing(ServerLevel level, Player player, ItemStack stack, int remainingTicks)
    {
        var timeHeld = UseDuration - remainingTicks;
        if (timeHeld < ThrowThresholdTime) return false;
        var spinStrength = EnchantmentHelper.GetTridentSpinAttackStrength(stack, player);
        if (spinStrength > 0.0f && (!player.IsInWaterOrRain(level) || player.IsPassenger)) return false;
        if (NextDamageWillBreak(stack)) return false;
        if (player is ServerPlayer serverPlayer)
            serverPlayer.AwardStat(NacreCraft.Game.Stats.Stats.ItemUsed.Get(this));
        ItemUtils.HurtAndBreak(stack, 1, player);
        var (xd, yd, zd) = ViewDirection(player);
        if (spinStrength > 0.0f)
        {
            player.Push(new Vec3(xd, yd, zd).Multiply(spinStrength));
            player.StartAutoSpinAttack(20, 8.0f, stack);
            if (player.OnGround) player.Move(new Vec3(0.0, 1.1999999284744263, 0.0));
            level.PlaySound(SoundEvents.TridentThrow, SoundSource.Players, player.BlockPosition(), 1.0f, 1.0f);
            return true;
        }
        var trident = new ThrownTrident(EntityTypes.TRIDENT, player, stack.CopyWithCount(1))
        {
            Level = level,
            Pos = new Vec3(player.Pos.X, player.Pos.Y + player.EyeHeight - 0.1, player.Pos.Z),
        };
        trident.Shoot(xd, yd, zd, ProjectileShootPower, 1.0f);
        level.AddEntity(trident);
        level.PlaySound(SoundEvents.TridentThrow, SoundSource.Players, player.BlockPosition(), 1.0f, 1.0f);
        if (!player.HasInfiniteMaterials()) stack.Shrink(1);
        return true;
    }

    protected override Projectile CreateProjectile() => new ThrownTrident(EntityTypes.TRIDENT);

    public override DispenseConfig CreateDispenseConfig() => new(
        (source, direction) => Blocks.DispenserBlock.GetDispensePosition(source, 0.5, new Vec3(0.0, 0.1, 0.0)),
        6.0f,
        1.1f,
        null);

    private static (double X, double Y, double Z) ViewDirection(Player player)
    {
        var yawRad = player.YRot * 0.017453292f;
        var pitchRad = player.XRot * 0.017453292f;
        return (-Mth.Sin(yawRad) * Mth.Cos(pitchRad), -Mth.Sin(pitchRad),
            Mth.Cos(yawRad) * Mth.Cos(pitchRad));
    }

    //NextDamageWillBreak whether one more durability point destroys the trident, maps to vanilla nextDamageWillBreak
    private static bool NextDamageWillBreak(ItemStack stack)
    {
        if (stack.Get<object>(DataComponents.MAX_DAMAGE) is not int maxDamage) return false;
        var damage = stack.Get<object>(DataComponents.DAMAGE) is int current ? current : 0;
        return damage + 1 >= maxDamage;
    }
}
