using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Behavior;
using NacreCraft.Game.World.Entity.Ai.Gossip;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Entity.Ai.Sensing;
using NacreCraft.Game.World.Entity.Ai.Village;
using NacreCraft.Game.World.Items.Trading;
using NacreCraft.Game.World.Pathfinder;
using NacreCraft.Network.Chat;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using Activity = NacreCraft.Game.World.Entity.Ai.Activity;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;
using MemoryStatus = NacreCraft.Game.World.Entity.Ai.Memory.MemoryStatus;

namespace NacreCraft.Game.World.Entity.Npc.Villager;

//Villager a villager mob carrying profession, trades, gossip and villager data
//Maps to vanilla net.minecraft.world.entity.npc.villager.Villager; raid interactions stay for P5
public class Villager : AbstractVillager, VillagerDataHolder
{
    public const int BreedingFoodThreshold = 12;
    private const int GossipCooldown = 1200;
    private const int GossipDecayInterval = 24000;
    private const int MaxGossipTopics = 10;

    private static readonly EntityDataAccessor<VillagerData> DataVillagerData =
        new(19, EntityDataSerializers.VillagerDataId);

    private static readonly EntityDataAccessor<bool> DataVillagerDataFinalized =
        new(20, EntityDataSerializers.BooleanId);

    private readonly GossipContainer _gossips = new();
    private int _villagerXp;
    private int _foodLevel;
    private long _lastRestockGameTime;
    private int _numberOfRestocksToday;
    private long _lastRestockCheckDay;
    private long _lastGossipDecayTime;
    private long _lastGossipTime;
    private bool _assignProfessionWhenSpawned;
    private int _updateMerchantTimer;
    private bool _increaseProfessionLevelOnUpdate;
    private Player? _lastTradedPlayer;

    public Villager(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataVillagerData, VillagerData.CreateDefault());
        SyncedData.Define(DataVillagerDataFinalized, false);
        SetPathfindingMalus(PathType.WATER, 0f);
        SetBrain(CreateBrain());
    }

    private Brain CreateBrain()
    {
        var brain = new Brain();
        brain.AddSensor(new NearestLivingEntitySensor<LivingEntity>());
        brain.AddSensor(new PlayerSensor());
        brain.AddSensor(new NearestItemSensor());
        brain.AddSensor(new NearestBedSensor());
        brain.AddSensor(new HurtBySensor());
        brain.AddSensor(new VillagerHostilesSensor());
        brain.AddSensor(new VillagerBabiesSensor());
        brain.AddSensor(new SecondaryPoiSensor());
        brain.AddSensor(new GolemSensor());

        var profession = GetVillagerData().Profession;
        brain.AddActivity(Activity.Core, VillagerGoalPackages.GetCorePackage(profession, 0.5f));
        if (IsBaby)
        {
            brain.AddActivity(Activity.Play, VillagerGoalPackages.GetPlayPackage(0.5f));
        }
        else
        {
            brain.AddActivity(Activity.Work, VillagerGoalPackages.GetWorkPackage(profession, 0.5f),
                new (MemoryModuleType, MemoryStatus)[] { (MemoryModuleType.JobSite, MemoryStatus.ValuePresent) });
        }
        brain.AddActivity(Activity.Meet, VillagerGoalPackages.GetMeetPackage(0.5f),
            new (MemoryModuleType, MemoryStatus)[] { (MemoryModuleType.MeetingPoint, MemoryStatus.ValuePresent) });
        brain.AddActivity(Activity.Rest, VillagerGoalPackages.GetRestPackage(0.5f));
        brain.AddActivity(Activity.Idle, VillagerGoalPackages.GetIdlePackage(0.5f));
        brain.AddActivity(Activity.Panic, VillagerGoalPackages.GetPanicPackage(0.5f));
        brain.SetSchedule(IsBaby
            ? VillagerEnvironmentAttributes.BabyVillagerActivity
            : VillagerEnvironmentAttributes.VillagerActivity);
        return brain;
    }

    public VillagerData GetVillagerData() => SyncedData.Get(DataVillagerData);

    public void SetVillagerData(VillagerData data) => SyncedData.Set(DataVillagerData, data);

    public bool GetVillagerDataFinalized() => SyncedData.Get(DataVillagerDataFinalized);

    public void SetVillagerDataFinalized(bool finalized) => SyncedData.Set(DataVillagerDataFinalized, finalized);

    public GossipContainer Gossips => _gossips;

    public void SetGossips(GossipContainer gossips)
    {
        _gossips.Clear();
        _gossips.PutAll(gossips);
    }

    public void SetOffers(MerchantOffers offers) => OffersField = offers;

    //RefreshBrain rebuilds activities and schedule after a profession/type conversion
    public void RefreshBrain(ServerLevel level)
    {
        GetBrainOrNull()?.StopAll(level, this);
        SetBrain(CreateBrain());
    }

    public void FinalizeVillagerType(ServerLevel level, BlockPos pos)
    {
        if (GetVillagerDataFinalized()) return;
        var key = level.GetBiome(pos) is { } biome ? VillagerType.ByBiome(biome) : VillagerType.PLAINS;
        var holder = BuiltInRegistries.VILLAGER_TYPE.Get(key)
                     ?? BuiltInRegistries.VILLAGER_TYPE.GetOrCreateHolder(key.Identifier);
        SetVillagerData(GetVillagerData().WithType(holder));
        SetVillagerDataFinalized(true);
    }

    //FinalizeSpawn finalizes the biome villager type when the villager enters the world, maps to vanilla Villager.finalizeSpawn
    public override SpawnGroupData? FinalizeSpawn(ServerLevel level, EntitySpawnReason spawnReason,
        SpawnGroupData? groupData)
    {
        FinalizeVillagerType(level, BlockPosition());
        return base.FinalizeSpawn(level, spawnReason, groupData);
    }

    public override int GetVillagerXp() => _villagerXp;

    public void SetVillagerXp(int xp) => _villagerXp = Math.Max(0, xp);

    public void AddVillagerXp(int xp)
    {
        if (xp <= 0) return;
        _villagerXp += xp;
    }

    public int GetFoodLevel() => _foodLevel;

    public void SetFoodLevel(int foodLevel) => _foodLevel = Math.Max(0, foodLevel);

    public bool AssignProfessionWhenSpawned() => _assignProfessionWhenSpawned;

    public void SetAssignProfessionWhenSpawned(bool value) => _assignProfessionWhenSpawned = value;

    public long GetLastRestockGameTime() => _lastRestockGameTime;

    public bool IsFull() => _foodLevel >= BreedingFoodThreshold;

    public override bool CanBreed() => _foodLevel >= BreedingFoodThreshold;

    public override bool CanRestock() => true;

    //PlayWorkSound plays the profession's work sound, maps to vanilla Villager.playWorkSound
    public void PlayWorkSound()
    {
        if (GetVillagerData().Profession.Value.WorkSound is { } workSound)
            MakeSound(workSound, 1.0f, 1.0f);
    }

    public int GetPlayerReputation(Player player) => _gossips.GetReputation(player.Uuid);

    public void OnReputationEventFrom(ReputationEventType type, NacreCraft.Registry.Entity? source)
    {
        if (source is null) return;
        if (ReferenceEquals(type, ReputationEventType.ZombieVillagerCured))
        {
            _gossips.Add(source.Uuid, GossipType.MajorPositive, 20);
            _gossips.Add(source.Uuid, GossipType.MinorPositive, 25);
        }
        else if (ReferenceEquals(type, ReputationEventType.Trade))
        {
            _gossips.Add(source.Uuid, GossipType.Trading, GossipType.ReputationChangePerTrade);
        }
        else if (ReferenceEquals(type, ReputationEventType.VillagerHurt))
        {
            _gossips.Add(source.Uuid, GossipType.MinorNegative, 25);
        }
        else if (ReferenceEquals(type, ReputationEventType.VillagerKilled))
        {
            _gossips.Add(source.Uuid, GossipType.MajorNegative, 25);
        }
    }

    public void Gossip(Villager target, long timestamp)
    {
        if (timestamp >= _lastGossipTime && timestamp < _lastGossipTime + GossipCooldown) return;
        if (timestamp >= target._lastGossipTime && timestamp < target._lastGossipTime + GossipCooldown) return;
        _gossips.TransferFrom(target._gossips, GetRandom(), MaxGossipTopics);
        _lastGossipTime = timestamp;
        target._lastGossipTime = timestamp;
    }

    private void MaybeDecayGossip()
    {
        if (Level is not ServerLevel level) return;
        var timestamp = level.GameTime;
        if (_lastGossipDecayTime == 0)
        {
            _lastGossipDecayTime = timestamp;
            return;
        }
        if (timestamp < _lastGossipDecayTime + GossipDecayInterval) return;
        _gossips.Decay();
        _lastGossipDecayTime = timestamp;
    }

    protected override void RewardTradeXp(MerchantOffer offer)
    {
        _villagerXp += offer.Xp;
        _lastTradedPlayer = GetTradingPlayer();
        if (_lastTradedPlayer is not null)
            _gossips.Add(_lastTradedPlayer.Uuid, GossipType.Trading, GossipType.ReputationChangePerTrade);
        if (ShouldIncreaseLevel())
        {
            _updateMerchantTimer = 40;
            _increaseProfessionLevelOnUpdate = true;
        }
    }

    private bool ShouldIncreaseLevel()
    {
        var currentLevel = GetVillagerData().Level;
        return VillagerData.CanLevelUp(currentLevel) && _villagerXp >= VillagerData.GetMaxXpPerLevel(currentLevel);
    }

    private void IncreaseMerchantCareer(ServerLevel level)
    {
        SetVillagerData(GetVillagerData().WithLevel(GetVillagerData().Level + 1));
        UpdateTrades(level);
    }

    protected override void UpdateTrades(ServerLevel level)
    {
        var data = GetVillagerData();
        var tradeSetKey = data.Profession.Value.GetTrades(data.Level);
        if (tradeSetKey is null) return;
        var offers = OffersField ??= new MerchantOffers();
        AddOffersFromTradeSet(level, offers, tradeSetKey);
    }

    public void Restock()
    {
        UpdateDemand();
        foreach (var offer in GetOffers()) offer.ResetUses();
        ResendOffersToTradingPlayer();
        if (Level is ServerLevel level) _lastRestockGameTime = level.GameTime;
        _numberOfRestocksToday++;
    }

    public bool ShouldRestock(ServerLevel level)
    {
        var gameTime = level.GameTime;
        var isNewDay = gameTime > _lastRestockGameTime + 12000;
        var currentDay = gameTime / 24000;
        var isNewDay2 = isNewDay || (_lastRestockCheckDay > 0 && currentDay > _lastRestockCheckDay);
        _lastRestockCheckDay = currentDay;
        if (isNewDay2)
        {
            _lastRestockGameTime = gameTime;
            _numberOfRestocksToday = 0;
        }
        return AllowedToRestock(level) && NeedsToRestock();
    }

    private bool AllowedToRestock(ServerLevel level)
        => _numberOfRestocksToday == 0 ||
           (_numberOfRestocksToday < 2 && level.GameTime > _lastRestockGameTime + 2400);

    private bool NeedsToRestock()
    {
        foreach (var offer in GetOffers())
            if (offer.NeedsRestock) return true;
        return false;
    }

    private void UpdateDemand()
    {
        foreach (var offer in GetOffers()) offer.UpdateDemand();
    }

    private void ResendOffersToTradingPlayer()
    {
        if (GetTradingPlayer() is not ServerPlayer tradingPlayer) return;
        var offers = GetOffers();
        if (offers.IsEmpty) return;
        tradingPlayer.SendMerchantOffers(tradingPlayer.ContainerMenu?.ContainerId ?? 0, offers,
            GetVillagerData().Level, GetVillagerXp(), ShowProgressBar(), CanRestock());
    }

    public void UpdateSpecialPrices(Player player)
    {
        var reputation = GetPlayerReputation(player);
        if (reputation == 0) return;
        foreach (var offer in GetOffers())
            offer.AddToSpecialPriceDiff(-(int)Math.Floor(reputation * offer.PriceMultiplier));
    }

    public override InteractionResult MobInteract(Player player, InteractionHand hand)
    {
        if (IsBaby)
        {
            SetUnhappyCounter(40);
            return InteractionResult.SuccessServer;
        }
        if (!IsAlive() || IsTrading()) return InteractionResult.Pass;
        var data = GetVillagerData();
        if (player is ServerPlayer serverPlayer)
        {
            UpdateSpecialPrices(serverPlayer);
            SetTradingPlayer(serverPlayer);
            ((Merchant)this).OpenTradingScreen(serverPlayer,
                Component.Translatable(data.Profession.Value.NameKey), data.Level);
            return InteractionResult.SuccessServer;
        }
        return InteractionResult.Pass;
    }

    public override AgeableMob? GetBreedOffspring(ServerLevel level, AgeableMob partner)
    {
        var baby = new Villager(EntityTypes.VILLAGER);
        var partnerType = partner is Villager villager ? villager.GetVillagerData().Type : GetVillagerData().Type;
        var roll = GetRandom().NextDouble();
        var type = roll < 0.5 && level.GetBiome(BlockPosition()) is { } biome
            ? BuiltInRegistries.VILLAGER_TYPE.Get(VillagerType.ByBiome(biome))
            : roll < 0.75 ? GetVillagerData().Type : partnerType;
        if (type is not null)
            baby.SetVillagerData(baby.GetVillagerData().WithType(type));
        baby.SetVillagerDataFinalized(true);
        return baby;
    }

    public override SoundEvent GetAmbientSound() => SoundEvents.VillagerAmbient;

    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source)
        => SoundEvents.VillagerHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.VillagerDeath;

    public override void Tick()
    {
        base.Tick();
        if (GetUnhappyCounter() > 0) SetUnhappyCounter(GetUnhappyCounter() - 1);
        if (!IsTrading() && _updateMerchantTimer > 0)
        {
            _updateMerchantTimer--;
            if (_updateMerchantTimer <= 0 && _increaseProfessionLevelOnUpdate)
            {
                if (Level is ServerLevel level) IncreaseMerchantCareer(level);
                _increaseProfessionLevelOnUpdate = false;
            }
        }
        MaybeDecayGossip();
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        var dataJson = VillagerData.CODEC.EncodeStart(JsonOps.Instance, GetVillagerData()).GetOrThrow()?.ToJsonString()
                       ?? throw new InvalidOperationException("Failed to encode villager data");
        tag.PutString("VillagerDataJson", dataJson);
        tag.PutBoolean("VillagerDataFinalized", GetVillagerDataFinalized());
        tag.PutInt("Xp", _villagerXp);
        tag.PutInt("FoodLevel", _foodLevel);
        tag.PutLong("LastRestock", _lastRestockGameTime);
        tag.PutLong("LastGossipDecay", _lastGossipDecayTime);
        tag.PutLong("LastGossipTime", _lastGossipTime);
        tag.PutInt("RestocksToday", _numberOfRestocksToday);
        tag.PutLong("LastRestockCheckDay", _lastRestockCheckDay);
        tag.PutInt("UpdateMerchantTimer", _updateMerchantTimer);
        tag.PutBoolean("IncreaseProfessionLevelOnUpdate", _increaseProfessionLevelOnUpdate);
        tag.PutBoolean("AssignProfessionWhenSpawned", _assignProfessionWhenSpawned);
        tag.Put("Gossips", _gossips.WriteTo());
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        var dataJson = tag.GetStringValue("VillagerDataJson");
        if (!string.IsNullOrEmpty(dataJson))
        {
            var parsed = JsonOps.Parse(dataJson);
            if (parsed.IsSuccess)
                SetVillagerData(VillagerData.CODEC.Parse(JsonOps.Instance, parsed.GetOrThrow()).GetOrThrow());
        }
        if (tag.Contains("VillagerDataFinalized"))
            SetVillagerDataFinalized(tag.GetBooleanOr("VillagerDataFinalized", false));
        _villagerXp = tag.GetIntOr("Xp", _villagerXp);
        _foodLevel = tag.GetIntOr("FoodLevel", _foodLevel);
        _lastRestockGameTime = tag.GetLongOr("LastRestock", _lastRestockGameTime);
        _lastGossipDecayTime = tag.GetLongOr("LastGossipDecay", _lastGossipDecayTime);
        _lastGossipTime = tag.GetLongOr("LastGossipTime", _lastGossipTime);
        _numberOfRestocksToday = tag.GetIntOr("RestocksToday", _numberOfRestocksToday);
        _lastRestockCheckDay = tag.GetLongOr("LastRestockCheckDay", _lastRestockCheckDay);
        _updateMerchantTimer = tag.GetIntOr("UpdateMerchantTimer", _updateMerchantTimer);
        _increaseProfessionLevelOnUpdate = tag.GetBooleanOr("IncreaseProfessionLevelOnUpdate", _increaseProfessionLevelOnUpdate);
        _assignProfessionWhenSpawned = tag.GetBooleanOr("AssignProfessionWhenSpawned", _assignProfessionWhenSpawned);
        if (tag.GetList("Gossips") is { } gossipList)
        {
            _gossips.Clear();
            _gossips.PutAll(GossipContainer.ReadFrom(gossipList));
        }
    }
}
