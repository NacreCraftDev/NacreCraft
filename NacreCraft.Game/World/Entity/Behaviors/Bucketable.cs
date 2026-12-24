using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.Advancements.Triggers;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Nbt;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Entity;

//Bucketable an entity that can be caught in a bucket, maps to vanilla net.minecraft.world.entity.Bucketable
//The entity-specific tag hooks are abstract; the default data helpers store the common mob flags, name and health on the bucket
public interface Bucketable
{
    bool FromBucket();

    void SetFromBucket(bool fromBucket);

    void SaveToBucketTag(ItemStack bucket);

    void LoadFromBucketTag(CompoundTag tag);

    ItemStack GetBucketItemStack();

    SoundEvent GetPickupSound();

    //SaveDefaultDataToBucketTag stores the shared mob state on the bucket, maps to vanilla saveDefaultDataToBucketTag
    static void SaveDefaultDataToBucketTag(Mob entity, ItemStack bucket)
    {
        if (entity.CustomName is { } customName)
            bucket.Set(DataComponents.CUSTOM_NAME, NacreCraft.Network.Chat.Component.Literal(customName));
        var existing = bucket.Get(DataComponents.BUCKET_ENTITY_DATA) as CustomData ?? CustomData.Empty;
        var updated = existing.Update(tag =>
        {
            if (entity.NoAi) tag.PutBoolean("NoAI", true);
            if (entity.Silent) tag.PutBoolean("Silent", true);
            if (entity.NoGravity) tag.PutBoolean("NoGravity", true);
            if (entity.Glowing) tag.PutBoolean("Glowing", true);
            if (entity.Invulnerable) tag.PutBoolean("Invulnerable", true);
            if (entity.PersistenceRequired) tag.PutBoolean("PersistenceRequired", true);
            tag.PutFloat("Health", entity.Health);
        });
        if (!updated.IsEmpty) bucket.Set(DataComponents.BUCKET_ENTITY_DATA, updated);
    }

    //LoadDefaultDataFromBucketTag restores the shared mob state, maps to vanilla loadDefaultDataFromBucketTag
    static void LoadDefaultDataFromBucketTag(Mob entity, CompoundTag tag)
    {
        if (tag.Contains("NoAI")) entity.NoAi = tag.GetBooleanOr("NoAI", false);
        if (tag.Contains("Silent")) entity.Silent = tag.GetBooleanOr("Silent", false);
        if (tag.Contains("NoGravity")) entity.NoGravity = tag.GetBooleanOr("NoGravity", false);
        if (tag.Contains("Glowing")) entity.Glowing = tag.GetBooleanOr("Glowing", false);
        if (tag.Contains("Invulnerable")) entity.Invulnerable = tag.GetBooleanOr("Invulnerable", false);
        if (tag.GetBooleanOr("PersistenceRequired", false)) entity.SetPersistenceRequired();
        if (tag.Contains("Health")) entity.SetHealth(tag.GetFloatValue("Health"));
    }

    //BucketMobPickup catches the entity when the held item is a water bucket, maps to vanilla bucketMobPickup
    //A null result means the interaction should pass through to the normal entity interaction
    static InteractionResult? BucketMobPickup<T>(Player player, InteractionHand hand, T pickupEntity)
        where T : LivingEntity, Bucketable
    {
        var held = player.GetItemInHand(hand);
        if (!pickupEntity.CanBePickedUpWithBucket(held) || !pickupEntity.IsAlive()) return null;
        var bucket = pickupEntity.GetBucketItemStack();
        pickupEntity.SaveToBucketTag(bucket);
        pickupEntity.PlaySound(pickupEntity.GetPickupSound(), 1f, 1f);
        var result = NacreCraft.Game.World.Items.ItemUtils.CreateFilledResult(held, player, bucket, false);
        player.SetItemInHand(hand, result);
        if (player is ServerPlayer serverPlayer) CriteriaTriggers.FilledBucket.Trigger(serverPlayer, bucket);
        if (pickupEntity is Leashable leashable) leashable.DropLeash();
        pickupEntity.Discard();
        return InteractionResult.Success;
    }

    //Non-generic pickup entry used by the entity interaction dispatcher when only the base LivingEntity is known
    //Maps to the same vanilla bucketMobPickup path
    static InteractionResult? TryBucketMobPickup(Player player, InteractionHand hand, LivingEntity pickupEntity)
    {
        if (pickupEntity is not Bucketable bucketable) return null;
        var held = player.GetItemInHand(hand);
        if (!bucketable.CanBePickedUpWithBucket(held) || !pickupEntity.IsAlive()) return null;
        var bucket = bucketable.GetBucketItemStack();
        bucketable.SaveToBucketTag(bucket);
        pickupEntity.PlaySound(bucketable.GetPickupSound(), 1f, 1f);
        var result = NacreCraft.Game.World.Items.ItemUtils.CreateFilledResult(held, player, bucket, false);
        player.SetItemInHand(hand, result);
        if (player is ServerPlayer serverPlayer) CriteriaTriggers.FilledBucket.Trigger(serverPlayer, bucket);
        if (pickupEntity is Leashable leashable) leashable.DropLeash();
        pickupEntity.Discard();
        return InteractionResult.Success;
    }

    //CanBePickedUpWithBucket whether the held stack may catch this entity, maps to vanilla canBePickedUpWithBucket
    bool CanBePickedUpWithBucket(ItemStack itemStack)
        => itemStack.GetItem() == BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("water_bucket"));
}
