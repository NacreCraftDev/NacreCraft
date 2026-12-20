using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.Core.Cauldron;

//CauldronInteractions built-in cauldron interaction tables, maps to vanilla net.minecraft.core.cauldron.CauldronInteractions
//Banner pattern cleaning is a no-op while NC has no BannerPatternLayers component, so banners keep returning TRY_WITH_EMPTY_HAND
public static class CauldronInteractions
{
    private static readonly Dictionary<string, CauldronInteraction.Dispatcher> IdMapper = new();
    private static readonly Dictionary<CauldronInteraction.Dispatcher, string> IdByDispatcher = new();
    private static bool _bootstrapped;

    public static readonly CauldronInteraction.Dispatcher EMPTY = NewDispatcher("empty");
    public static readonly CauldronInteraction.Dispatcher WATER = NewDispatcher("water");
    public static readonly CauldronInteraction.Dispatcher LAVA = NewDispatcher("lava");
    public static readonly CauldronInteraction.Dispatcher POWDER_SNOW = NewDispatcher("powder_snow");

    public static readonly Codec<CauldronInteraction.Dispatcher> CODEC = Codecs.String.ComapFlatMap(
        id => IdMapper.TryGetValue(id, out var dispatcher)
            ? DataResult<CauldronInteraction.Dispatcher>.Success(dispatcher)
            : DataResult<CauldronInteraction.Dispatcher>.Error(() => $"Unknown cauldron interaction map: {id}"),
        dispatcher => IdByDispatcher[dispatcher]);

    private static CauldronInteraction.Dispatcher NewDispatcher(string name)
    {
        var dispatcher = new CauldronInteraction.Dispatcher();
        IdMapper[name] = dispatcher;
        IdByDispatcher[dispatcher] = name;
        return dispatcher;
    }

    public static void Bootstrap()
    {
        if (_bootstrapped) return;
        _bootstrapped = true;

        var bucket = RequireItem("bucket");
        var waterBucket = RequireItem("water_bucket");
        var lavaBucket = RequireItem("lava_bucket");
        var powderSnowBucket = RequireItem("powder_snow_bucket");
        var glassBottle = RequireItem("glass_bottle");
        var potion = RequireItem("potion");
        var dyedRemovable = ItemTags.CauldronCanRemoveDye;

        AddDefaultInteractions(EMPTY);
        EMPTY.Put(potion, (state, level, pos, player, hand, stack) =>
        {
            var contents = stack.Get(DataComponents.POTION_CONTENTS) as PotionContents;
            if (contents is null || !contents.Is(Potions.WATER)) return InteractionResult.TryWithEmptyHand;
            FillBottle(level, pos, player, hand, stack, glassBottle, Blocks.WaterCauldron.DefaultBlockState);
            return InteractionResult.Success;
        });

        WATER.Put(bucket, (state, level, pos, player, hand, stack) =>
            FillBucket(state, level, pos, player, hand, stack, Stack(waterBucket),
                s => s.GetValue(BlockStateProperties.LevelCauldron) == 3, SoundEvents.BucketFill));
        WATER.Put(glassBottle, (state, level, pos, player, hand, stack) =>
        {
            var waterPotion = PotionContents.CreateItemStack(potion, Potions.WATER);
            player.SetItemInHand(hand, ItemUtils.CreateFilledResult(stack, player, waterPotion));
            Award(level, player, stack, GameStats.UseCauldron);
            LayeredCauldronBlock.LowerFillLevel(state, level, pos);
            level.PlaySound(SoundEvents.BottleFill, SoundSource.Blocks, pos, 1f, 1f);
            level.GameEvent(null, GameEvent.FluidPickup, pos);
            return InteractionResult.Success;
        });
        WATER.Put(potion, (state, level, pos, player, hand, stack) =>
        {
            if (state.GetValue(BlockStateProperties.LevelCauldron) == 3) return InteractionResult.TryWithEmptyHand;
            var contents = stack.Get(DataComponents.POTION_CONTENTS) as PotionContents;
            if (contents is null || !contents.Is(Potions.WATER)) return InteractionResult.TryWithEmptyHand;
            player.SetItemInHand(hand, ItemUtils.CreateFilledResult(stack, player, Stack(glassBottle)));
            Award(level, player, stack, GameStats.UseCauldron);
            level.SetBlock(pos, state.Cycle(BlockStateProperties.LevelCauldron));
            level.PlaySound(SoundEvents.BottleEmpty, SoundSource.Blocks, pos, 1f, 1f);
            level.GameEvent(null, GameEvent.FluidPlace, pos);
            return InteractionResult.Success;
        });
        WATER.Put(dyedRemovable, DyedItemIteration);
        foreach (var id in BuiltInRegistries.ITEM.KeySet.ToList())
        {
            if (id.Path.EndsWith("_banner", StringComparison.Ordinal)
                && BuiltInRegistries.ITEM.GetValue(id) is { } bannerItem)
                WATER.Put(bannerItem, BannerInteraction);
            else if (id.Path.EndsWith("_shulker_box", StringComparison.Ordinal) && id.Path != "shulker_box"
                     && BuiltInRegistries.ITEM.GetValue(id) is { } shulkerItem)
                WATER.Put(shulkerItem, ShulkerBoxInteraction);
        }

        LAVA.Put(bucket, (state, level, pos, player, hand, stack) =>
            FillBucket(state, level, pos, player, hand, stack, Stack(lavaBucket), _ => true, SoundEvents.BucketFillLava));
        AddDefaultInteractions(LAVA);

        POWDER_SNOW.Put(bucket, (state, level, pos, player, hand, stack) =>
            FillBucket(state, level, pos, player, hand, stack, Stack(powderSnowBucket),
                s => s.GetValue(BlockStateProperties.LevelCauldron) == 3, SoundEvents.BucketFillPowderSnow));
        AddDefaultInteractions(POWDER_SNOW);
    }

    public static void AddDefaultInteractions(CauldronInteraction.Dispatcher interactionMap)
    {
        var lavaBucket = RequireItem("lava_bucket");
        var waterBucket = RequireItem("water_bucket");
        var powderSnowBucket = RequireItem("powder_snow_bucket");
        interactionMap.Put(lavaBucket, (state, level, pos, player, hand, stack) =>
            IsUnderWater(level, pos)
                ? InteractionResult.Consume
                : EmptyBucket(level, pos, player, hand, stack, Blocks.LavaCauldron.DefaultBlockState,
                    SoundEvents.BucketEmptyLava));
        interactionMap.Put(waterBucket, (state, level, pos, player, hand, stack) =>
            EmptyBucket(level, pos, player, hand, stack,
                Blocks.WaterCauldron.DefaultBlockState.SetValue(BlockStateProperties.LevelCauldron, 3),
                SoundEvents.BucketEmpty));
        interactionMap.Put(powderSnowBucket, (state, level, pos, player, hand, stack) =>
            IsUnderWater(level, pos)
                ? InteractionResult.Consume
                : EmptyBucket(level, pos, player, hand, stack,
                    Blocks.PowderSnowCauldron.DefaultBlockState.SetValue(BlockStateProperties.LevelCauldron, 3),
                    SoundEvents.BucketEmptyPowderSnow));
    }

    public static InteractionResult FillBucket(BlockState state, ServerLevel level, BlockPos pos, Player player,
        InteractionHand hand, ItemStack itemInHand, ItemStack newItem, Func<BlockState, bool> canFill, SoundEvent soundEvent)
    {
        if (!canFill(state)) return InteractionResult.TryWithEmptyHand;
        var itemUsed = itemInHand.GetItem();
        player.SetItemInHand(hand, ItemUtils.CreateFilledResult(itemInHand, player, newItem));
        Award(level, player, itemUsed, GameStats.UseCauldron);
        level.SetBlock(pos, Blocks.Cauldron.DefaultBlockState);
        level.PlaySound(soundEvent, SoundSource.Blocks, pos, 1f, 1f);
        level.GameEvent(null, GameEvent.FluidPickup, pos);
        return InteractionResult.Success;
    }

    public static InteractionResult EmptyBucket(ServerLevel level, BlockPos pos, Player player, InteractionHand hand,
        ItemStack itemInHand, BlockState newState, SoundEvent soundEvent)
    {
        var itemUsed = itemInHand.GetItem();
        player.SetItemInHand(hand, ItemUtils.CreateFilledResult(itemInHand, player, Stack(RequireItem("bucket"))));
        Award(level, player, itemUsed, GameStats.FillCauldron);
        level.SetBlock(pos, newState);
        level.PlaySound(soundEvent, SoundSource.Blocks, pos, 1f, 1f);
        level.GameEvent(null, GameEvent.FluidPlace, pos);
        return InteractionResult.Success;
    }

    private static InteractionResult FillBottle(ServerLevel level, BlockPos pos, Player player, InteractionHand hand,
        ItemStack itemInHand, Item glassBottle, BlockState newState)
    {
        var itemUsed = itemInHand.GetItem();
        player.SetItemInHand(hand, ItemUtils.CreateFilledResult(itemInHand, player, Stack(glassBottle)));
        Award(level, player, itemUsed, GameStats.UseCauldron);
        level.SetBlock(pos, newState);
        level.PlaySound(SoundEvents.BottleEmpty, SoundSource.Blocks, pos, 1f, 1f);
        level.GameEvent(null, GameEvent.FluidPlace, pos);
        return InteractionResult.Success;
    }

    private static InteractionResult ShulkerBoxInteraction(BlockState state, ServerLevel level, BlockPos pos,
        Player player, InteractionHand hand, ItemStack itemInHand)
    {
        if (itemInHand.IsEmpty() || !itemInHand.GetItem().Id.Path.EndsWith("_shulker_box", StringComparison.Ordinal)
            || itemInHand.GetItem().Id.Path == "shulker_box")
            return InteractionResult.TryWithEmptyHand;
        var cleaned = itemInHand.TransmuteCopy(RequireItem("shulker_box"), 1);
        player.SetItemInHand(hand, ItemUtils.CreateFilledResult(itemInHand, player, cleaned, false));
        if (player is ServerPlayer serverPlayer)
            serverPlayer.AwardStat(GameStats.Custom.Get(GameStats.CleanShulkerBox));
        LayeredCauldronBlock.LowerFillLevel(state, level, pos);
        return InteractionResult.Success;
    }

    private static InteractionResult BannerInteraction(BlockState state, ServerLevel level, BlockPos pos,
        Player player, InteractionHand hand, ItemStack itemInHand)
    {
        //NC has no BannerPatternLayers carried by items yet, so every banner behaves as one with no layers
        return InteractionResult.TryWithEmptyHand;
    }

    private static InteractionResult DyedItemIteration(BlockState state, ServerLevel level, BlockPos pos,
        Player player, InteractionHand hand, ItemStack itemInHand)
    {
        if (!itemInHand.Has(DataComponents.DYED_COLOR)) return InteractionResult.TryWithEmptyHand;
        itemInHand.Remove(DataComponents.DYED_COLOR);
        if (player is ServerPlayer serverPlayer)
            serverPlayer.AwardStat(GameStats.Custom.Get(GameStats.CleanArmor));
        LayeredCauldronBlock.LowerFillLevel(state, level, pos);
        return InteractionResult.Success;
    }

    private static bool IsUnderWater(ServerLevel level, BlockPos pos)
        => level.GetFluidState(pos.Offset(0, 1, 0)).IsWater;

    private static void Award(ServerLevel level, Player player, ItemStack used, Identifier customStat)
        => Award(level, player, used.GetItem(), customStat);

    private static void Award(ServerLevel level, Player player, Item usedItem, Identifier customStat)
    {
        if (player is not ServerPlayer serverPlayer) return;
        serverPlayer.AwardStat(GameStats.Custom.Get(customStat));
        serverPlayer.AwardStat(GameStats.ItemUsed.Get(usedItem));
    }

    private static ItemStack Stack(Item item)
        => new(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);

    private static Item RequireItem(string path)
        => BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace(path))
           ?? throw new InvalidOperationException($"Missing required cauldron item {path}");
}

