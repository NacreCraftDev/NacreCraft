using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Items;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using RegistryPigSoundVariant = NacreCraft.Registry.PigSoundVariant;
using RegistryPigVariant = NacreCraft.Registry.PigVariant;

namespace NacreCraft.Game.World.Entity.Animal.Pig;

//Pig a rideable farm animal with data-driven model and sound variants, maps to vanilla net.minecraft.world.entity.animal.pig.Pig
//AI goals, riding input and the lightning conversion are not wired yet; they are listed in the batch notes
public class Pig : Animal, ItemSteerable, Leashable
{
    //Metadata indices are NC-local; the vanilla metadata prefix is not ported
    private static readonly EntityDataAccessor<int> DataBoostTime =
        new(18, EntityDataSerializers.IntId);

    private static readonly EntityDataAccessor<Holder<RegistryPigVariant>> DataVariantId =
        new(19, EntityDataSerializers.PigVariantId);

    private static readonly EntityDataAccessor<Holder<RegistryPigSoundVariant>> DataSoundVariantId =
        new(20, EntityDataSerializers.PigSoundVariantId);

    //Baby dimensions: 0.45 square with the vanilla eye height, maps to vanilla BABY_DIMENSIONS
    private static readonly EntityDimensions BabyDimensions =
        EntityDimensions.Scalable(0.45f, 0.45f).WithEyeHeight(0.40625f);

    private readonly ItemBasedSteering _steering;

    public Pig(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataBoostTime, 0);
        SyncedData.Define(DataVariantId, DefaultVariant());
        SyncedData.Define(DataSoundVariantId, DefaultSoundVariant());
        _steering = new ItemBasedSteering(SyncedData, DataBoostTime);
    }

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(0, new FloatGoal(this));
        GoalSelector.AddGoal(1, new PanicGoal(this, 1.25));
        GoalSelector.AddGoal(3, new BreedGoal(this, 1.0));
        GoalSelector.AddGoal(4, new TemptGoal(this, 1.2, stack => IsItem(stack, "carrot_on_a_stick"), false));
        GoalSelector.AddGoal(4, new TemptGoal(this, 1.2, stack => stack.Is(ItemTags.PigFood), false));
        GoalSelector.AddGoal(5, new FollowParentGoal(this, 1.1));
        GoalSelector.AddGoal(6, new WaterAvoidingRandomStrollGoal(this, 1.0));
        GoalSelector.AddGoal(7, new LookAtPlayerGoal(this, typeof(Player), 6.0f));
        GoalSelector.AddGoal(8, new RandomLookAroundGoal(this));
    }

    //IsItem whether the stack holds the named item, the item table is name driven in NC
    private static bool IsItem(ItemStack stack, string id)
        => !stack.IsEmpty() && stack.GetItem().Id == Identifier.WithDefaultNamespace(id);

    private static Holder<RegistryPigVariant> DefaultVariant()
    {
        var registry = BuiltInRegistries.PIG_VARIANT;
        return registry.Get(PigVariants.Default.Identifier) ?? registry.GetAny()
            ?? throw new InvalidOperationException("Pig variant registry is empty; PigVariants.Bootstrap must run first");
    }

    private static Holder<RegistryPigSoundVariant> DefaultSoundVariant()
    {
        var registry = BuiltInRegistries.PIG_SOUND_VARIANT;
        return registry.Get(PigSoundVariants.Classic.Identifier) ?? registry.GetAny()
            ?? throw new InvalidOperationException(
                "Pig sound variant registry is empty; PigSoundVariants.Bootstrap must run first");
    }

    public Holder<RegistryPigVariant> GetVariant() => SyncedData.Get(DataVariantId);

    public void SetVariant(Holder<RegistryPigVariant> variant) => SyncedData.Set(DataVariantId, variant);

    public Holder<RegistryPigSoundVariant> GetSoundVariant() => SyncedData.Get(DataSoundVariantId);

    public void SetSoundVariant(Holder<RegistryPigSoundVariant> soundVariant)
        => SyncedData.Set(DataSoundVariantId, soundVariant);

    //GetSoundSet the sound set matching the current age, maps to vanilla getSoundSet
    public PigSoundVariant.PigSoundSet GetSoundSet()
    {
        var sounds = (PigSoundVariant)GetSoundVariant().Value;
        return IsBaby ? sounds.BabySounds : sounds.AdultSounds;
    }

    public override SoundEvent? GetAmbientSound() => GetSoundSet().AmbientSound;

    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => GetSoundSet().HurtSound;

    public override SoundEvent? GetDeathSound() => GetSoundSet().DeathSound;

    public override SoundEvent? GetStepSound() => GetSoundSet().StepSound;

    public override bool IsFood(ItemStack stack) => stack.Is(ItemTags.PigFood);

    public override AgeableMob? GetBreedOffspring(ServerLevel level, AgeableMob partner)
    {
        var baby = (Pig?)EntityTypes.PIG.Create(level);
        if (baby is not null && partner is Pig otherPig)
            baby.SetVariant(GetRandom().NextBoolean() ? GetVariant() : otherPig.GetVariant());
        return baby;
    }

    public override InteractionResult MobInteract(Player player, InteractionHand hand)
    {
        var hasFood = IsFood(player.GetItemInHand(hand));
        if (!hasFood && IsSaddled() && !IsVehicle && !player.IsSecondaryUseActive())
        {
            if (Level is ServerLevel) player.StartRiding(this);
            return InteractionResult.Success;
        }
        var result = base.MobInteract(player, hand);
        return result.ConsumesAction ? result : InteractionResult.Pass;
    }

    //GetControllingPassenger a saddled pig is steered by a player holding a carrot on a stick, maps to vanilla Pig.getControllingPassenger
    public override LivingEntity? GetControllingPassenger()
    {
        if (IsSaddled() && GetFirstPassenger() is Player player)
        {
            var carrot = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("carrot_on_a_stick"));
            if (carrot is not null && player.IsHolding(carrot)) return player;
        }
        return base.GetControllingPassenger();
    }

    public override void OnSyncedDataUpdated<T>(EntityDataAccessor<T> accessor)
    {
        if (accessor.Index == DataBoostTime.Index && accessor.SerializerId == DataBoostTime.SerializerId
            && Level is not ServerLevel)
            _steering.OnSynced();
        base.OnSyncedDataUpdated(accessor);
    }

    //Boost starts a carrot-on-a-stick boost, maps to vanilla boost
    public bool Boost() => _steering.Boost(GetRandom());

    //GetDefaultDimensions the baby box is smaller, maps to vanilla getDefaultDimensions
    public EntityDimensions GetDefaultDimensions(Pose pose)
        => IsBaby ? BabyDimensions : EntityDimensions.Scalable((float)Width, (float)Height);

    Vec3 Leashable.GetLeashOffset() => new(0.0, 0.6f * EyeHeight, Width * 0.4f);

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        if (GetVariant().UnwrapKey() is { } variantKey)
            tag.PutString("variant", variantKey.Identifier.ToString());
        if (GetSoundVariant().UnwrapKey() is { } soundKey)
            tag.PutString("sound_variant", soundKey.Identifier.ToString());
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        var variantId = tag.GetStringValue("variant");
        if (Identifier.TryParse(variantId) is { } variantLocation
            && BuiltInRegistries.PIG_VARIANT.GetHolder(variantLocation) is { } variant)
            SetVariant(variant);
        var soundVariantId = tag.GetStringValue("sound_variant");
        if (Identifier.TryParse(soundVariantId) is { } soundLocation
            && BuiltInRegistries.PIG_SOUND_VARIANT.GetHolder(soundLocation) is { } soundVariant)
            SetSoundVariant(soundVariant);
    }
}
