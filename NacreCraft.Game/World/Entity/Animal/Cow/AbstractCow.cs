using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Animal.Cow;

//AbstractCow shared cow behavior: food, milking, baby size and sound hooks, maps to vanilla net.minecraft.world.entity.animal.cow.AbstractCow
public abstract class AbstractCow : Animal
{
    //Baby dimensions scale the adult type box by half, maps to vanilla BABY_DIMENSIONS
    protected static readonly EntityDimensions BabyDimensions =
        EntityDimensions.Scalable(0.9f, 1.4f).Scale(0.5f).WithEyeHeight(0.665f);

    protected AbstractCow(EntityType<object> type) : base(type)
    {
    }

    public override bool IsFood(ItemStack stack) => stack.Is(ItemTags.CowFood);

    //GetSoundSet the sound set of this cow, maps to vanilla getSoundSet
    public virtual CowSoundVariant GetSoundSet()
        => (CowSoundVariant)(BuiltInRegistries.COW_SOUND_VARIANT.Get(CowSoundVariants.Classic.Identifier)
            ?? BuiltInRegistries.COW_SOUND_VARIANT.GetAny()
            ?? throw new InvalidOperationException("Cow sound variant registry is empty")).Value;

    public SoundEvent GetAmbientSound() => GetSoundSet().AmbientSound;

    public SoundEvent GetHurtSound() => GetSoundSet().HurtSound;

    public SoundEvent GetDeathSound() => GetSoundSet().DeathSound;

    public SoundEvent GetStepSound() => GetSoundSet().StepSound;

    public virtual float GetSoundVolume() => 0.4f;

    public virtual EntityDimensions GetDefaultDimensions(Pose pose)
        => IsBaby ? BabyDimensions : EntityDimensions.Scalable((float)Width, (float)Height);

    public override InteractionResult MobInteract(Player player, InteractionHand hand)
    {
        var stack = player.GetItemInHand(hand);
        if (IsItem(stack, "bucket") && !IsBaby)
        {
            var filled = ItemUtils.CreateFilledResult(stack, player, StackOf("milk_bucket"));
            player.SetItemInHand(hand, filled);
            return InteractionResult.Success;
        }
        return base.MobInteract(player, hand);
    }

    //IsItem whether the stack holds the named item, the item table is name driven in NC
    protected static bool IsItem(ItemStack stack, string id)
        => !stack.IsEmpty() && stack.GetItem().Id == Identifier.WithDefaultNamespace(id);

    //StackOf builds a single default stack of the named item
    protected static ItemStack StackOf(string id, int count = 1)
    {
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace(id))
                   ?? throw new InvalidOperationException("Missing item " + id);
        return new ItemStack(item.BuiltInRegistryHolder, count, DataComponentPatch.Empty);
    }
}
