using NacreCraft.Codec;
using NacreCraft.Game.Advancements.Triggers;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai.Village;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Gossip;
using NacreCraft.Game.World.Entity.Npc.Villager;
using NacreCraft.Game.World.Items.Trading;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster.Zombie;

//ZombieVillager a zombie that was a villager, maps to vanilla net.minecraft.world.entity.monster.zombie.ZombieVillager
//Supports weakness + golden apple curing back into a villager with data, xp, offers and gossip preserved
public class ZombieVillager : Zombie, VillagerDataHolder
{
    private const int VillagerConversionWaitMin = 3600;
    private const int VillagerConversionWaitMax = 6000;
    private const int MaxSpecialBlocksCount = 14;
    private const int SpecialBlockRadius = 4;

    private static readonly EntityDataAccessor<bool> DataConvertingId =
        new(19, EntityDataSerializers.BooleanId);

    private static readonly EntityDataAccessor<VillagerData> DataVillagerData =
        new(20, EntityDataSerializers.VillagerDataId);

    private static readonly EntityDataAccessor<bool> DataVillagerDataFinalized =
        new(21, EntityDataSerializers.BooleanId);

    private int _villagerConversionTime = -1;
    private Guid? _conversionStarter;
    private ServerPlayer? _conversionStarterPlayer;
    private GossipContainer? _gossips;
    private MerchantOffers? _tradeOffers;
    private int _villagerXp;

    //ConversionPlayerResolver looks up the online curing player by UUID after a save/load, installed by the dedicated server
    //Maps to vanilla ServerLevel.getPlayerByUUID used when finishing the conversion
    public static Func<ServerLevel, Guid, ServerPlayer?>? ConversionPlayerResolver { get; set; }

    public ZombieVillager(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataConvertingId, false);
        SyncedData.Define(DataVillagerData, InitializeZombieVillagerData(GetRandom()));
        SyncedData.Define(DataVillagerDataFinalized, false);
    }

    private static VillagerData InitializeZombieVillagerData(NacreCraft.Util.Random.RandomSource random)
    {
        var data = VillagerData.CreateDefault();
        var profession = BuiltInRegistries.VILLAGER_PROFESSION.GetRandom(random);
        return profession is not null ? data.WithProfession(profession) : data;
    }

    protected override bool ConvertsInWater => false;

    public bool IsConverting() => SyncedData.Get(DataConvertingId);

    public VillagerData GetVillagerData() => SyncedData.Get(DataVillagerData);

    public void SetVillagerData(VillagerData data)
    {
        var current = GetVillagerData();
        if (current.Profession.UnwrapKey() != data.Profession.UnwrapKey())
            _tradeOffers = null;
        SyncedData.Set(DataVillagerData, data);
    }

    public bool GetVillagerDataFinalized() => SyncedData.Get(DataVillagerDataFinalized);

    public void SetVillagerDataFinalized(bool finalized) => SyncedData.Set(DataVillagerDataFinalized, finalized);

    public void FinalizeVillagerType(ServerLevel level, BlockPos pos)
    {
        if (GetVillagerDataFinalized()) return;
        var key = level.GetBiome(pos) is { } biome ? VillagerType.ByBiome(biome) : VillagerType.PLAINS;
        var holder = BuiltInRegistries.VILLAGER_TYPE.Get(key)
                     ?? BuiltInRegistries.VILLAGER_TYPE.GetOrCreateHolder(key.Identifier);
        SetVillagerData(GetVillagerData().WithType(holder));
        SetVillagerDataFinalized(true);
    }

    //FinalizeSpawn finalizes the zombie villager's biome type when spawned, maps to vanilla ZombieVillager.finalizeSpawn
    public override SpawnGroupData? FinalizeSpawn(ServerLevel level, EntitySpawnReason spawnReason,
        SpawnGroupData? groupData)
    {
        FinalizeVillagerType(level, BlockPosition());
        return base.FinalizeSpawn(level, spawnReason, groupData);
    }

    public int GetVillagerXp() => _villagerXp;

    public void SetVillagerXp(int villagerXp) => _villagerXp = Math.Max(0, villagerXp);

    public void SetTradeOffers(MerchantOffers tradeOffers) => _tradeOffers = tradeOffers;

    public void SetGossips(GossipContainer gossips) => _gossips = gossips;

    public void SetVillagerConversionTime(int conversionTime) => _villagerConversionTime = conversionTime;

    public override InteractionResult MobInteract(Player player, InteractionHand hand)
    {
        var stack = player.GetItemInHand(hand);
        if (!stack.IsEmpty() && stack.GetItem().Id.Path == "golden_apple")
        {
            if (HasEffect(MobEffects.WEAKNESS))
            {
                stack.Shrink(1);
                if (Level is ServerLevel)
                    StartConverting(player.Uuid,
                        GetRandom().NextInt(VillagerConversionWaitMax - VillagerConversionWaitMin + 1)
                        + VillagerConversionWaitMin, player as ServerPlayer);
                return InteractionResult.SuccessServer;
            }
            return InteractionResult.Consume;
        }
        return base.MobInteract(player, hand);
    }

    private void StartConverting(Guid? player, int time, ServerPlayer? playerRef = null)
    {
        _conversionStarter = player;
        _conversionStarterPlayer = playerRef;
        _villagerConversionTime = time;
        SyncedData.Set(DataConvertingId, true);
        RemoveEffect(MobEffects.WEAKNESS);
        AddEffect(new MobEffectInstance(MobEffects.STRENGTH, time, 0, false, true));
        BroadcastEntityEvent(EntityEvent.ZOMBIE_CONVERTING);
        PlaySound(SoundEvents.ZombieVillagerCure, 1.0f + GetRandom().NextFloat(),
            GetRandom().NextFloat() * 0.7f + 0.3f);
    }

    public override void Tick()
    {
        if (Level is ServerLevel level && IsAlive() && IsConverting())
        {
            var amount = GetConversionProgress();
            _villagerConversionTime -= amount;
            if (_villagerConversionTime <= 0)
                FinishConversion(level);
        }
        base.Tick();
    }

    private int GetConversionProgress()
    {
        var amount = 1;
        if (GetRandom().NextFloat() >= 0.01f) return amount;
        var specialBlocksCount = 0;
        var origin = BlockPosition();
        for (var xx = origin.X - SpecialBlockRadius; xx < origin.X + SpecialBlockRadius && specialBlocksCount < MaxSpecialBlocksCount; xx++)
        for (var yy = origin.Y - SpecialBlockRadius; yy < origin.Y + SpecialBlockRadius && specialBlocksCount < MaxSpecialBlocksCount; yy++)
        for (var zz = origin.Z - SpecialBlockRadius; zz < origin.Z + SpecialBlockRadius && specialBlocksCount < MaxSpecialBlocksCount; zz++)
        {
            if (Level is not ServerLevel level) return amount;
            var state = level.GetBlockState(new BlockPos(xx, yy, zz));
            if (state is not { } blockState) continue;
            var path = blockState.Owner.Id.Path;
            if (path == "iron_bars" || path.EndsWith("_bed", StringComparison.Ordinal))
            {
                if (GetRandom().NextFloat() < 0.3f) amount++;
                specialBlocksCount++;
            }
        }
        return amount;
    }

    private void FinishConversion(ServerLevel level)
    {
        if (EntityTypes.VILLAGER.Create(level) is not Villager villager) return;
        ConversionType.SINGLE.Convert(this, villager, ConversionParams.Single(this, false, false));
        villager.SetVillagerDataFinalized(GetVillagerDataFinalized());
        villager.SetVillagerData(GetVillagerData());
        if (!GetVillagerDataFinalized()) villager.FinalizeVillagerType(level, villager.BlockPosition());
        if (_gossips is not null) villager.SetGossips(_gossips);
        if (_tradeOffers is not null) villager.SetOffers(_tradeOffers.Copy());
        villager.SetVillagerXp(_villagerXp);
        villager.FinalizeSpawn(level, EntitySpawnReason.CONVERSION, null);
        villager.RefreshBrain(level);
        villager.AddEffect(new MobEffectInstance(MobEffects.NAUSEA, 200, 0, false, true));
        var curingPlayer = _conversionStarterPlayer;
        if (curingPlayer is null && _conversionStarter is { } starter && ConversionPlayerResolver is { } resolver)
            curingPlayer = resolver(level, starter);
        if (curingPlayer is not null)
        {
            _conversionStarterPlayer = curingPlayer;
            CriteriaTriggers.CuredZombieVillager.Trigger(curingPlayer);
            villager.OnReputationEventFrom(ReputationEventType.ZombieVillagerCured, curingPlayer);
        }
        level.AddEntity(villager);
        level.LevelEvent(LevelEvent.SoundZombieConverted, BlockPosition(), 0);
        Discard();
    }

    public override float GetVoicePitch()
    {
        if (IsBaby) return (GetRandom().NextFloat() - GetRandom().NextFloat()) * 0.2f + 2.0f;
        return (GetRandom().NextFloat() - GetRandom().NextFloat()) * 0.2f + 1.0f;
    }

    public override SoundEvent? GetAmbientSound() => SoundEvents.ZombieVillagerAmbient;
    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.ZombieVillagerHurt;
    public override SoundEvent? GetDeathSound() => SoundEvents.ZombieVillagerDeath;
    public override SoundEvent? GetStepSound() => SoundEvents.ZombieVillagerStep;

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        var dataJson = VillagerData.CODEC.EncodeStart(JsonOps.Instance, GetVillagerData()).GetOrThrow()?.ToJsonString()
                       ?? throw new InvalidOperationException("Failed to encode villager data");
        tag.PutString("VillagerDataJson", dataJson);
        tag.PutBoolean("VillagerDataFinalized", GetVillagerDataFinalized());
        if (_tradeOffers is { Count: > 0 })
        {
            var offers = MerchantOffers.Codec.EncodeStart(JsonOps.Instance, _tradeOffers).GetOrThrow();
            tag.PutString("OffersJson", offers?.ToJsonString() ?? "[]");
        }
        if (_gossips is not null) tag.Put("Gossips", _gossips.WriteTo());
        tag.PutInt("ConversionTime", IsConverting() ? _villagerConversionTime : -1);
        if (_conversionStarter is { } starter) tag.PutString("ConversionPlayer", starter.ToString());
        tag.PutInt("Xp", _villagerXp);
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
        var offersJson = tag.GetStringValue("OffersJson");
        if (!string.IsNullOrEmpty(offersJson))
        {
            var parsed = JsonOps.Parse(offersJson);
            if (parsed.IsSuccess)
                _tradeOffers = MerchantOffers.Codec.Parse(JsonOps.Instance, parsed.GetOrThrow()).GetOrThrow();
        }
        if (tag.GetList("Gossips") is { } gossipList)
            _gossips = GossipContainer.ReadFrom(gossipList);
        var conversionTime = tag.GetIntOr("ConversionTime", -1);
        if (conversionTime != -1)
        {
            var starter = Guid.TryParse(tag.GetStringValue("ConversionPlayer"), out var parsedStarter)
                ? parsedStarter
                : (Guid?)null;
            _conversionStarter = starter;
            _villagerConversionTime = conversionTime;
            SyncedData.Set(DataConvertingId, true);
        }
        else
        {
            SyncedData.Set(DataConvertingId, false);
            _villagerConversionTime = -1;
        }
        _villagerXp = tag.GetIntOr("Xp", 0);
    }
}
