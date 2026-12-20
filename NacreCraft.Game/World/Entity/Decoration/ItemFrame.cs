using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Decoration;

//ItemFrame an item frame, maps to vanilla net.minecraft.world.entity.decoration.ItemFrame
//The displayed stack and rotation are stored; interaction/placement sounds and map rendering are not ported
public class ItemFrame : HangingEntity
{
    private readonly EntityType<object> _type;
    private ItemStack _item = ItemStack.Empty;
    private int _rotation;

    public ItemFrame(EntityType<object> type, BlockPos pos, Direction direction) : base(pos, direction)
        => _type = type;

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    public ItemStack Item => _item;

    public int Rotation => _rotation;

    public virtual void SetItem(ItemStack stack)
        => _item = stack.IsEmpty() ? ItemStack.Empty : stack.CopyWithCount(1);

    public void SetRotation(int rotation) => _rotation = ((rotation % 8) + 8) % 8;

    public override bool IsPickable => true;

    //Interact places an item into an empty frame or rotates the displayed item, maps to vanilla ItemFrame.interact
    public InteractionResult Interact(Player player, InteractionHand hand)
    {
        if (IsRemoved) return InteractionResult.Pass;
        var held = player.GetItemInHand(hand);
        if (!_item.IsEmpty())
        {
            SetRotation(_rotation + 1);
            PlaySound(SoundEvents.ItemFrameRotateItem, 1f, 1f);
            return InteractionResult.Success;
        }
        if (held.IsEmpty()) return InteractionResult.Pass;
        SetItem(held);
        held.Shrink(1);
        PlaySound(SoundEvents.ItemFrameAddItem, 1f, 1f);
        return InteractionResult.Success;
    }

    protected override void AddAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        if (!_item.IsEmpty()) ItemStack.WriteNbt(tag, "Item", _item);
        tag.PutInt("ItemRotation", _rotation);
    }

    protected override void ReadAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetItem(ItemStack.ReadNbt(tag.GetCompound("Item")));
        SetRotation(tag.GetIntOr("ItemRotation", 0));
    }

    //GetPickResult the framed item, or the frame itself when empty, maps to vanilla ItemFrame.getPickResult
    public ItemStack GetPickResult()
        => _item.IsEmpty() ? GetFrameItemStack() : _item.Copy();

    private void PlaySound(SoundEvent sound, float volume, float pitch)
    {
        if (Level is ServerLevel level)
            level.PlaySound(sound, SoundSource.Neutral, BlockPosition(), volume, pitch);
    }

    protected override AABB CalculateBoundingBox(BlockPos pos, Direction direction)
    {
        var cx = pos.X + 0.5 + direction.StepX * 0.46875;
        var cy = pos.Y + 0.5;
        var cz = pos.Z + 0.5 + direction.StepZ * 0.46875;
        return new AABB(cx - 0.5, cy - 0.5, cz - 0.5, cx + 0.5, cy + 0.5, cz + 0.5);
    }

    public override void PlayPlacementSound()
    {
    }

    public override void DropItem(ServerLevel level, NacreCraft.Registry.Entity? causedBy)
    {
        SpawnAtLocation(level, GetFrameItemStack(), 0f);
        if (!_item.IsEmpty()) SpawnAtLocation(level, _item, 0f);
    }

    protected virtual ItemStack GetFrameItemStack() => DefaultItem("item_frame");

    protected static ItemStack DefaultItem(string id)
    {
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace(id));
        return item is null ? ItemStack.Empty : new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
    }

    public override bool HurtServer(ServerLevel level, NacreCraft.Game.World.Damage.DamageSource source, float amount)
    {
        if (IsRemoved) return true;
        Discard();
        DropItem(level, null);
        return true;
    }
}

//GlowItemFrame a glowing item frame, maps to vanilla net.minecraft.world.entity.decoration.GlowItemFrame
public sealed class GlowItemFrame : ItemFrame
{
    public GlowItemFrame(EntityType<object> type, BlockPos pos, Direction direction) : base(type, pos, direction)
    {
    }

    protected override ItemStack GetFrameItemStack() => DefaultItem("glow_item_frame");
}

