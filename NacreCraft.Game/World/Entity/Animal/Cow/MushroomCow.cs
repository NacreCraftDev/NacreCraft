using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Loot;
using NacreCraft.Nbt;
using NacreCraft.Network;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Animal.Cow;

//MushroomCow a cow that can be milked into mushroom stew and sheared back into a cow, maps to vanilla net.minecraft.world.entity.animal.cow.MushroomCow
//Thunder conversion, brown-mushroom stew feeding and particles are not wired yet; they are listed in the batch notes
public class MushroomCow : AbstractCow, Shearable
{
    //Variant red/brown mushroom kind, maps to vanilla MushroomCow.Variant
    public enum Variant
    {
        Red,
        Brown,
    }

    //VariantCodec persistence codec encoding the variant by its lowercase name, maps to vanilla Variant.CODEC
    public static readonly Codec<Variant> VariantCodec = new StringEnumCodec<Variant>(
        (Variant.Red, "red"), (Variant.Brown, "brown"));

    //VariantStreamCodec network codec by variant id, maps to vanilla Variant.STREAM_CODEC
    public static readonly StreamCodec<FriendlyByteBuf, Variant> VariantStreamCodec =
        ByteBufCodecs.IdMapper(id => id == 1 ? Variant.Brown : Variant.Red,
            variant => variant == Variant.Brown ? 1 : 0);

    private const int MutateChance = 1024;

    private static readonly EntityDataAccessor<int> DataType = new(18, EntityDataSerializers.IntId);

    private static readonly EntityDimensions MushroomBabyDimensions =
        EntityDimensions.Scalable(0.45f, 0.7f).WithEyeHeight(0.69f);

    public MushroomCow(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataType, 0);
    }

    public Variant GetVariant() => SyncedData.Get(DataType) == 1 ? Variant.Brown : Variant.Red;

    public void SetVariant(Variant variant) => SyncedData.Set(DataType, variant == Variant.Brown ? 1 : 0);

    private static string VariantName(Variant variant) => variant == Variant.Brown ? "brown" : "red";

    private static Variant VariantByName(string name) => name == "brown" ? Variant.Brown : Variant.Red;

    public override InteractionResult MobInteract(Player player, InteractionHand hand)
    {
        var stack = player.GetItemInHand(hand);
        if (IsItem(stack, "bowl") && !IsBaby)
        {
            var filled = ItemUtils.CreateFilledResult(stack, player, StackOf("mushroom_stew"), false);
            player.SetItemInHand(hand, filled);
            return InteractionResult.Success;
        }
        if (IsItem(stack, "shears") && ReadyForShearing())
        {
            if (Level is ServerLevel serverLevel) Shear(serverLevel, SoundSource.Players, stack);
            return InteractionResult.Success;
        }
        return base.MobInteract(player, hand);
    }

    public bool ReadyForShearing() => !IsBaby;

    public void Shear(ServerLevel level, SoundSource source, ItemStack tool)
    {
        if (!ReadyForShearing()) return;
        PlaySound(SoundEvents.MooshroomShear, 1f, 1f);
        var cow = (Cow?)EntityTypes.COW.Create(level);
        if (cow is not null)
        {
            ConversionType.SINGLE.Convert(this, cow, ConversionParams.Single(this, false, false));
            level.AddEntity(cow);
            Discard();
        }
        if (DropFromGiftLootTable(level, BuiltInLootTables.MooshroomShear,
                stack => SpawnAtLocation(level, stack, 1.0f)))
            return;
        var dropId = GetVariant() == Variant.Brown ? "brown_mushroom" : "red_mushroom";
        for (var i = 0; i < 5; i++) SpawnAtLocation(level, StackOf(dropId), 1.0f);
    }

    public override AgeableMob? GetBreedOffspring(ServerLevel level, AgeableMob partner)
    {
        var baby = (MushroomCow?)EntityTypes.MOOSHROOM.Create(level);
        if (baby is not null) baby.SetVariant(GetOffspringVariant(partner as MushroomCow));
        return baby;
    }

    private Variant GetOffspringVariant(MushroomCow? mate)
    {
        var variant = GetVariant();
        var mateVariant = mate?.GetVariant() ?? Variant.Red;
        if (variant == mateVariant && GetRandom().NextInt(MutateChance) == 0)
            return variant == Variant.Brown ? Variant.Red : Variant.Brown;
        return GetRandom().NextBoolean() ? variant : mateVariant;
    }

    public override EntityDimensions GetDefaultDimensions(Pose pose)
        => IsBaby ? MushroomBabyDimensions : base.GetDefaultDimensions(pose);

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutString("Type", VariantName(GetVariant()));
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetVariant(VariantByName(tag.GetStringValue("Type")));
    }
}
