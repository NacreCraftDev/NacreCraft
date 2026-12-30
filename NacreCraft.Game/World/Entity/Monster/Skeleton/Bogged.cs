using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Loot;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster.Skeleton;

//Bogged a mossy skeleton with poison arrows, a longer attack interval and shearable mushrooms, maps to vanilla net.minecraft.world.entity.monster.skeleton.Bogged
public class Bogged : AbstractSkeleton, Shearable
{
    private static readonly EntityDataAccessor<bool> DataShearedId = new(16, EntityDataSerializers.BooleanId);

    public Bogged(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataShearedId, false);
    }

    protected override int GetAttackInterval() => 70;

    protected override AbstractArrow GetArrow()
    {
        var arrow = base.GetArrow();
        arrow.AddEffect(new MobEffectInstance(MobEffects.POISON, 100, 0, false, true));
        return arrow;
    }

    public bool IsSheared() => SyncedData.Get(DataShearedId);

    public void SetSheared(bool sheared) => SyncedData.Set(DataShearedId, sheared);

    public bool ReadyForShearing() => !IsSheared();

    public void Shear(ServerLevel level, SoundSource source, ItemStack tool)
    {
        if (!ReadyForShearing()) return;
        SetSheared(true);
        PlaySound(SoundEvents.BoggedShear, 1f, 1f);
        if (DropFromGiftLootTable(level, BuiltInLootTables.BoggedShear,
                stack => SpawnAtLocation(level, stack, 1.0f)))
            return;
        var mushroom = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("brown_mushroom"));
        if (mushroom is not null)
            for (var i = 0; i < 2; i++)
                SpawnAtLocation(level, new ItemStack(mushroom.BuiltInRegistryHolder, 1, DataComponentPatch.Empty), 1.0f);
    }

    public override InteractionResult MobInteract(Player player, InteractionHand hand)
    {
        var stack = player.GetItemInHand(hand);
        if (!stack.IsEmpty() && stack.GetItem().Id.Path == "shears" && ReadyForShearing())
        {
            if (Level is ServerLevel serverLevel) Shear(serverLevel, SoundSource.Players, stack);
            return InteractionResult.SuccessServer;
        }
        return base.MobInteract(player, hand);
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutBoolean("sheared", IsSheared());
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetSheared(tag.GetBooleanOr("sheared", false));
    }

    public override SoundEvent? GetAmbientSound() => SoundEvents.BoggedAmbient;
    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => SoundEvents.BoggedHurt;
    public override SoundEvent? GetDeathSound() => SoundEvents.BoggedDeath;
    public override SoundEvent? GetStepSound() => SoundEvents.BoggedStep;
}
