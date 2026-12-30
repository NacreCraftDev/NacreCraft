using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Entity.Animal.Chicken;
using NacreCraft.Game.World.Entity.Npc.Villager;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;

namespace NacreCraft.Game.World.Entity.Monster.Zombie;

//Zombie the base hostile undead mob, maps to vanilla net.minecraft.world.entity.monster.zombie.Zombie
//Reinforcements, door breaking, villager infection, baby jockeys and underwater conversion are wired; infection death-loot ordering follows the NC KilledEntity post-death hook
public class Zombie : Monster
{
    private static readonly EntityDataAccessor<bool> DataBabyId = new(16, EntityDataSerializers.BooleanId);
    private static readonly EntityDataAccessor<int> DataSpecialTypeId = new(17, EntityDataSerializers.IntId);
    private static readonly EntityDataAccessor<bool> DataDrownedConversionId = new(18, EntityDataSerializers.BooleanId);
    private static readonly EntityDimensions BabyDimensions = EntityDimensions.Scalable(0.49f, 0.98f).WithEyeHeight(0.775f);

    private bool _canBreakDoors;
    private int _inWaterTime = -1;
    private int _conversionTime = -1;
    private BreakDoorGoal? _breakDoorGoal;

    public Zombie(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataBabyId, false);
        SyncedData.Define(DataSpecialTypeId, 0);
        SyncedData.Define(DataDrownedConversionId, false);
    }

    //OnAddedToLevel applies the vanilla spawn rolls: baby chance, door-breaking chance and the baby chicken jockey
    public override void OnAddedToLevel(object level)
    {
        base.OnAddedToLevel(level);
        if (level is not ServerLevel serverLevel) return;
        if (GetRandom().NextFloat() < 0.05f) SetBaby(true);
        SetCanBreakDoors(GetRandom().NextFloat() < 0.1f);
        if (!IsBaby || GetRandom().NextFloat() >= 0.05f) return;
        var chickens = serverLevel.GetEntitiesOfClass<Chicken>(BoundingBox.Inflate(5.0, 3.0, 5.0),
            chicken => !chicken.IsVehicle && !chicken.IsRemoved);
        var mount = chickens.FirstOrDefault();
        if (mount is null)
        {
            mount = (Chicken?)EntityTypes.CHICKEN.Create(serverLevel);
            if (mount is null) return;
            mount.Pos = Pos;
            serverLevel.AddEntity(mount);
        }
        mount.IsChickenJockey = true;
        StartRiding(mount);
    }

    protected override void RegisterGoals()
    {
        _breakDoorGoal = new BreakDoorGoal(this);
        GoalSelector.AddGoal(3, new MeleeAttackGoal(this, 1.0, false));
        GoalSelector.AddGoal(7, new WaterAvoidingRandomStrollGoal(this, 1.0));
        GoalSelector.AddGoal(8, new LookAtPlayerGoal(this, typeof(Player), 8.0f));
        GoalSelector.AddGoal(8, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new HurtByTargetGoal(this).SetAlertOthers(typeof(ZombifiedPiglin)));
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(Player), true));
    }

    public bool CanBreakDoors() => _canBreakDoors;

    public void SetCanBreakDoors(bool canBreakDoors)
    {
        if (_canBreakDoors == canBreakDoors) return;
        _canBreakDoors = canBreakDoors;
        if (NavigationOrNull is { } navigation) navigation.SetCanOpenDoors(canBreakDoors);
        if (_breakDoorGoal is null) return;
        if (canBreakDoors) GoalSelector.AddGoal(1, _breakDoorGoal);
        else GoalSelector.RemoveGoal(_breakDoorGoal);
    }

    public void SetBaby(bool baby)
    {
        IsBaby = baby;
        SyncedData.Set(DataBabyId, baby);
    }

    public bool IsUnderWaterConverting() => SyncedData.Get(DataDrownedConversionId);

    public override bool IsInWater
        => Level is ServerLevel level && level.GetFluidState(BlockPosition()).IsWater;

    protected virtual bool ConvertsInWater => true;

    protected virtual bool ShouldBurnInDay => true;

    public override void Tick()
    {
        if (ShouldBurnInDay && !IsOnFire && Level is ServerLevel burnLevel
            && burnLevel.DayTime % 24000 < 12000 && burnLevel.CanSeeSky(BlockPosition()) && !IsInWater)
            IgniteForSeconds(8f);
        base.Tick();
        if (Level is not ServerLevel serverLevel) return;
        if (IsUnderWaterConverting())
        {
            if (--_conversionTime < 0) ConvertToDrowned(serverLevel);
        }
        else if (ConvertsInWater)
        {
            if (IsInWater)
            {
                if (++_inWaterTime >= 600)
                {
                    _inWaterTime = 0;
                    _conversionTime = 300;
                    SyncedData.Set(DataDrownedConversionId, true);
                }
            }
            else
            {
                _inWaterTime = -1;
            }
        }
    }

    public override bool HurtServer(ServerLevel level, DamageSource source, float amount)
    {
        if (!base.HurtServer(level, source, amount)) return false;
        var target = GetTarget() ?? source.CausingEntity as LivingEntity;
        if (target is null || level.DifficultyName != "hard") return true;
        if (GetRandom().NextFloat() >= (float)GetAttributeValue(EntityAttributes.SpawnReinforcements)) return true;
        if (!TrySpawnReinforcement(level, target)) return true;
        var charge = Attributes?.GetInstance(EntityAttributes.SpawnReinforcements);
        if (charge is not null) charge.SetBaseValue(Math.Max(0.0, charge.BaseValue - 0.05));
        return true;
    }

    //TrySpawnReinforcement spawns one zombie of the same type near the fight, maps to the reinforcement loop of hurtServer
    private bool TrySpawnReinforcement(ServerLevel level, LivingEntity target)
    {
        var origin = BlockPosition();
        for (var attempt = 0; attempt < 50; attempt++)
        {
            var x = origin.X + (GetRandom().NextInt(34) + 7) * (GetRandom().NextBoolean() ? 1 : -1);
            var y = origin.Y + (GetRandom().NextInt(34) + 7) * (GetRandom().NextBoolean() ? 1 : -1);
            var z = origin.Z + (GetRandom().NextInt(34) + 7) * (GetRandom().NextBoolean() ? 1 : -1);
            var pos = new BlockPos(x, y, z);
            if (level.GetBlockState(pos.Offset(0, -1, 0)) is not { IsAir: false }) continue;
            if (level.GetBlockState(pos) is not { IsAir: true }) continue;
            if (level.GetBlockState(pos.Offset(0, 1, 0)) is not { IsAir: true }) continue;
            if (Type?.Create(level) is not Zombie reinforcement) continue;
            reinforcement.Pos = new Vec3(x + 0.5, y, z + 0.5);
            reinforcement.FinalizeSpawn(level, EntitySpawnReason.REINFORCEMENT, null);
            reinforcement.SetTarget(target);
            level.AddEntity(reinforcement);
            return true;
        }
        return false;
    }

    //ConvertToDrowned turns this zombie into a drowned, maps to vanilla doUnderWaterConversion
    protected virtual void ConvertToDrowned(ServerLevel level)
    {
        var drowned = (Drowned?)EntityTypes.DROWNED.Create(level);
        if (drowned is null) return;
        ConversionType.SINGLE.Convert(this, drowned, ConversionParams.Single(this, true, true));
        drowned.FinalizeSpawn(level, EntitySpawnReason.CONVERSION, null);
        level.AddEntity(drowned);
        level.LevelEvent(1040, BlockPosition(), 0);
        Discard();
    }

    //KilledEntity turns a villager killed by this zombie into a zombie villager on normal/hard difficulty, maps to vanilla killedEntity
    public override bool KilledEntity(ServerLevel level, LivingEntity entity, DamageSource source)
    {
        var perished = base.KilledEntity(level, entity, source);
        if ((level.DifficultyName == "normal" || level.DifficultyName == "hard") && entity is Villager villager)
        {
            if (level.DifficultyName != "hard" && GetRandom().NextBoolean()) return perished;
            if (ConvertVillagerToZombieVillager(level, villager)) perished = false;
        }
        return perished;
    }

    //ConvertVillagerToZombieVillager converts a villager into a zombie villager carrying data/gossip/offers/xp
    //Maps to vanilla convertVillagerToZombieVillager; the NC death flow has already dropped loot before KilledEntity fires
    public bool ConvertVillagerToZombieVillager(ServerLevel level, Villager villager)
    {
        if (EntityTypes.ZOMBIE_VILLAGER.Create(level) is not ZombieVillager zombieVillager) return false;
        ConversionType.SINGLE.Convert(villager, zombieVillager, ConversionParams.Single(villager, true, true));
        zombieVillager.SetVillagerDataFinalized(villager.GetVillagerDataFinalized());
        if (!zombieVillager.GetVillagerDataFinalized())
            zombieVillager.FinalizeVillagerType(level, zombieVillager.BlockPosition());
        zombieVillager.SetVillagerData(villager.GetVillagerData());
        zombieVillager.SetGossips(villager.Gossips.Copy());
        zombieVillager.SetTradeOffers(villager.GetOffers().Copy());
        zombieVillager.SetVillagerXp(villager.GetVillagerXp());
        zombieVillager.FinalizeSpawn(level, EntitySpawnReason.CONVERSION, null);
        level.AddEntity(zombieVillager);
        level.LevelEvent(1026, BlockPosition(), 0);
        villager.Discard();
        return true;
    }

    public EntityDimensions GetDefaultDimensions(Pose pose)
        => IsBaby ? BabyDimensions : EntityDimensions.Scalable((float)Width, (float)Height);

    public override SoundEvent? GetAmbientSound() => SoundEvents.ZombieAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.ZombieHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.ZombieDeath;

    public override SoundEvent? GetStepSound() => SoundEvents.ZombieStep;

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutBoolean("IsBaby", IsBaby);
        tag.PutBoolean("CanBreakDoors", _canBreakDoors);
        tag.PutInt("InWaterTime", _inWaterTime);
        tag.PutInt("DrownedConversionTime", IsUnderWaterConverting() ? _conversionTime : -1);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetBaby(tag.GetBooleanOr("IsBaby", false));
        SetCanBreakDoors(tag.GetBooleanOr("CanBreakDoors", false));
        _inWaterTime = tag.GetIntOr("InWaterTime", -1);
        _conversionTime = tag.GetIntOr("DrownedConversionTime", -1);
        if (_conversionTime != -1) SyncedData.Set(DataDrownedConversionId, true);
    }
}
