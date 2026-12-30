using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Loot;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Entity.Animal.Fish;

//Cod a schooling fish that drops itself and can be bucketed, maps to vanilla net.minecraft.world.entity.animal.fish.Cod
public sealed class Cod : AbstractSchoolingFish
{
    public Cod(EntityType<object> type) : base(type)
    {
    }

    public override ItemStack GetBucketItemStack() => BucketStack("cod_bucket");

    public override SoundEvent? GetAmbientSound() => SoundEvents.CodAmbient;

    public override SoundEvent? GetDeathSound() => SoundEvents.CodDeath;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.CodHurt;

    protected override SoundEvent GetFlopSound() => SoundEvents.CodFlop;
}

//Salmon a schooling fish with small/medium/large size variants preserved in its bucket, maps to vanilla net.minecraft.world.entity.animal.fish.Salmon
public sealed class Salmon : AbstractSchoolingFish
{
    //Salmon DATA_TYPE follows AbstractFish's FROM_BUCKET at id 16
    private static readonly EntityDataAccessor<int> DataType = new(17, EntityDataSerializers.IntId);

    public Salmon(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataType, (int)SalmonVariant.Medium);
    }

    public override int GetMaxSchoolSize() => 5;

    public override ItemStack GetBucketItemStack() => BucketStack("salmon_bucket");

    public override SoundEvent? GetAmbientSound() => SoundEvents.SalmonAmbient;

    public override SoundEvent? GetDeathSound() => SoundEvents.SalmonDeath;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.SalmonHurt;

    protected override SoundEvent GetFlopSound() => SoundEvents.SalmonFlop;

    public SalmonVariant GetVariant() => SyncedData.Get(DataType) switch
    {
        0 => SalmonVariant.Small,
        2 => SalmonVariant.Large,
        _ => SalmonVariant.Medium,
    };

    public void SetVariant(SalmonVariant variant) => SyncedData.Set(DataType, variant switch
    {
        SalmonVariant.Small => 0,
        SalmonVariant.Large => 2,
        _ => 1,
    });

    public float GetSalmonScale() => GetVariant() switch
    {
        SalmonVariant.Small => 0.5f,
        SalmonVariant.Large => 1.5f,
        _ => 1.0f,
    };

    public override double Width => base.Width * GetSalmonScale();

    public override double Height => base.Height * GetSalmonScale();

    public override double EyeHeight => base.EyeHeight * GetSalmonScale();

    public override void ApplyImplicitComponents(DataComponentGetter components)
    {
        base.ApplyImplicitComponents(components);
        if (components.Get<object>(DataComponents.SALMON_SIZE) is SalmonVariant variant)
            SetVariant(variant);
    }

    public void SaveToBucketTag(ItemStack bucket)
    {
        Bucketable.SaveDefaultDataToBucketTag(this, bucket);
        bucket.Set<object>(DataComponents.SALMON_SIZE, GetVariant());
    }

    public override SpawnGroupData? FinalizeSpawn(ServerLevel level, EntitySpawnReason spawnReason,
        SpawnGroupData? groupData)
    {
        var roll = GetRandom().NextInt(95);
        SetVariant(roll < 30 ? SalmonVariant.Small : roll < 80 ? SalmonVariant.Medium : SalmonVariant.Large);
        return base.FinalizeSpawn(level, spawnReason, groupData);
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutString("type", GetVariant() switch
        {
            SalmonVariant.Small => "small",
            SalmonVariant.Large => "large",
            _ => "medium",
        });
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetVariant(tag.GetStringValue("type") switch
        {
            "small" => SalmonVariant.Small,
            "large" => SalmonVariant.Large,
            _ => SalmonVariant.Medium,
        });
    }
}

//Pufferfish a fish that inflates near scary mobs and poisons anything it touches, maps to vanilla net.minecraft.world.entity.animal.fish.Pufferfish
public sealed class Pufferfish : AbstractFish
{
    public const int StateSmall = 0;
    public const int StateMid = 1;
    public const int StateFull = 2;

    //Pufferfish metadata id 17, after AbstractFish's FROM_BUCKET at 16
    private static readonly EntityDataAccessor<int> DataPuffState = new(17, EntityDataSerializers.IntId);
    private int _inflateCounter;
    private int _deflateTimer;

    public Pufferfish(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataPuffState, StateSmall);
    }

    public int GetPuffState() => SyncedData.Get(DataPuffState);

    public void SetPuffState(int state) => SyncedData.Set(DataPuffState, Math.Clamp(state, StateSmall, StateFull));

    public override ItemStack GetBucketItemStack() => BucketStack("pufferfish_bucket");

    protected override void RegisterGoals()
    {
        base.RegisterGoals();
        GoalSelector.AddGoal(1, new PufferfishPuffGoal(this));
    }

    public override void Tick()
    {
        if (Level is ServerLevel level && IsAlive() && !NoAi)
        {
            if (_inflateCounter > 0)
            {
                if (GetPuffState() == StateSmall)
                {
                    PlaySound(SoundEvents.PufferFishBlowUp, GetSoundVolume(), GetVoicePitch());
                    SetPuffState(StateMid);
                }
                else if (_inflateCounter > 40 && GetPuffState() == StateMid)
                {
                    PlaySound(SoundEvents.PufferFishBlowUp, GetSoundVolume(), GetVoicePitch());
                    SetPuffState(StateFull);
                }
                _inflateCounter++;
            }
            else if (GetPuffState() != StateSmall)
            {
                if (_deflateTimer > 60 && GetPuffState() == StateFull)
                {
                    PlaySound(SoundEvents.PufferFishBlowOut, GetSoundVolume(), GetVoicePitch());
                    SetPuffState(StateMid);
                }
                else if (_deflateTimer > 100 && GetPuffState() == StateMid)
                {
                    PlaySound(SoundEvents.PufferFishBlowOut, GetSoundVolume(), GetVoicePitch());
                    SetPuffState(StateSmall);
                }
                _deflateTimer++;
            }
        }
        base.Tick();
    }

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level || !IsAlive() || GetPuffState() <= StateSmall) return;
        foreach (var mob in level.GetEntitiesOfClass<Mob>(BoundingBox.Inflate(0.3, 0.3, 0.3), t => t.IsAlive()))
            Touch(level, mob);
    }

    private void Touch(ServerLevel level, Mob mob)
    {
        var puffState = GetPuffState();
        if (!mob.HurtServer(level, DamageSources().MobAttack(this), 1 + puffState)) return;
        mob.AddEffect(new NacreCraft.Game.World.Effect.MobEffectInstance(
            NacreCraft.Game.World.Effect.MobEffects.POISON, 60 * puffState, 0, false, true));
        PlaySound(SoundEvents.PufferFishSting, 1f, 1f);
    }

    public override void PlayerTouch(Player player)
    {
        var puffState = GetPuffState();
        if (Level is ServerLevel level && puffState > 0
            && player.HurtServer(level, DamageSources().MobAttack(this), 1 + puffState))
        {
            player.AddEffect(new NacreCraft.Game.World.Effect.MobEffectInstance(
                NacreCraft.Game.World.Effect.MobEffects.POISON, 60 * puffState, 0, false, true));
            if (!Silent && player is ServerPlayer serverPlayer)
                serverPlayer.Connection.Send(new ClientboundGameEventPacket(GameEventType.PufferFishSting, 0f));
        }
    }

    public override SoundEvent? GetDeathSound() => SoundEvents.PufferFishDeath;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.PufferFishHurt;

    protected override SoundEvent GetFlopSound() => SoundEvents.PufferFishFlop;

    private float GetScale() => GetPuffState() switch
    {
        StateMid => 0.7f,
        StateFull => 1.0f,
        _ => 0.5f,
    };

    public override double Width => base.Width * GetScale();

    public override double Height => base.Height * GetScale();

    public override double EyeHeight => base.EyeHeight * GetScale();

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("PuffState", GetPuffState());
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetPuffState(Math.Min(tag.GetIntOr("PuffState", 0), StateFull));
    }

    private static bool IsScary(LivingEntity target)
    {
        if (target is Player player && player.GameMode == NacreCraft.Game.World.Level.GameType.Creative.Id) return false;
        var type = target.Type;
        if (type is null) return true;
        return BuiltInRegistries.ENTITY_TYPE.Get(EntityTypeTags.NOT_SCARY_FOR_PUFFERFISH)?.Contains(
            BuiltInRegistries.ENTITY_TYPE.WrapAsHolder(type)) != true;
    }

    private sealed class PufferfishPuffGoal : Goal
    {
        private readonly Pufferfish _fish;

        public PufferfishPuffGoal(Pufferfish fish) => _fish = fish;

        public override bool CanUse()
        {
            if (_fish.Level is not ServerLevel level) return false;
            var entities = level.GetEntitiesOfClass<LivingEntity>(_fish.BoundingBox.Inflate(2.0, 2.0, 2.0),
                target => IsScary(target));
            return entities.Count > 0;
        }

        public override void Start()
        {
            _fish._inflateCounter = 1;
            _fish._deflateTimer = 0;
        }

        public override void Stop() => _fish._inflateCounter = 0;
    }
}

//TropicalFish a schooling fish with packed pattern and dye colors preserved in its bucket, maps to vanilla net.minecraft.world.entity.animal.fish.TropicalFish
public sealed class TropicalFish : AbstractSchoolingFish
{
    //TropicalFish metadata id 17, after AbstractFish's FROM_BUCKET at 16
    private static readonly EntityDataAccessor<int> DataVariant = new(17, EntityDataSerializers.IntId);

    public static readonly Variant DefaultVariant = new(TropicalFishPattern.Kob, DyeColor.White, DyeColor.White);

    public static readonly IReadOnlyList<Variant> CommonVariants = new[]
    {
        new Variant(TropicalFishPattern.Stripey, DyeColor.Orange, DyeColor.Gray),
        new Variant(TropicalFishPattern.Flopper, DyeColor.Gray, DyeColor.Gray),
        new Variant(TropicalFishPattern.Flopper, DyeColor.Gray, DyeColor.Blue),
        new Variant(TropicalFishPattern.Clayfish, DyeColor.White, DyeColor.Gray),
        new Variant(TropicalFishPattern.Sunstreak, DyeColor.Blue, DyeColor.Gray),
        new Variant(TropicalFishPattern.Kob, DyeColor.Orange, DyeColor.White),
        new Variant(TropicalFishPattern.Spotty, DyeColor.Pink, DyeColor.LightBlue),
        new Variant(TropicalFishPattern.Blockfish, DyeColor.Purple, DyeColor.Yellow),
        new Variant(TropicalFishPattern.Clayfish, DyeColor.White, DyeColor.Red),
        new Variant(TropicalFishPattern.Spotty, DyeColor.White, DyeColor.Yellow),
        new Variant(TropicalFishPattern.Glitter, DyeColor.White, DyeColor.Gray),
        new Variant(TropicalFishPattern.Clayfish, DyeColor.White, DyeColor.Orange),
        new Variant(TropicalFishPattern.Dasher, DyeColor.Cyan, DyeColor.Pink),
        new Variant(TropicalFishPattern.Brinely, DyeColor.Lime, DyeColor.LightBlue),
        new Variant(TropicalFishPattern.Betty, DyeColor.Red, DyeColor.White),
        new Variant(TropicalFishPattern.Snooper, DyeColor.Gray, DyeColor.Red),
        new Variant(TropicalFishPattern.Blockfish, DyeColor.Red, DyeColor.White),
        new Variant(TropicalFishPattern.Flopper, DyeColor.White, DyeColor.Yellow),
        new Variant(TropicalFishPattern.Kob, DyeColor.Red, DyeColor.White),
        new Variant(TropicalFishPattern.Sunstreak, DyeColor.Gray, DyeColor.White),
        new Variant(TropicalFishPattern.Dasher, DyeColor.Cyan, DyeColor.Yellow),
        new Variant(TropicalFishPattern.Flopper, DyeColor.Yellow, DyeColor.Yellow),
    };

    private bool _isSchool = true;

    public TropicalFish(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataVariant, DefaultVariant.PackedId);
    }

    public static int PackVariant(TropicalFishPattern pattern, DyeColor baseColor, DyeColor patternColor)
        => ((int)pattern & 0xFFFF) | ((baseColor.Id & 0xFF) << 16) | ((patternColor.Id & 0xFF) << 24);

    public static DyeColor GetBaseColor(int packedVariant) => DyeColor.ById((packedVariant >> 16) & 0xFF);

    public static DyeColor GetPatternColor(int packedVariant) => DyeColor.ById((packedVariant >> 24) & 0xFF);

    public static TropicalFishPattern GetPattern(int packedVariant) => FishVariantCodecs.ById(packedVariant & 0xFFFF);

    public int GetPackedVariant() => SyncedData.Get(DataVariant);

    public void SetPackedVariant(int packed) => SyncedData.Set(DataVariant, packed);

    public DyeColor GetBaseColor() => GetBaseColor(GetPackedVariant());

    public DyeColor GetPatternColor() => GetPatternColor(GetPackedVariant());

    public TropicalFishPattern GetPattern() => GetPattern(GetPackedVariant());

    public override bool IsMaxGroupSizeReached(int groupSize) => !_isSchool;

    public override ItemStack GetBucketItemStack() => BucketStack("tropical_fish_bucket");

    public override SoundEvent? GetAmbientSound() => SoundEvents.TropicalFishAmbient;

    public override SoundEvent? GetDeathSound() => SoundEvents.TropicalFishDeath;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.TropicalFishHurt;

    protected override SoundEvent GetFlopSound() => SoundEvents.TropicalFishFlop;

    public override void ApplyImplicitComponents(DataComponentGetter components)
    {
        base.ApplyImplicitComponents(components);
        var packed = GetPackedVariant();
        if (components.Get<object>(DataComponents.TROPICAL_FISH_PATTERN) is TropicalFishPattern pattern)
            packed = (packed & ~0xFFFF) | ((int)pattern & 0xFFFF);
        if (components.Get<object>(DataComponents.TROPICAL_FISH_BASE_COLOR) is DyeColor baseColor)
            packed = (packed & ~(0xFF << 16)) | ((baseColor.Id & 0xFF) << 16);
        if (components.Get<object>(DataComponents.TROPICAL_FISH_PATTERN_COLOR) is DyeColor patternColor)
            packed = (packed & ~(0xFF << 24)) | ((patternColor.Id & 0xFF) << 24);
        SetPackedVariant(packed);
    }

    public void SaveToBucketTag(ItemStack bucket)
    {
        base.SaveToBucketTag(bucket);
        bucket.Set<object>(DataComponents.TROPICAL_FISH_PATTERN, GetPattern());
        bucket.Set<object>(DataComponents.TROPICAL_FISH_BASE_COLOR, GetBaseColor());
        bucket.Set<object>(DataComponents.TROPICAL_FISH_PATTERN_COLOR, GetPatternColor());
    }

    public override SpawnGroupData? FinalizeSpawn(ServerLevel level, EntitySpawnReason spawnReason,
        SpawnGroupData? groupData)
    {
        groupData = base.FinalizeSpawn(level, spawnReason, groupData);
        var random = level.Random;
        Variant variant;
        if (groupData is TropicalFishGroupData fishGroup)
        {
            variant = fishGroup.Variant;
        }
        else if (random.NextFloat() < 0.9f)
        {
            variant = CommonVariants[random.NextInt(CommonVariants.Count)];
            groupData = new TropicalFishGroupData(this, variant);
        }
        else
        {
            _isSchool = false;
            var patterns = Enum.GetValues<TropicalFishPattern>();
            var colors = DyeColor.Values;
            variant = new Variant(patterns[random.NextInt(patterns.Length)],
                colors[random.NextInt(colors.Count)], colors[random.NextInt(colors.Count)]);
        }
        SetPackedVariant(variant.PackedId);
        return groupData;
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("Variant", GetPackedVariant());
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetPackedVariant(tag.GetIntOr("Variant", DefaultVariant.PackedId));
    }

    public sealed record Variant(TropicalFishPattern Pattern, DyeColor BaseColor, DyeColor PatternColor)
    {
        public Variant(int packedId) : this(GetPattern(packedId), GetBaseColor(packedId), GetPatternColor(packedId))
        {
        }

        public int PackedId => PackVariant(Pattern, BaseColor, PatternColor);
    }

    private sealed class TropicalFishGroupData : AbstractSchoolingFish.SchoolSpawnGroupData
    {
        public Variant Variant { get; }

        public TropicalFishGroupData(TropicalFish leader, Variant variant) : base(leader) => Variant = variant;
    }
}
