using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Village;
using NacreCraft.Game.World.Entity.Npc.Villager;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Trading;
using NacreCraft.Network.Chat;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.World.Entity.Npc.WanderingTrader;

//WanderingTrader a travelling merchant that despawns after a delay
//Maps to vanilla net.minecraft.world.entity.npc.wanderingtrader.WanderingTrader
public class WanderingTrader : AbstractVillager
{
    private BlockPos? _wanderTarget;
    private int _despawnDelay;

    public WanderingTrader(EntityType<object> type) : base(type)
    {
    }

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(0, new FloatGoal(this));
        GoalSelector.AddGoal(1, new PanicGoal(this, 0.5));
        GoalSelector.AddGoal(8, new WaterAvoidingRandomStrollGoal(this, 0.35));
        GoalSelector.AddGoal(10, new LookAtPlayerGoal(this, typeof(Player), 8.0f));
    }

    public override AgeableMob? GetBreedOffspring(ServerLevel level, AgeableMob partner) => null;

    public override bool ShowProgressBar() => false;

    public override bool CanRestock() => false;

    public override InteractionResult MobInteract(Player player, InteractionHand hand)
    {
        var stack = player.GetItemInHand(hand);
        if (!stack.IsEmpty() && stack.GetItem().Id.Path == "villager_spawn_egg")
            return base.MobInteract(player, hand);
        if (!IsAlive() || IsTrading() || IsBaby) return base.MobInteract(player, hand);
        if (hand == InteractionHand.MainHand && player is ServerPlayer serverPlayer)
            serverPlayer.AwardStat(GameStats.Custom.Get(GameStats.TalkedToVillager));
        if (Level is ServerLevel && player is ServerPlayer tradingPlayer)
        {
            if (GetOffers().IsEmpty) return InteractionResult.Consume;
            SetTradingPlayer(tradingPlayer);
            ((Merchant)this).OpenTradingScreen(tradingPlayer,
                Component.Translatable("entity.minecraft.wandering_trader"), 1);
            return InteractionResult.Success;
        }
        return InteractionResult.Pass;
    }

    protected override void UpdateTrades(ServerLevel level)
    {
        var offers = OffersField ??= new MerchantOffers();
        AddOffersFromTradeSet(level, offers, TradeKey("wandering_trader/buying"));
        AddOffersFromTradeSet(level, offers, TradeKey("wandering_trader/uncommon"));
        AddOffersFromTradeSet(level, offers, TradeKey("wandering_trader/common"));
    }

    private static ResourceKey<NacreCraft.Registry.TradeSet> TradeKey(string path)
        => ResourceKey<NacreCraft.Registry.TradeSet>.Create(Registries.TRADE_SET,
            Identifier.WithDefaultNamespace(path));

    protected override void RewardTradeXp(MerchantOffer offer)
    {
    }

    public void SetDespawnDelay(int despawnDelay) => _despawnDelay = despawnDelay;

    public int GetDespawnDelay() => _despawnDelay;

    public void SetWanderTarget(BlockPos? pos) => _wanderTarget = pos;

    public BlockPos? GetWanderTarget() => _wanderTarget;

    public override void Tick()
    {
        base.Tick();
        if (Level is not ServerLevel || IsTrading() || _despawnDelay <= 0) return;
        _despawnDelay--;
        if (_despawnDelay == 0) Discard();
    }

    public override SoundEvent GetAmbientSound()
    {
        if (IsTrading()) return SoundEvents.WanderingTraderTrade;
        return SoundEvents.WanderingTraderAmbient;
    }

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.WanderingTraderHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.WanderingTraderDeath;

    protected override SoundEvent GetTradeUpdatedSound(bool validTrade)
        => validTrade ? SoundEvents.WanderingTraderYes : SoundEvents.WanderingTraderNo;

    public override SoundEvent GetNotifyTradeSound() => SoundEvents.WanderingTraderYes;

    //GetConsumeSound selects the drink sound for the override-consume hook, maps to vanilla Consumable.OverrideConsumeSound
    public SoundEvent GetConsumeSound(ItemStack itemStack)
        => itemStack.GetItem().Id.Path == "milk_bucket"
            ? SoundEvents.WanderingTraderDrinkMilk
            : SoundEvents.WanderingTraderDrinkPotion;

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("DespawnDelay", _despawnDelay);
        if (_wanderTarget is { } target)
        {
            tag.PutInt("WanderTargetX", target.X);
            tag.PutInt("WanderTargetY", target.Y);
            tag.PutInt("WanderTargetZ", target.Z);
        }
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        _despawnDelay = tag.GetIntOr("DespawnDelay", 0);
        if (tag.Contains("WanderTargetX"))
            _wanderTarget = new BlockPos(tag.GetIntOr("WanderTargetX", 0),
                tag.GetIntOr("WanderTargetY", 0), tag.GetIntOr("WanderTargetZ", 0));
        SetAge(Math.Max(0, GetAge()));
    }
}
