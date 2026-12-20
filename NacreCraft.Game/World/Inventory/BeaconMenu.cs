using NacreCraft.Game.Server;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Inventory;

//BeaconMenu beacon menu, maps to vanilla net.minecraft.world.inventory.BeaconMenu
//One payment slot and three data slots (level, primary effect, secondary effect)
public sealed class BeaconMenu : AbstractContainerMenu
{
    public const int PaymentSlotIndex = 0;
    public const int DataLevels = 0;
    public const int DataPrimary = 1;
    public const int DataSecondary = 2;

    private readonly Container _beacon;
    private readonly ContainerData _beaconData;

    public BeaconMenu(int containerId, PlayerInventory inventory, ContainerData beaconData)
        : this(containerId, inventory, beaconData, ContainerLevelAccess.Null)
    {
    }

    public BeaconMenu(int containerId, PlayerInventory inventory, ContainerData beaconData,
        ContainerLevelAccess access)
        : base(MenuTypes.BEACON, containerId)
    {
        OwnerInventory = inventory;
        Access = access;
        _beaconData = beaconData;
        _beacon = new PaymentContainer();
        AddSlot(new PaymentSlot(_beacon, PaymentSlotIndex, 136, 110));
        AddDataSlots(beaconData);
        for (var i = 0; i < PlayerInventory.MainSlots; i++)
            AddSlot(new Slot(inventory, PlayerInventory.HotbarSlots + i, 36 + i % 9 * 18, 137 + i / 9 * 18));
        for (var i = 0; i < PlayerInventory.HotbarSlots; i++)
            AddSlot(new Slot(inventory, i, 36 + i * 18, 195));
    }

    public ContainerLevelAccess Access { get; }

    public int Levels => _beaconData.Get(DataLevels);

    public bool HasPayment => !_beacon.GetItem(0).IsEmpty();

    public Holder<NacreCraft.Registry.MobEffect>? GetPrimaryEffect() => DecodeEffect(_beaconData.Get(DataPrimary));

    public Holder<NacreCraft.Registry.MobEffect>? GetSecondaryEffect() => DecodeEffect(_beaconData.Get(DataSecondary));

    public override bool StillValid(ServerPlayer player)
    {
        if (Access == ContainerLevelAccess.Null) return true;
        return Access.Evaluate((level, pos) =>
        {
            if (level.GetBlockEntity<BeaconBlockEntity>(pos) is not { } beacon) return false;
            return beacon.StillValid(player);
        }, true);
    }

    //EncodeEffect encodes an optional effect to the menu data slot, 0 means none, maps to vanilla encodeEffect
    public static int EncodeEffect(Holder<NacreCraft.Registry.MobEffect>? effect)
    {
        if (effect is null) return 0;
        var id = BuiltInRegistries.MOB_EFFECT.GetId(effect.Value);
        return id < 0 ? 0 : id + 1;
    }

    //DecodeEffect decodes a menu data slot value back to an effect holder, maps to vanilla decodeEffect
    public static Holder<NacreCraft.Registry.MobEffect>? DecodeEffect(int? id)
    {
        if (id is null) return null;
        if (id.Value == 0) return null;
        return BuiltInRegistries.MOB_EFFECT.Get(id.Value - 1);
    }

    //DecodePacketEffect decodes the raw registry id carried by ServerboundSetBeaconPacket
    public static Holder<NacreCraft.Registry.MobEffect>? DecodePacketEffect(int? id)
        => id is { } value && value >= 0 ? BuiltInRegistries.MOB_EFFECT.Get(value) : null;

    //UpdateEffects validates and stores the chosen effects while consuming the payment, maps to vanilla updateEffects
    public bool UpdateEffects(Holder<NacreCraft.Registry.MobEffect>? primary,
        Holder<NacreCraft.Registry.MobEffect>? secondary)
    {
        if (!HasPayment) return false;
        var levels = Levels;
        if (!BeaconBlockEntity.ValidateEffects(primary, secondary, levels)) return false;
        _beaconData.Set(DataPrimary, EncodeEffect(primary));
        _beaconData.Set(DataSecondary, EncodeEffect(secondary));
        _beacon.RemoveItem(0, 1);
        Access.Execute((level, pos) => level.BlockEntityChanged(pos));
        return true;
    }

    public override void Removed(ServerPlayer player)
    {
        base.Removed(player);
        var stack = _beacon.RemoveItemNoUpdate(0);
        if (!stack.IsEmpty()) player.Drop(stack, randomly: false, thrownFromHand: false);
    }

    public override ItemStack QuickMoveStack(ServerPlayer player, int slotIndex)
    {
        var slot = GetSlot(slotIndex);
        if (!slot.HasItem()) return ItemStack.Empty;
        var moved = slot.GetItem().Copy();
        var stack = slot.GetItem();
        if (slotIndex == PaymentSlotIndex)
        {
            if (!MoveItemStackTo(stack, 1, Slots.Count, true)) return ItemStack.Empty;
        }
        else if (!GetSlot(PaymentSlotIndex).HasItem() && GetSlot(PaymentSlotIndex).MayPlace(stack)
                 && stack.GetCount() == 1)
        {
            if (!MoveItemStackTo(stack, 0, 1, false)) return ItemStack.Empty;
        }
        else if (slotIndex is >= 1 and < 28)
        {
            if (!MoveItemStackTo(stack, 28, Slots.Count, false)) return ItemStack.Empty;
        }
        else if (slotIndex >= 28 && slotIndex < Slots.Count)
        {
            if (!MoveItemStackTo(stack, 1, 28, false)) return ItemStack.Empty;
        }
        else if (!MoveItemStackTo(stack, 1, Slots.Count, false))
        {
            return ItemStack.Empty;
        }
        if (stack.IsEmpty()) slot.Set(ItemStack.Empty);
        else slot.SetChanged();
        return moved;
    }

    //PaymentContainer one-slot payment container, maps to the anonymous container in vanilla BeaconMenu
    private sealed class PaymentContainer : Container
    {
        private ItemStack _item = ItemStack.Empty;

        public int Size => 1;

        public ItemStack GetItem(int slot) => _item;

        public void SetItem(int slot, ItemStack stack) => _item = stack ?? ItemStack.Empty;

        public ItemStack RemoveItem(int slot, int count)
        {
            if (count <= 0 || _item.IsEmpty()) return ItemStack.Empty;
            var taken = _item.GetCount() <= count ? _item : _item.CopyWithCount(count);
            var remain = _item.GetCount() - taken.GetCount();
            _item = remain <= 0 ? ItemStack.Empty : _item.CopyWithCount(remain);
            return taken;
        }

        public ItemStack RemoveItemNoUpdate(int slot)
        {
            var stack = _item;
            _item = ItemStack.Empty;
            return stack;
        }

        public bool IsEmpty() => _item.IsEmpty();

        public void ClearContent() => _item = ItemStack.Empty;

        public bool CanPlaceItem(int slot, ItemStack stack) => PaymentSlot.IsPaymentItem(stack);

        public void SetChanged() { }
    }

    private sealed class PaymentSlot : Slot
    {
        public PaymentSlot(Container container, int slotIndex, int x, int y)
            : base(container, slotIndex, x, y)
        {
        }

        public override int GetMaxStackSize() => 1;

        public override bool MayPlace(ItemStack stack) => IsPaymentItem(stack);

        public static bool IsPaymentItem(ItemStack stack)
        {
            if (stack.IsEmpty()) return false;
            if (stack.Is(ItemTags.BeaconPaymentItems)) return true;
            //Fallback for environments where the datapack tags were not bound
            var path = stack.GetItem().Id.Path;
            return path is "netherite_ingot" or "emerald" or "diamond" or "gold_ingot" or "iron_ingot";
        }
    }
}
