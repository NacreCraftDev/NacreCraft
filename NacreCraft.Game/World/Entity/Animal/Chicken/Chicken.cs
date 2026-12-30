using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Loot;
using NacreCraft.Game.World.Pathfinder;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Storage;
using RegistryChickenSoundVariant = NacreCraft.Registry.ChickenSoundVariant;
using RegistryChickenVariant = NacreCraft.Registry.ChickenVariant;

namespace NacreCraft.Game.World.Entity.Animal.Chicken;

//Chicken a data-driven model/sound variant chicken that lays eggs and can be a jockey, maps to vanilla net.minecraft.world.entity.animal.chicken.Chicken
//AI goals, wing flapping distance hooks and the gift loot table are not wired yet; they are listed in the batch notes
public class Chicken : Animal
{
    private static readonly EntityDataAccessor<Holder<RegistryChickenVariant>> DataVariantId =
        new(18, EntityDataSerializers.ChickenVariantId);

    private static readonly EntityDataAccessor<Holder<RegistryChickenSoundVariant>> DataSoundVariantId =
        new(19, EntityDataSerializers.ChickenSoundVariantId);

    private static readonly EntityDimensions BabyDimensions =
        EntityDimensions.Scalable(0.3f, 0.4f).WithEyeHeight(0.28125f);

    //Wing animation state, maps to the vanilla flap fields
    public float Flap;
    public float FlapSpeed;
    public float OFlapSpeed;
    public float OFlap;
    public float Flapping = 1f;

    public int EggTime;
    public bool IsChickenJockey;

    public Chicken(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataVariantId, DefaultVariant());
        SyncedData.Define(DataSoundVariantId, DefaultSoundVariant());
        EggTime = GetRandom().NextInt(6000) + 6000;
        SetPathfindingMalus(PathType.WATER, 0f);
    }

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(0, new FloatGoal(this));
        GoalSelector.AddGoal(1, new PanicGoal(this, 1.4));
        GoalSelector.AddGoal(2, new BreedGoal(this, 1.0));
        GoalSelector.AddGoal(3, new TemptGoal(this, 1.0, stack => stack.Is(ItemTags.ChickenFood), false));
        GoalSelector.AddGoal(4, new FollowParentGoal(this, 1.1));
        GoalSelector.AddGoal(5, new WaterAvoidingRandomStrollGoal(this, 1.0));
        GoalSelector.AddGoal(6, new LookAtPlayerGoal(this, typeof(Player), 6.0f));
        GoalSelector.AddGoal(7, new RandomLookAroundGoal(this));
    }

    private static Holder<RegistryChickenVariant> DefaultVariant()
    {
        var registry = BuiltInRegistries.CHICKEN_VARIANT;
        return registry.Get(ChickenVariants.Default.Identifier) ?? registry.GetAny()
            ?? throw new InvalidOperationException(
                "Chicken variant registry is empty; ChickenVariants.Bootstrap must run first");
    }

    private static Holder<RegistryChickenSoundVariant> DefaultSoundVariant()
    {
        var registry = BuiltInRegistries.CHICKEN_SOUND_VARIANT;
        return registry.Get(ChickenSoundVariants.Classic.Identifier) ?? registry.GetAny()
            ?? throw new InvalidOperationException(
                "Chicken sound variant registry is empty; ChickenSoundVariants.Bootstrap must run first");
    }

    public Holder<RegistryChickenVariant> GetVariant() => SyncedData.Get(DataVariantId);

    public void SetVariant(Holder<RegistryChickenVariant> variant) => SyncedData.Set(DataVariantId, variant);

    public Holder<RegistryChickenSoundVariant> GetSoundVariant() => SyncedData.Get(DataSoundVariantId);

    public void SetSoundVariant(Holder<RegistryChickenSoundVariant> soundVariant)
        => SyncedData.Set(DataSoundVariantId, soundVariant);

    //GetSoundSet the sound set matching the current age, maps to vanilla getSoundSet
    public ChickenSoundVariant.ChickenSoundSet GetSoundSet()
    {
        var sounds = (ChickenSoundVariant)GetSoundVariant().Value;
        return IsBaby ? sounds.BabySounds : sounds.AdultSounds;
    }

    public override SoundEvent? GetAmbientSound() => GetSoundSet().AmbientSound;

    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => GetSoundSet().HurtSound;

    public override SoundEvent? GetDeathSound() => GetSoundSet().DeathSound;

    public override SoundEvent? GetStepSound() => GetSoundSet().StepSound;

    public override bool IsFood(ItemStack stack) => stack.Is(ItemTags.ChickenFood);

    public override AgeableMob? GetBreedOffspring(ServerLevel level, AgeableMob partner)
    {
        var baby = (Chicken?)EntityTypes.CHICKEN.Create(level);
        if (baby is not null && partner is Chicken otherChicken)
            baby.SetVariant(GetRandom().NextBoolean() ? GetVariant() : otherChicken.GetVariant());
        return baby;
    }

    public EntityDimensions GetDefaultDimensions(Pose pose)
        => IsBaby ? BabyDimensions : EntityDimensions.Scalable((float)Width, (float)Height);

    public override void Tick()
    {
        base.Tick();
        OFlap = Flap;
        OFlapSpeed = FlapSpeed;
        FlapSpeed += (OnGround ? -1f : 4f) * 0.3f;
        FlapSpeed = Math.Clamp(FlapSpeed, 0f, 1f);
        if (!OnGround && Flapping < 1f) Flapping = 1f;
        Flapping *= 0.9f;
        Flap += Flapping * 2f;

        if (Level is not ServerLevel serverLevel || IsDeadOrDying || IsBaby || IsChickenJockey) return;
        if (--EggTime > 0) return;
        if (!DropFromGiftLootTable(serverLevel, BuiltInLootTables.ChickenLay,
                stack => SpawnAtLocation(serverLevel, stack, 0f)))
            SpawnAtLocation(serverLevel, StackOf("egg"), 0f);
        PlaySound(SoundEvents.ChickenEgg, 1f, (GetRandom().NextFloat() - GetRandom().NextFloat()) * 0.2f + 1f);
        EggTime = GetRandom().NextInt(6000) + 6000;
    }

    private static ItemStack StackOf(string id)
    {
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace(id))
                   ?? throw new InvalidOperationException("Missing item " + id);
        return new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutBoolean("IsChickenJockey", IsChickenJockey);
        tag.PutInt("EggLayTime", EggTime);
        if (GetVariant().UnwrapKey() is { } variantKey)
            tag.PutString("variant", variantKey.Identifier.ToString());
        if (GetSoundVariant().UnwrapKey() is { } soundKey)
            tag.PutString("sound_variant", soundKey.Identifier.ToString());
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        IsChickenJockey = tag.GetBooleanOr("IsChickenJockey", false);
        if (tag.GetInt("EggLayTime") is { } eggTime) EggTime = eggTime.Value;
        var variantId = tag.GetStringValue("variant");
        if (Identifier.TryParse(variantId) is { } variantLocation
            && BuiltInRegistries.CHICKEN_VARIANT.GetHolder(variantLocation) is { } variant)
            SetVariant(variant);
        var soundVariantId = tag.GetStringValue("sound_variant");
        if (Identifier.TryParse(soundVariantId) is { } soundLocation
            && BuiltInRegistries.CHICKEN_SOUND_VARIANT.GetHolder(soundLocation) is { } soundVariant)
            SetSoundVariant(soundVariant);
    }
}
