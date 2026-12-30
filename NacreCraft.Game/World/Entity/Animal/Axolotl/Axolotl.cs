using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Navigation;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Particle;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;
using EntityAttribute = NacreCraft.Registry.EntityAttribute.Attributes;

namespace NacreCraft.Game.World.Entity.Animal.Axolotl;

//Axolotl an amphibious breedable animal that hunts aquatic mobs, plays dead and can be bucketed, maps to vanilla net.minecraft.world.entity.animal.axolotl.Axolotl
public sealed class Axolotl : Animal, Bucketable
{
    public const int TotalPlaydeadTime = 200;
    public const double PlayerRegenDetectionRange = 20.0;
    public const int RareVariantChance = 1200;
    public const int RegenBuffMaxDuration = 2400;
    private const int MaxAirSupplyValue = 6000;
    private const int RehydrateAirSupply = 1800;

    private static readonly EntityDataAccessor<int> DataVariant = new(18, EntityDataSerializers.IntId);
    private static readonly EntityDataAccessor<bool> DataPlayingDead = new(19, EntityDataSerializers.BooleanId);
    private static readonly EntityDataAccessor<bool> DataFromBucket = new(20, EntityDataSerializers.BooleanId);
    private static readonly EntityDimensions BabyDimensions =
        EntityDimensions.Scalable(0.375f, 0.21f).WithEyeHeight(0.09375f);

    private int _airSupply = MaxAirSupplyValue;
    private int _playDeadTicks;
    private long _huntingCooldown;

    public Axolotl(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataVariant, (int)AxolotlVariant.Lucy);
        SyncedData.Define(DataPlayingDead, false);
        SyncedData.Define(DataFromBucket, false);
        SetPathfindingMalus(NacreCraft.Game.World.Pathfinder.PathType.WATER, 0f);
        MoveControl = new FishMoveControl(this);
    }

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(2, new BreedGoal(this, 1.0));
        GoalSelector.AddGoal(3, new TemptGoal(this, 1.0, stack => stack.Is(ItemTags.AxolotlFood), false));
        GoalSelector.AddGoal(4, new FollowParentGoal(this, 1.1));
    }

    protected override PathNavigation CreateNavigation(ServerLevel level)
        => new AmphibiousPathNavigation(this, level);

    public AxolotlVariant GetVariant() => AxolotlVariantCodecs.ById(SyncedData.Get(DataVariant));

    public void SetVariant(AxolotlVariant variant) => SyncedData.Set(DataVariant, (int)variant);

    public bool IsPlayingDead() => SyncedData.Get(DataPlayingDead);

    public void SetPlayingDead(bool playingDead) => SyncedData.Set(DataPlayingDead, playingDead);

    public bool FromBucket() => SyncedData.Get(DataFromBucket);

    public void SetFromBucket(bool fromBucket) => SyncedData.Set(DataFromBucket, fromBucket);

    public int GetMaxAirSupply() => MaxAirSupplyValue;

    public int GetAirSupply() => _airSupply;

    public void SetAirSupply(int value) => _airSupply = Math.Clamp(value, -20, MaxAirSupplyValue);

    public void Rehydrate() => SetAirSupply(Math.Min(_airSupply + RehydrateAirSupply, MaxAirSupplyValue));

    public override bool CanBeLeashed() => true;

    public override bool RequiresCustomPersistence() => base.RequiresCustomPersistence() || FromBucket();

    public override bool RemoveWhenFarAway(double distSqr) => !FromBucket() && !HasCustomName;

    public override bool IsFood(ItemStack stack) => stack.Is(ItemTags.AxolotlFood);

    public override double Width => IsBaby ? 0.375 : base.Width;

    public override double Height => IsBaby ? 0.21 : base.Height;

    public override double EyeHeight => IsBaby ? 0.09375 : 0.2751;

    public EntityDimensions GetDefaultDimensions(Pose pose)
        => IsBaby ? BabyDimensions : EntityDimensions.Scalable((float)base.Width, (float)base.Height).WithEyeHeight(0.2751f);

    public override bool CheckSpawnObstruction(ServerLevel level)
    {
        var collision = new NacreCraft.Game.World.Phys.Collision.LevelCollisionGetter(level,
            level.MinBuildHeight >> 4, (level.MaxBuildHeight - level.MinBuildHeight) >> 4);
        return collision.IsUnobstructed(this, NacreCraft.Primitives.Phys.Shapes.Create(BoundingBox));
    }

    //CheckAxolotlSpawnRules axolotls spawn on clay blocks, maps to vanilla Axolotl.checkAxolotlSpawnRules
    public static bool CheckAxolotlSpawnRules(EntityType<object> type, ServerLevel level,
        EntitySpawnReason spawnReason, BlockPos pos, NacreCraft.Util.Random.RandomSource random)
        => level.GetBlockState(pos.Offset(0, -1, 0)) is { } below
           && below.Is(NacreCraft.Game.World.Level.Block.BlockTags.AxolotlsSpawnableOn);

    //ApplyDefaultPhysics swims with water drag while submerged and freezes in place while playing dead
    protected override void ApplyDefaultPhysics()
    {
        if (IsPlayingDead())
        {
            Velocity = Vec3.Zero;
            return;
        }
        if (IsInWater)
        {
            Move(Velocity);
            var velocity = Velocity;
            Velocity = new Vec3(velocity.X * 0.9, velocity.Y * 0.9, velocity.Z * 0.9);
            return;
        }
        base.ApplyDefaultPhysics();
    }

    public override void Tick()
    {
        if (IsPlayingDead())
        {
            if (_playDeadTicks-- <= 0) SetPlayingDead(false);
            Velocity = Vec3.Zero;
        }
        base.Tick();
        if (Level is ServerLevel level && IsAlive() && !NoAi) HandleAirSupply(level);
    }

    private void HandleAirSupply(ServerLevel level)
    {
        if (!IsInWaterOrRain(level))
        {
            _airSupply--;
            if (_airSupply <= -20)
            {
                _airSupply = 0;
                HurtServer(level, DamageSources().DryOut(), 2f);
            }
        }
        else
        {
            _airSupply = MaxAirSupplyValue;
        }
    }

    public override void PlayAmbientSound()
    {
        if (IsPlayingDead()) return;
        base.PlayAmbientSound();
    }

    public override SoundEvent? GetAmbientSound()
        => IsInWater ? SoundEvents.AxolotlIdleWater : SoundEvents.AxolotlIdleAir;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.AxolotlHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.AxolotlDeath;

    public SoundEvent GetPickupSound() => SoundEvents.BucketFillAxolotl;

    public ItemStack GetBucketItemStack()
    {
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("axolotl_bucket"))
                   ?? throw new InvalidOperationException("Missing item axolotl_bucket");
        return new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
    }

    public override bool HurtServer(ServerLevel level, DamageSource source, float amount)
    {
        var currentHealth = Health;
        if (!NoAi && GetRandom().NextInt(3) == 0
            && (GetRandom().NextInt(3) < amount || currentHealth / MaxHealth < 0.5f)
            && amount < currentHealth && IsInWater
            && (source.CausingEntity is not null || source.DirectEntity is not null)
            && !IsPlayingDead())
        {
            SetPlayingDead(true);
            _playDeadTicks = TotalPlaydeadTime;
        }
        return base.HurtServer(level, source, amount);
    }

    public override InteractionResult MobInteract(Player player, InteractionHand hand)
    {
        var stack = player.GetItemInHand(hand);
        if (IsFood(stack) && CanFallInLove())
        {
            if (Level is ServerLevel)
            {
                SetInLove(player);
                if (stack.GetItem().Id == Identifier.WithDefaultNamespace("tropical_fish_bucket"))
                {
                    var waterBucket = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("water_bucket"));
                    if (waterBucket is not null)
                        player.SetItemInHand(hand, new ItemStack(waterBucket.BuiltInRegistryHolder, 1, DataComponentPatch.Empty));
                }
                else
                {
                    stack.Shrink(1);
                }
            }
            return InteractionResult.SuccessServer;
        }
        return Bucketable.TryBucketMobPickup(player, hand, this) ?? base.MobInteract(player, hand);
    }

    public override AgeableMob? GetBreedOffspring(ServerLevel level, AgeableMob partner)
    {
        if (EntityTypes.AXOLOTL.Create(level) is not Axolotl baby) return null;
        var variant = GetRandom().NextInt(RareVariantChance) == 0
            ? AxolotlVariantCodecs.RandomSpawnVariant(GetRandom(), false)
            : GetRandom().NextBoolean()
                ? GetVariant()
                : partner is Axolotl other ? other.GetVariant() : GetVariant();
        baby.SetVariant(variant);
        baby.SetPersistenceRequired();
        return baby;
    }

    public override SpawnGroupData? FinalizeSpawn(ServerLevel level, EntitySpawnReason spawnReason,
        SpawnGroupData? groupData)
    {
        if (spawnReason == EntitySpawnReason.BUCKET) return groupData;
        var isBaby = false;
        if (groupData is AxolotlGroupData existing)
        {
            if (existing.GroupSize >= 2) isBaby = true;
        }
        else
        {
            groupData = new AxolotlGroupData(
                AxolotlVariantCodecs.RandomSpawnVariant(GetRandom(), true),
                AxolotlVariantCodecs.RandomSpawnVariant(GetRandom(), true));
        }
        SetVariant(((AxolotlGroupData)groupData).GetVariant(GetRandom()));
        if (isBaby) SetAge(-24000);
        return base.FinalizeSpawn(level, spawnReason, groupData);
    }

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level || IsPlayingDead() || NoAi) return;
        if (_huntingCooldown > 0) _huntingCooldown--;
        var target = GetTargetUnchecked();
        if (target is not null && !target.IsAlive()) target = null;
        if (target is null && _huntingCooldown <= 0)
        {
            target = FindHuntTarget(level);
            SetTarget(target);
        }
        if (target is null || !target.IsAlive()) return;
        GetNavigation().MoveTo(target, 1.0);
        if (IsWithinMeleeAttackRange(target))
        {
            if (DoHurtTarget(level, target))
                PlaySound(SoundEvents.AxolotlAttack, 1f, 1f);
        }
    }

    private LivingEntity? FindHuntTarget(ServerLevel level)
    {
        var candidates = level.GetEntitiesOfClass<LivingEntity>(BoundingBox.Inflate(16.0, 8.0, 16.0),
            candidate => !ReferenceEquals(candidate, this) && candidate.IsAlive()
                         && (candidate is not Player player
                             || (player.GameMode != NacreCraft.Game.World.Level.GameType.Creative.Id
                                 && player.GameMode != NacreCraft.Game.World.Level.GameType.Spectator.Id)));
        LivingEntity? hunt = null;
        var closestHunt = double.MaxValue;
        LivingEntity? hostile = null;
        var closestHostile = double.MaxValue;
        foreach (var candidate in candidates)
        {
            var type = candidate.Type;
            if (type is null) continue;
            var holder = BuiltInRegistries.ENTITY_TYPE.WrapAsHolder(type);
            var distance = Pos.DistanceToSqr(candidate.Pos);
            if (BuiltInRegistries.ENTITY_TYPE.Get(EntityTypeTags.AXOLOTL_ALWAYS_HOSTILES)?.Contains(holder) == true
                && distance < closestHostile)
            {
                hostile = candidate;
                closestHostile = distance;
            }
            else if (_huntingCooldown <= 0
                     && BuiltInRegistries.ENTITY_TYPE.Get(EntityTypeTags.AXOLOTL_HUNT_TARGETS)?.Contains(holder) == true
                     && distance < closestHunt)
            {
                hunt = candidate;
                closestHunt = distance;
            }
        }
        return hostile ?? hunt;
    }

    public override bool KilledEntity(ServerLevel level, LivingEntity entity, DamageSource source)
    {
        var result = base.KilledEntity(level, entity, source);
        if (entity.Type is { } type
            && BuiltInRegistries.ENTITY_TYPE.Get(EntityTypeTags.AXOLOTL_HUNT_TARGETS)?.Contains(
                BuiltInRegistries.ENTITY_TYPE.WrapAsHolder(type)) == true)
            _huntingCooldown = 2400;
        if (entity.LastDamageSource?.CausingEntity is Player killer
            && level.GetEntitiesOfClass<Player>(BoundingBox.Inflate(PlayerRegenDetectionRange, 8.0, PlayerRegenDetectionRange))
                .Contains(killer))
            ApplySupportingEffects(killer);
        return result;
    }

    //ApplySupportingEffects grants regeneration and clears mining fatigue on a nearby player, maps to vanilla applySupportingEffects
    public void ApplySupportingEffects(Player player)
    {
        var existing = player.GetEffect(MobEffects.REGENERATION);
        if (existing is null || existing.EndsWithin(RegenBuffMaxDuration - 1))
        {
            var previous = existing?.Duration ?? 0;
            var duration = Math.Min(RegenBuffMaxDuration, 100 + previous);
            player.AddEffect(new MobEffectInstance(MobEffects.REGENERATION, duration, 0, false, true));
        }
        player.RemoveEffect(MobEffects.MINING_FATIGUE);
    }

    public override void ApplyImplicitComponents(DataComponentGetter components)
    {
        base.ApplyImplicitComponents(components);
        if (components.Get<object>(DataComponents.AXOLOTL_VARIANT) is AxolotlVariant variant)
            SetVariant(variant);
    }

    public void SaveToBucketTag(ItemStack bucket)
    {
        Bucketable.SaveDefaultDataToBucketTag(this, bucket);
        bucket.Set<object>(DataComponents.AXOLOTL_VARIANT, GetVariant());
        var existing = bucket.Get(DataComponents.BUCKET_ENTITY_DATA) as CustomData ?? CustomData.Empty;
        var updated = existing.Update(tag =>
        {
            tag.PutInt("Age", GetAge());
            tag.PutBoolean("AgeLocked", IsAgeLocked());
            if (_huntingCooldown > 0) tag.PutLong("HuntingCooldown", _huntingCooldown);
        });
        if (!updated.IsEmpty) bucket.Set(DataComponents.BUCKET_ENTITY_DATA, updated);
    }

    public void LoadFromBucketTag(CompoundTag tag)
    {
        Bucketable.LoadDefaultDataFromBucketTag(this, tag);
        SetAge(tag.GetIntOr("Age", 0));
        SetAgeLocked(tag.GetBooleanOr("AgeLocked", false));
        _huntingCooldown = tag.GetLong("HuntingCooldown")?.Value ?? 0;
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("Variant", (int)GetVariant());
        tag.PutBoolean("FromBucket", FromBucket());
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetVariant(AxolotlVariantCodecs.ById(tag.GetIntOr("Variant", 0)));
        SetFromBucket(tag.GetBooleanOr("FromBucket", false));
    }

    public sealed class AxolotlGroupData : AgeableMobGroupData
    {
        public IReadOnlyList<AxolotlVariant> Variants { get; }

        public int GroupSize => Variants.Count;

        public AxolotlGroupData(params AxolotlVariant[] variants) : base(false) => Variants = variants;

        public AxolotlVariant GetVariant(NacreCraft.Util.Random.RandomSource random)
            => Variants[random.NextInt(Variants.Count)];
    }
}
