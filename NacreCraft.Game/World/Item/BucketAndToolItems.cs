using NacreCraft.Codec;
using NacreCraft.Game.Advancements.Triggers;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Food;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Registry;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;

namespace NacreCraft.Game.World.Items;

//BucketItem a fluid bucket, maps to vanilla net.minecraft.world.item.BucketItem
//Right-clicking a block places the fluid or picks up the fluid through BucketPickup; the empty bucket result is handled by ItemUtils
public class BucketItem(string name, Fluid content) : Item, IItemBehaviour, DispensibleContainerItem
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public override int GetDefaultMaxStackSize() => content.IsEmpty ? 16 : 1;

    public Fluid Content => content;

    //CanPickupFluid whether an empty bucket may pick up a fluid in the clicked cell; mob buckets reuse the empty bucket item but never pick up fluid
    protected virtual bool CanPickupFluid => true;

    //CraftingRemainder filled buckets return an empty bucket, maps to the vanilla bucket item properties
    public override Item? CraftingRemainder
        => content.IsEmpty ? null : BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("bucket"));

    //Use handles a bucket use in the air: an empty bucket picks up a fluid from the targeted block and a filled bucket pours it out
    //Maps to vanilla BucketItem.use's ray trace and fluid placement branches
    public virtual InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
    {
        if (level is not PersistentServerLevel persistent) return InteractionResult.Pass;
        var from = player.GetEyePosition();
        var reach = player.GetAttributeValue(EntityAttributes.BlockInteractionRange);
        var view = player.GetViewVector(1f);
        var to = new Vec3(from.X + view.X * reach, from.Y + view.Y * reach, from.Z + view.Z * reach);
        if (ServerBlockRaycast.Clip(persistent, from, to) is not { } hit) return InteractionResult.Pass;
        var pos = hit.BlockPos;
        if (level.GetBlockState(pos) is not { } clicked) return InteractionResult.Pass;

        if (content.IsEmpty && CanPickupFluid)
        {
            if (clicked.Owner is not BucketPickup pickup) return InteractionResult.Pass;
            var taken = pickup.PickupBlock(player, persistent, pos, clicked);
            if (taken.IsEmpty()) return InteractionResult.Pass;
            PlayPickupSound(pickup, player);
            level.GameEvent(player, GameEvent.FluidPickup, pos);
            return InteractionResult.SuccessServer.HeldItemTransformedTo(
                ItemUtils.CreateFilledResult(stack, player, taken));
        }

        //A LiquidBlockContainer receives source water in place; other blocks place into the adjacent cell
        var placePos = clicked.Owner is LiquidBlockContainer && ReferenceEquals(content, Fluids.Water)
            ? pos
            : pos.Offset(hit.Direction);
        if (!EmptyContents(player, persistent, placePos, hit)) return InteractionResult.Pass;
        CheckExtraContent(player, persistent, stack, placePos);
        return InteractionResult.SuccessServer.HeldItemTransformedTo(
            ItemUtils.CreateFilledResult(stack, player, GetEmptySuccessItem()));
    }

    //UseOn places a filled bucket on the clicked face or picks up a fluid when the bucket is empty
    //The packet handler's ray trace path goes through Use; this keeps the direct block-click path complete as well
    public virtual InteractionResult UseOn(ServerLevel level, Player player, NacreCraft.Primitives.BlockPos pos,
        Direction face, InteractionHand hand, ItemStack stack)
    {
        if (content.IsEmpty && CanPickupFluid)
        {
            if (level.GetBlockState(pos) is not { } clicked || clicked.Owner is not BucketPickup pickup)
                return InteractionResult.Pass;
            var taken = pickup.PickupBlock(player, level, pos, clicked);
            if (taken.IsEmpty()) return InteractionResult.Pass;
            PlayPickupSound(pickup, player);
            level.GameEvent(player, GameEvent.FluidPickup, pos);
            return InteractionResult.SuccessServer.HeldItemTransformedTo(
                ItemUtils.CreateFilledResult(stack, player, taken));
        }
        var target = level.GetBlockState(pos) is { Owner: LiquidBlockContainer }
            && ReferenceEquals(content, Fluids.Water)
            ? pos
            : pos.Offset(face);
        if (!EmptyContents(player, level, target, new BlockHitResult(pos, face, Vec3.Zero, false)))
            return InteractionResult.Pass;
        CheckExtraContent(player, level, stack, target);
        return InteractionResult.SuccessServer.HeldItemTransformedTo(
            ItemUtils.CreateFilledResult(stack, player, GetEmptySuccessItem()));
    }

    //CheckExtraContent additional content spawned after an empty succeeds, maps to vanilla DispensibleContainerItem.checkExtraContent
    public virtual void CheckExtraContent(LivingEntity? user, ServerLevel level, ItemStack stack, BlockPos pos)
    {
    }

    //EmptyContents pours the bucket's fluid into the target cell, maps to vanilla BucketItem.emptyContents
    public virtual bool EmptyContents(LivingEntity? user, ServerLevel level, BlockPos pos, BlockHitResult? hitResult)
    {
        if (content is not FlowingFluid flowing) return false;
        if (level.GetBlockState(pos) is not { } blockState) return false;
        var mayReplace = blockState.Owner is BlockBehaviour behaviour
            && (behaviour.CanBeReplaced || blockState.Owner is LiquidBlock);
        var container = blockState.Owner as LiquidBlockContainer;
        var shift = user is Player player && player.IsSecondaryUseActive();
        var placeLiquid = mayReplace
            || (container is not null && container.CanPlaceLiquid(user, level, pos, blockState, content));
        var canPlaceInside = blockState.IsAir || (placeLiquid && (!shift || hitResult is null));
        if (!canPlaceInside)
        {
            if (hitResult is null) return false;
            return EmptyContents(user, level, hitResult.Value.BlockPos.Offset(hitResult.Value.Direction), null);
        }

        if (container is not null && ReferenceEquals(content, Fluids.Water))
        {
            container.PlaceLiquid(level, pos, blockState, flowing.GetSourceState(false));
            PlayEmptySound(user, level, pos);
            return true;
        }

        //Liquids are replaceable but are not destroyed first; vanilla only destroys non-liquid replaceable blocks
        if (mayReplace && !blockState.IsAir && blockState.FluidState.IsEmpty)
            level.BlockUpdateSink?.DestroyBlock(pos, true, BlockUpdateFlags.UpdateLimitDefault);
        var placed = level.SetBlock(pos, content.DefaultFluidState.CreateLegacyBlock(),
            BlockUpdateFlags.Neighbours | BlockUpdateFlags.Clients | BlockUpdateFlags.Immediate);
        if (placed || blockState.FluidState.IsSource)
        {
            PlayEmptySound(user, level, pos);
            return true;
        }
        return false;
    }

    //PlayPickupSound plays the block's pickup sound to the player, maps to vanilla player.playSound after pickupBlock
    private static void PlayPickupSound(BucketPickup pickup, Player player)
    {
        var sound = pickup.GetPickupSound();
        if (sound.IsPresent) player.PlaySound(sound.Get(), 1f, 1f);
    }

    //PlayEmptySound plays the bucket empty sound and posts the fluid place game event, maps to vanilla playEmptySound
    protected virtual void PlayEmptySound(LivingEntity? user, ServerLevel level, BlockPos pos)
    {
        var sound = content.Id.Path is "lava" or "flowing_lava"
            ? SoundEvents.BucketEmptyLava
            : SoundEvents.BucketEmpty;
        level.PlaySound(sound, SoundSource.Blocks, pos, 1f, 1f);
        level.GameEvent(user, GameEvent.FluidPlace, pos);
    }

    //GetEmptySuccessItem the empty bucket left after placing, maps to vanilla getEmptySuccessItem
    public static ItemStack GetEmptySuccessItem()
    {
        var empty = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("bucket"));
        return empty is null ? ItemStack.Empty : new ItemStack(empty.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
    }
}

//MobBucketItem a bucket carrying a mob, maps to vanilla net.minecraft.world.item.MobBucketItem
//Emptying places the fluid first, then spawns the mob carrying the bucket's entity data and variant components
public sealed class MobBucketItem(string name, EntityType<object> type, Fluid content, SoundEvent emptySound,
    FoodProperties? food = null)
    : BucketItem(name, content)
{
    private DataComponentMap? _components;

    public EntityType<object> EntityType => type;

    public SoundEvent EmptySound => emptySound;

    public override int GetDefaultMaxStackSize() => 1;

    public override Item? CraftingRemainder => null;

    public override DataComponentMap Components => _components ??= BuildComponents();

    private DataComponentMap BuildComponents()
    {
        var builder = DataComponentMap.Builder().Set<object>(DataComponents.BUCKET_ENTITY_DATA, CustomData.Empty);
        if (food is not null) builder.Set<object>(DataComponents.FOOD, food);
        return builder.Build();
    }

    //CanPickupFluid mob buckets never pick up fluid; the sulfur cube bucket holds no fluid at all
    protected override bool CanPickupFluid => false;

    //EmptyContents for a fluid mob bucket places the fluid; an empty-content mob bucket only plays its empty sound
    public override bool EmptyContents(LivingEntity? user, ServerLevel level, BlockPos pos, BlockHitResult? hitResult)
    {
        if (Content.IsEmpty)
        {
            PlayEmptySound(user, level, pos);
            return true;
        }
        return base.EmptyContents(user, level, pos, hitResult);
    }

    //CheckExtraContent spawns the mob and posts the entity place game event, maps to vanilla MobBucketItem.checkExtraContent
    public override void CheckExtraContent(LivingEntity? user, ServerLevel level, ItemStack stack, BlockPos pos)
    {
        Spawn(level, stack, pos);
        level.GameEvent(user, GameEvent.EntityPlace, pos);
    }

    //Spawn creates the mob, applies the bucket's implicit components, loads the bucket entity tag, marks it from-bucket and adds it
    private void Spawn(ServerLevel level, ItemStack itemStack, BlockPos pos)
    {
        if (type.Create(level) is not Mob mob) return;
        mob.Pos = new Vec3(pos.X + 0.5, pos.Y, pos.Z + 0.5);
        mob.ApplyImplicitComponents(itemStack);
        if (mob is Bucketable bucketable)
        {
            var entityData = itemStack.Get(DataComponents.BUCKET_ENTITY_DATA) as CustomData ?? CustomData.Empty;
            bucketable.LoadFromBucketTag(entityData.CopyTag());
            bucketable.SetFromBucket(true);
        }
        level.AddEntity(mob);
        mob.PlayAmbientSound();
    }

    //PlayEmptySound plays the bucket's own empty sound rather than the fluid empty sound, maps to vanilla MobBucketItem.playEmptySound
    protected override void PlayEmptySound(LivingEntity? user, ServerLevel level, BlockPos pos)
        => level.PlaySound(emptySound, SoundSource.Neutral, pos, 1f, 1f);
}

//SolidBucketItem a bucket holding a block, maps to vanilla net.minecraft.world.item.SolidBucketItem
//Placement uses the block item path; emptying through a dispenser places the same block into an empty cell in front
public sealed class SolidBucketItem(string name, NacreCraft.Registry.Block content)
    : BlockItem(name, content), DispensibleContainerItem
{
    //EmptyContents places the stored block into an empty cell in world bounds, maps to vanilla SolidBucketItem.emptyContents
    public bool EmptyContents(LivingEntity? user, ServerLevel level, BlockPos pos, BlockHitResult? hitResult)
    {
        if (!IsInWorldBounds(level, pos)) return false;
        if (level.GetBlockState(pos) is not { } state || !state.IsAir) return false;
        if (!level.SetBlock(pos, content.DefaultBlockState, BlockUpdateFlags.All)) return false;
        level.PlaySound(SoundEvents.BucketEmptyPowderSnow, SoundSource.Blocks, pos, 1f, 1f);
        level.GameEvent(user, GameEvent.FluidPlace, pos);
        return true;
    }

    //IsInWorldBounds whether the position lies inside the build limits and horizontal world bounds, maps to vanilla Level.isInWorldBounds
    private static bool IsInWorldBounds(ServerLevel level, BlockPos pos)
        => pos.Y >= level.MinBuildHeight && pos.Y < level.MaxBuildHeight
            && pos.X >= -30000000 && pos.Z >= -30000000
            && pos.X < 30000000 && pos.Z < 30000000;
}

//AxeItem an axe, maps to vanilla net.minecraft.world.item.AxeItem
//UseOn strips bark, scrapes oxidation and removes wax from copper, copying matching block properties and damaging the axe
public sealed class AxeItem(string name, ToolMaterial material) : Item, IItemBehaviour
{
    private static readonly Dictionary<string, string> Strippables = new(StringComparer.Ordinal)
    {
        ["oak_wood"] = "stripped_oak_wood", ["oak_log"] = "stripped_oak_log",
        ["spruce_wood"] = "stripped_spruce_wood", ["spruce_log"] = "stripped_spruce_log",
        ["birch_wood"] = "stripped_birch_wood", ["birch_log"] = "stripped_birch_log",
        ["jungle_wood"] = "stripped_jungle_wood", ["jungle_log"] = "stripped_jungle_log",
        ["acacia_wood"] = "stripped_acacia_wood", ["acacia_log"] = "stripped_acacia_log",
        ["dark_oak_wood"] = "stripped_dark_oak_wood", ["dark_oak_log"] = "stripped_dark_oak_log",
        ["pale_oak_wood"] = "stripped_pale_oak_wood", ["pale_oak_log"] = "stripped_pale_oak_log",
        ["cherry_wood"] = "stripped_cherry_wood", ["cherry_log"] = "stripped_cherry_log",
        ["mangrove_wood"] = "stripped_mangrove_wood", ["mangrove_log"] = "stripped_mangrove_log",
        ["warped_hyphae"] = "stripped_warped_hyphae", ["warped_stem"] = "stripped_warped_stem",
        ["crimson_hyphae"] = "stripped_crimson_hyphae", ["crimson_stem"] = "stripped_crimson_stem",
        ["bamboo_block"] = "stripped_bamboo_block",
    };

    private DataComponentMap? _components;
    public override Identifier Id => Identifier.WithDefaultNamespace(name);
    public override int GetDefaultMaxStackSize() => 1;
    public override DataComponentMap Components
        => _components ??= DataComponentMap.Builder().Set<object>(DataComponents.MAX_DAMAGE, material.Durability).Build();
    public ToolMaterial Material => material;

    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack)
    {
        if (level.GetBlockState(pos) is not { } state) return InteractionResult.Pass;
        var next = EvaluateNewState(level, pos, player, state);
        if (next is null) return InteractionResult.Pass;
        if (player is ServerPlayer serverPlayer)
            CriteriaTriggers.ItemUsedOnBlock.Trigger(serverPlayer, pos, stack);
        level.SetBlock(pos, next.Value, BlockUpdateFlags.All);
        level.GameEvent(player, GameEvent.BlockChange, pos);
        ItemUtils.HurtAndBreak(stack, 1, player);
        return InteractionResult.SuccessServer;
    }

    //EvaluateNewState checks stripping, oxidation scraping and wax removal in vanilla AxeItem order
    private static BlockState? EvaluateNewState(ServerLevel level, BlockPos pos, Player player, BlockState state)
    {
        if (Strippables.TryGetValue(state.Owner.Id.Path, out var strippedPath)
            && Blocks.TryGetBlock(strippedPath, out var stripped))
        {
            level.PlaySound(SoundEvents.AxeStrip, SoundSource.Blocks, pos, 1f, 1f);
            return CopyMatchingProperties(state, stripped.DefaultBlockState);
        }
        var previous = WeatheringCopper.GetPrevious(state);
        if (previous.IsPresent)
        {
            level.LevelEvent(3005, pos, 0);
            level.PlaySound(SoundEvents.AxeScrape, SoundSource.Blocks, pos, 1f, 1f);
            return previous.Get();
        }
        var path = state.Owner.Id.Path;
        if (path.StartsWith("waxed_", StringComparison.Ordinal)
            && Blocks.TryGetBlock(path["waxed_".Length..], out var unwaxed))
        {
            level.LevelEvent(3004, pos, 0);
            level.PlaySound(SoundEvents.AxeWaxOff, SoundSource.Blocks, pos, 1f, 1f);
            return CopyMatchingProperties(state, unwaxed.DefaultBlockState);
        }
        return null;
    }

    //CopyMatchingProperties copies values of properties with the same name and value type onto the target state
    internal static BlockState CopyMatchingProperties(BlockState source, BlockState target)
    {
        foreach (var binding in source.GetValues())
        {
            var property = target.GetProperties().FirstOrDefault(p => p.Name == binding.Property.Name);
            if (property is null || property.ValueClass != binding.Property.ValueClass) continue;
            target = target.SetValue(property, binding.Value);
        }
        return target;
    }
}

//HoeItem a hoe, maps to vanilla net.minecraft.world.item.HoeItem
//UseOn tills dirt/grass into farmland, coarse dirt and rooted dirt into dirt and drops hanging roots from rooted dirt
public sealed class HoeItem(string name, ToolMaterial material) : Item, IItemBehaviour
{
    private DataComponentMap? _components;
    public override Identifier Id => Identifier.WithDefaultNamespace(name);
    public override int GetDefaultMaxStackSize() => 1;
    public override DataComponentMap Components
        => _components ??= DataComponentMap.Builder().Set<object>(DataComponents.MAX_DAMAGE, material.Durability).Build();
    public ToolMaterial Material => material;

    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack)
    {
        if (level.GetBlockState(pos) is not { } state) return InteractionResult.Pass;
        var path = state.Owner.Id.Path;
        string? targetPath = path switch
        {
            "grass_block" or "dirt_path" or "dirt" => "farmland",
            "coarse_dirt" => "dirt",
            "rooted_dirt" => "dirt",
            _ => null,
        };
        if (targetPath is null) return InteractionResult.Pass;
        var requiresAirAbove = path is not "rooted_dirt";
        if (requiresAirAbove && (face == Direction.Down
            || level.GetBlockState(pos.Offset(Direction.Up)) is not { IsAir: true })) return InteractionResult.Pass;
        if (!Blocks.TryGetBlock(targetPath, out var targetBlock)) return InteractionResult.Pass;
        if (player is ServerPlayer serverPlayer)
            CriteriaTriggers.ItemUsedOnBlock.Trigger(serverPlayer, pos, stack);
        level.PlaySound(SoundEvents.HoeTill, SoundSource.Blocks, pos, 1f, 1f);
        level.SetBlock(pos, targetBlock.DefaultBlockState, BlockUpdateFlags.All);
        level.GameEvent(player, GameEvent.BlockChange, pos);
        if (path == "rooted_dirt")
        {
            var roots = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("hanging_roots"));
            if (roots is not null)
                level.AddEntity(new ItemEntity(EntityTypes.ITEM, pos.X + 0.5, pos.Y + 1.0, pos.Z + 0.5,
                    new ItemStack(roots.BuiltInRegistryHolder, 1, DataComponentPatch.Empty)));
        }
        ItemUtils.HurtAndBreak(stack, 1, player);
        return InteractionResult.SuccessServer;
    }
}

//ShovelItem a shovel, maps to vanilla net.minecraft.world.item.ShovelItem
//UseOn flattens dirt/grass into dirt paths and extinguishes lit campfires
public sealed class ShovelItem(string name, ToolMaterial material) : Item, IItemBehaviour
{
    private static readonly HashSet<string> Flattenables = new(StringComparer.Ordinal)
    {
        "grass_block", "dirt", "podzol", "coarse_dirt", "mycelium", "rooted_dirt",
    };

    private DataComponentMap? _components;
    public override Identifier Id => Identifier.WithDefaultNamespace(name);
    public override int GetDefaultMaxStackSize() => 1;
    public override DataComponentMap Components
        => _components ??= DataComponentMap.Builder().Set<object>(DataComponents.MAX_DAMAGE, material.Durability).Build();
    public ToolMaterial Material => material;

    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack)
    {
        if (face == Direction.Down || level.GetBlockState(pos) is not { } state) return InteractionResult.Pass;
        BlockState? updated = null;
        if (Flattenables.Contains(state.Owner.Id.Path)
            && level.GetBlockState(pos.Offset(Direction.Up)) is { IsAir: true }
            && Blocks.TryGetBlock("dirt_path", out var pathBlock))
        {
            level.PlaySound(SoundEvents.ShovelFlatten, SoundSource.Blocks, pos, 1f, 1f);
            updated = pathBlock.DefaultBlockState;
        }
        else if (state.Owner is NacreCraft.Game.World.Level.Block.Blocks.CampfireBlock
                 && state.HasProperty(BlockStateProperties.Lit) && state.GetValue(BlockStateProperties.Lit))
        {
            level.LevelEvent(1009, pos, 0);
            level.PlaySound(SoundEvents.FireExtinguish, SoundSource.Blocks, pos, 1f, 1f);
            updated = state.SetValue(BlockStateProperties.Lit, false);
        }
        if (updated is null) return InteractionResult.Pass;
        if (player is ServerPlayer serverPlayer)
            CriteriaTriggers.ItemUsedOnBlock.Trigger(serverPlayer, pos, stack);
        level.SetBlock(pos, updated.Value, BlockUpdateFlags.All);
        level.GameEvent(player, GameEvent.BlockChange, pos);
        ItemUtils.HurtAndBreak(stack, 1, player);
        return InteractionResult.SuccessServer;
    }
}
