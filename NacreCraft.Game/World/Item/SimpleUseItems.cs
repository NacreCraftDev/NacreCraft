using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Food;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Items;

//BottleItem a glass bottle, maps to vanilla net.minecraft.world.item.BottleItem
//Water is detected at the player's feet cell instead of the vanilla fluid ray
public sealed class BottleItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
    {
        if (!level.GetFluidState(player.BlockPosition()).IsWater) return InteractionResult.Pass;
        var potionItem = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("potion"));
        if (potionItem is null) return InteractionResult.Pass;
        stack.Shrink(1);
        var result = PotionContents.CreateItemStack(potionItem, Potions.WATER);
        if (stack.IsEmpty()) player.SetItemInHand(hand, result);
        else player.Inventory.Add(result);
        return InteractionResult.SuccessServer;
    }
}

//PotionItem a drinkable potion, maps to vanilla net.minecraft.world.item.PotionItem
//Drinking effects are not applied yet; Use consumes the action
public sealed class PotionItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
        => InteractionResult.Consume;

    public int GetUseDuration(ItemStack stack, LivingEntity user) => 32;

    public ItemUseAnimation GetUseAnimation(ItemStack stack) => ItemUseAnimation.Drink;
}

//EnderEyeItem an eye of ender, maps to vanilla net.minecraft.world.item.EnderEyeItem
//Thrown toward the look direction without a stronghold target
public sealed class EnderEyeItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
    {
        var eye = new EyeOfEnder(EntityTypes.EYE_OF_ENDER)
        {
            Pos = new Vec3(player.Pos.X, player.Pos.Y + player.EyeHeight - 0.1, player.Pos.Z),
            Level = level,
        };
        var look = LookVector(player);
        eye.Velocity = look.Multiply(0.7);
        level.AddEntity(eye);
        stack.Shrink(1);
        return InteractionResult.SuccessServer;
    }

    private static Vec3 LookVector(Player player)
    {
        var yaw = player.YRot * (Math.PI / 180.0);
        var pitch = player.XRot * (Math.PI / 180.0);
        return new Vec3(-Math.Sin(yaw) * Math.Cos(pitch), -Math.Sin(pitch), Math.Cos(yaw) * Math.Cos(pitch));
    }
}

//EnderpearlItem an ender pearl, maps to vanilla net.minecraft.world.item.EnderpearlItem
//The class name keeps vanilla's lowercase p; the older EnderPearlItem stays for compatibility
public sealed class EnderpearlItem(string name) : ProjectileItemBase(name)
{
    protected override Projectile CreateProjectile() => new ThrownEnderpearl(EntityTypes.ENDER_PEARL);
}

//FishingRodItem a fishing rod, maps to vanilla net.minecraft.world.item.FishingRodItem
//Casting spawns a bobber; reeling and durability are not ported
public sealed class FishingRodItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
    {
        var hook = new FishingHook(EntityTypes.FISHING_BOBBER, player, 0, 0) { Level = level };
        level.AddEntity(hook);
        return InteractionResult.SuccessServer;
    }
}

//FoodOnAStickItem food on a stick, maps to vanilla net.minecraft.world.item.FoodOnAStickItem
//Eating uses one durability when not creative; the boost path is not ported
public sealed class FoodOnAStickItem(string name, FoodProperties food, int maxDamage) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public FoodProperties Food => food;

    public int MaxDamage => maxDamage;

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
    {
        player.Eat(food);
        if (player.GameMode != NacreCraft.Game.World.Level.GameType.Creative.Id) stack.Shrink(1);
        return InteractionResult.SuccessServer;
    }
}
