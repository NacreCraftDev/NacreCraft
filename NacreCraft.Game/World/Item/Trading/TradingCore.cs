using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Network;
using NacreCraft.Registry;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Items.Trading;

//ItemCost one item cost of a trade, maps to vanilla net.minecraft.world.item.trading.ItemCost
public sealed record ItemCost(Holder<Item> Item, int Count, DataComponentExactPredicate Components)
{
    public ItemStack ItemStack { get; } = new(Item, Count, Components.AsPatch());

    public static readonly Codec<ItemCost> Codec = RecordCodecBuilder.Of3(
        NacreCraft.Registry.Item.CODEC.FieldOf("id").ForGetter((ItemCost value) => value.Item),
        ExtraCodecs.PositiveInt.OptionalFieldOf("count", 1).ForGetter((ItemCost value) => value.Count),
        DataComponentExactPredicate.CODEC.OptionalFieldOf("components", DataComponentExactPredicate.Empty)
            .ForGetter((ItemCost value) => value.Components),
        (item, count, components) => new ItemCost(item, count, components));

    public static readonly StreamCodec<RegistryFriendlyByteBuf, ItemCost> StreamCodec = StreamCodecs.Composite(
        NacreCraft.Network.ItemCodecs.StreamCodec, value => value.Item,
        ByteBufCodecs.VarInt, value => value.Count,
        DataComponentExactPredicate.StreamCodec, value => value.Components,
        (item, count, components) => new ItemCost(item, count, components));

    public ItemCost(Holder<Item> item, int count) : this(item, count, DataComponentExactPredicate.Empty)
    {
    }

    //Test whether the stack matches this cost, maps to vanilla test
    public bool Test(ItemStack stack)
    {
        var holder = stack.GetTypeHolder();
        if (holder is null) return false;
        var matches = ReferenceEquals(holder.Value, Item.Value) || holder.Is(Item.UnwrapKey()?.Identifier ?? default);
        return matches && Components.Test(stack);
    }
}

//TradeCost an item cost whose count is a number provider, maps to vanilla TradeCost
public sealed record TradeCost(Holder<Item> Item, NacreCraft.Game.World.Loot.NumberProvider Count,
    DataComponentExactPredicate Components)
{
    public static readonly Codec<TradeCost> Codec = RecordCodecBuilder.Of3(
        NacreCraft.Registry.Item.CODEC.FieldOf("id").ForGetter((TradeCost value) => value.Item),
        NacreCraft.Game.World.Loot.NumberProviders.CODEC
            .OptionalFieldOf("count", NacreCraft.Game.World.Loot.ConstantValue.Exactly(1f))
            .ForGetter((TradeCost value) => value.Count),
        DataComponentExactPredicate.CODEC.OptionalFieldOf("components", DataComponentExactPredicate.Empty)
            .ForGetter((TradeCost value) => value.Components),
        (item, count, components) => new TradeCost(item, count, components));

    public TradeCost(Holder<Item> item, int count)
        : this(item, NacreCraft.Game.World.Loot.ConstantValue.Exactly(count), DataComponentExactPredicate.Empty)
    {
    }

    //ToItemCost resolves the number provider, maps to vanilla toItemCost
    public ItemCost ToItemCost(NacreCraft.Game.World.Loot.LootContext context, int additionalCost)
    {
        var count = Math.Clamp(Count.GetInt(context) + additionalCost, 0, Item.Value.GetDefaultMaxStackSize());
        return new ItemCost(Item, count, Components);
    }
}

//Merchant a trade provider, maps to vanilla net.minecraft.world.item.trading.Merchant
public interface Merchant
{
    void SetTradingPlayer(Player? player);
    Player? GetTradingPlayer();
    MerchantOffers GetOffers();
    void OverrideOffers(MerchantOffers offers);
    void NotifyTrade(MerchantOffer offer);
    void NotifyTradeUpdated(ItemStack stack);
    int GetVillagerXp();
    void OverrideXp(int xp);
    bool ShowProgressBar();
    SoundEvent GetNotifyTradeSound();
    bool IsClientSide();
    bool StillValid(Player player);
    bool CanRestock() => false;

    //OpenTradingScreen opens the merchant menu and sends the offer list to the client
    //Maps to vanilla Merchant.openTradingScreen
    void OpenTradingScreen(Player player, NacreCraft.Network.Chat.Component title, int level)
    {
        if (player is not NacreCraft.Game.Server.ServerPlayer serverPlayer) return;
        serverPlayer.OpenMenu(new MerchantMenuProvider(this, title));
        var offers = GetOffers();
        if (!offers.IsEmpty)
            serverPlayer.SendMerchantOffers(serverPlayer.ContainerMenu?.ContainerId ?? 0, offers, level,
                GetVillagerXp(), ShowProgressBar(), CanRestock());
    }
}

//MerchantMenuProvider menu provider used when a merchant opens a trading screen
public sealed class MerchantMenuProvider(Merchant merchant, NacreCraft.Network.Chat.Component title) : NacreCraft.Game.World.Inventory.MenuProvider
{
    public NacreCraft.Network.Chat.Component DisplayName => title;

    public NacreCraft.Game.World.Inventory.AbstractContainerMenu? CreateMenu(int containerId,
        NacreCraft.Game.World.Inventory.PlayerInventory inventory, NacreCraft.Game.Server.ServerPlayer player)
        => new NacreCraft.Game.World.Inventory.MerchantMenu(containerId, inventory, merchant);
}
