using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Food;
using NacreCraft.Game.World.Level.Block;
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
//Drinking applies the potion contents effects and leaves an empty glass bottle; water bottles convert dirt to mud
public sealed class PotionItem(string name) : Item, IItemBehaviour
{
    private static readonly SoundEvent SplashSound = new(Identifier.WithDefaultNamespace("entity.generic.splash"));
    private static readonly SoundEvent EmptySound = new(Identifier.WithDefaultNamespace("item.bottle.empty"));

    public override Identifier Id => Identifier.WithDefaultNamespace(name);
    public override int GetDefaultMaxStackSize() => 1;

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
        => InteractionResult.Consume;

    public int GetUseDuration(ItemStack stack, LivingEntity user) => 32;

    public ItemUseAnimation GetUseAnimation(ItemStack stack) => ItemUseAnimation.Drink;

    public ItemStack FinishUsing(ServerLevel level, Player player, ItemStack stack)
    {
        var contents = stack.Get<object>(DataComponents.POTION_CONTENTS) as PotionContents ?? PotionContents.Empty;
        foreach (var effect in contents.GetAllEffects()) player.AddEffect(new MobEffectInstance(effect));
        if (!player.HasInfiniteMaterials())
        {
            stack.Shrink(1);
            if (stack.IsEmpty())
            {
                var bottle = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("glass_bottle"));
                return bottle is null ? ItemStack.Empty
                    : new ItemStack(bottle.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
            }
        }
        return stack;
    }

    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack)
    {
        if (face == Direction.Down || level.GetBlockState(pos) is not { } state) return InteractionResult.Pass;
        var path = state.Owner.Id.Path;
        if (path is not ("dirt" or "coarse_dirt" or "rooted_dirt")) return InteractionResult.Pass;
        var contents = stack.Get<object>(DataComponents.POTION_CONTENTS) as PotionContents
                       ?? PotionContents.Empty;
        if (!contents.Is(Potions.WATER)) return InteractionResult.Pass;
        if (!Blocks.TryGetBlock("mud", out var mud)) return InteractionResult.Pass;
        level.PlaySound(SplashSound, SoundSource.Blocks, pos, 1f, 1f);
        level.PlaySound(EmptySound, SoundSource.Blocks, pos, 1f, 1f);
        level.GameEvent(player, GameEvent.FluidPlace, pos);
        level.SetBlock(pos, mud.DefaultBlockState, NacreCraft.Storage.Updates.BlockUpdateFlags.All);
        var glass = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("glass_bottle"));
        if (glass is not null)
        {
            var result = ItemUtils.CreateFilledResult(stack, player,
                new ItemStack(glass.BuiltInRegistryHolder, 1, DataComponentPatch.Empty));
            player.SetItemInHand(hand, result);
        }
        return InteractionResult.SuccessServer;
    }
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
    public override int GetDefaultMaxStackSize() => 16;

    protected override Projectile CreateProjectile() => new ThrownEnderpearl(EntityTypes.ENDER_PEARL);
}

//FishingRodItem a fishing rod, maps to vanilla net.minecraft.world.item.FishingRodItem
//Casting spawns a fishing bobber; using again reels the owner's bobber in and damages the rod
public sealed class FishingRodItem(string name) : Item, IItemBehaviour
{
    private static readonly SoundEvent ThrowSound = new(Identifier.WithDefaultNamespace("entity.fishing_bobber.throw"));
    private static readonly SoundEvent RetrieveSound = new(Identifier.WithDefaultNamespace("entity.fishing_bobber.retrieve"));
    private DataComponentMap? _components;

    public override Identifier Id => Identifier.WithDefaultNamespace(name);
    public override int GetDefaultMaxStackSize() => 1;
    public override DataComponentMap Components
        => _components ??= DataComponentMap.Builder().Set<object>(DataComponents.MAX_DAMAGE, 64).Build();

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
    {
        var existing = level.GetAllEntities().OfType<FishingHook>()
            .FirstOrDefault(hook => ReferenceEquals(hook.GetPlayerOwner(), player));
        if (existing is not null)
        {
            var damage = existing.Retrieve(stack);
            if (damage > 0) ItemUtils.HurtAndBreak(stack, damage, player);
            level.PlaySound(RetrieveSound, SoundSource.Neutral, player.BlockPosition(), 1f, 0.4f / (level.Random.NextFloat() * 0.4f + 0.8f));
            return InteractionResult.SuccessServer;
        }
        level.PlaySound(ThrowSound, SoundSource.Neutral, player.BlockPosition(), 0.5f, 0.4f / (level.Random.NextFloat() * 0.4f + 0.8f));
        var frog = new FishingHook(EntityTypes.FISHING_BOBBER, player, 0, 0) { Level = level };
        level.AddEntity(frog);
        if (player is ServerPlayer serverPlayer)
            serverPlayer.AwardStat(NacreCraft.Game.Stats.Stats.ItemUsed.Get(this));
        return InteractionResult.SuccessServer;
    }
}

//FoodOnAStickItem food on a stick, maps to vanilla net.minecraft.world.item.FoodOnAStickItem
//Using while riding the matching ItemSteerable entity boosts it and damages the stick, breaking into a fishing rod
public sealed class FoodOnAStickItem(string name, EntityType<object> canInteractWith, int consumeItemDamage,
    int maxDamage) : Item, IItemBehaviour
{
    private DataComponentMap? _components;
    public override Identifier Id => Identifier.WithDefaultNamespace(name);
    public override int GetDefaultMaxStackSize() => 1;
    public override DataComponentMap Components
        => _components ??= DataComponentMap.Builder().Set<object>(DataComponents.MAX_DAMAGE, maxDamage).Build();

    public EntityType<object> CanInteractWith => canInteractWith;
    public int ConsumeItemDamage => consumeItemDamage;

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
    {
        if (player.IsPassenger && player.Vehicle is { } vehicle
            && ReferenceEquals(vehicle.Type, canInteractWith)
            && vehicle is ItemSteerable steerable && steerable.Boost())
        {
            var broke = ItemUtils.HurtAndBreak(stack, consumeItemDamage, player);
            if (broke)
            {
                var rod = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("fishing_rod"));
                if (rod is not null)
                    player.SetItemInHand(hand, new ItemStack(rod.BuiltInRegistryHolder, 1, DataComponentPatch.Empty));
            }
            if (player is ServerPlayer sp)
                sp.AwardStat(NacreCraft.Game.Stats.Stats.ItemUsed.Get(this));
            return InteractionResult.SuccessServer;
        }
        if (player is ServerPlayer serverPlayer)
            serverPlayer.AwardStat(NacreCraft.Game.Stats.Stats.ItemUsed.Get(this));
        return InteractionResult.Pass;
    }
}
