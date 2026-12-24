using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Maps;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Inventory;

//CartographyTableMenu cartography table menu, maps to vanilla net.minecraft.world.inventory.CartographyTableMenu
//Slot layout: 0 map, 1 additional item, 2 result, 3-29 main inventory, 30-38 hotbar
public sealed class CartographyTableMenu : AbstractContainerMenu
{
    public const int MapSlot = 0;
    public const int AdditionalSlot = 1;
    public const int ResultSlot = 2;
    private const int InvSlotStart = 3;
    private const int InvSlotEnd = 30;
    private const int HotbarSlotEnd = 39;

    private readonly SimpleContainer _container = new(2);
    private readonly ResultContainer _resultContainer = new();
    private long _lastSoundTime;

    public CartographyTableMenu(int containerId, PlayerInventory inventory, ContainerLevelAccess access)
        : base(MenuTypes.CARTOGRAPHY_TABLE, containerId)
    {
        OwnerInventory = inventory;
        Access = access;
        _container.Changed += _ => SlotsChanged(_container);
        AddSlot(new MapInputSlot(_container, 0, 15, 15));
        AddSlot(new AdditionalItemSlot(_container, 1, 15, 52));
        AddSlot(new CartographyResultSlot(this, _resultContainer, 2, 145, 39));
        for (var i = 0; i < PlayerInventory.MainSlots; i++)
            AddSlot(new Slot(inventory, PlayerInventory.HotbarSlots + i, 8 + i % 9 * 18, 84 + i / 9 * 18));
        for (var i = 0; i < PlayerInventory.HotbarSlots; i++)
            AddSlot(new Slot(inventory, i, 8 + i * 18, 142));
    }

    public CartographyTableMenu(int containerId, PlayerInventory inventory)
        : this(containerId, inventory, ContainerLevelAccess.Null)
    {
    }

    public ContainerLevelAccess Access { get; }

    public override bool StillValid(ServerPlayer player) => true;

    //SlotsChanged recomputes the cartography result from the map and additional item, maps to vanilla slotsChanged
    public override void SlotsChanged(Container container)
    {
        var map = _container.GetItem(MapSlot);
        var additional = _container.GetItem(AdditionalSlot);
        var result = ItemStack.Empty;
        if (!map.IsEmpty() && !additional.IsEmpty())
        {
            var data = Access.Evaluate<MapItemSavedData?>((level, pos) => MapItem.GetSavedData(map, level), null);
            if (data is not null)
            {
                var additionalPath = additional.GetItem().Id.Path;
                if (additionalPath == "paper")
                {
                    if (!data.Locked && data.Scale < MapItemSavedData.MaxScale)
                    {
                        var scaled = map.CopyWithCount(1);
                        scaled.Set<object>(DataComponents.MAP_POST_PROCESSING, MapPostProcessing.Scale);
                        result = scaled;
                    }
                }
                else if (additionalPath == "glass_pane")
                {
                    if (!data.Locked)
                    {
                        var locked = map.CopyWithCount(1);
                        locked.Set<object>(DataComponents.MAP_POST_PROCESSING, MapPostProcessing.Lock);
                        result = locked;
                    }
                }
                else if (additionalPath == "map")
                {
                    result = map.CopyWithCount(2);
                }
            }
        }
        _resultContainer.SetItem(0, result);
    }

    public override ItemStack QuickMoveStack(ServerPlayer player, int slotIndex)
    {
        var slot = GetSlot(slotIndex);
        if (!slot.HasItem()) return ItemStack.Empty;
        var moved = slot.GetItem().Copy();
        var stack = slot.GetItem();
        if (slotIndex == ResultSlot)
        {
            var moving = stack.Copy();
            ApplyPostProcess(player, moving);
            moved = moving.Copy();
            if (!MoveItemStackTo(moving, InvSlotStart, HotbarSlotEnd, true)) return ItemStack.Empty;
            _resultContainer.SetItem(0, ItemStack.Empty);
            ConsumeInputs();
            PlayTakeSound();
        }
        else if (slotIndex is MapSlot or AdditionalSlot)
        {
            if (!MoveItemStackTo(stack, InvSlotStart, HotbarSlotEnd, false)) return ItemStack.Empty;
        }
        else if (stack.GetItem().Id.Path is "paper" or "map" or "glass_pane")
        {
            if (!MoveItemStackTo(stack, AdditionalSlot, AdditionalSlot + 1, false)) return ItemStack.Empty;
        }
        else if (slotIndex is >= InvSlotStart and < InvSlotEnd)
        {
            if (!MoveItemStackTo(stack, InvSlotEnd, HotbarSlotEnd, false)) return ItemStack.Empty;
        }
        else if (!MoveItemStackTo(stack, InvSlotStart, InvSlotEnd, false))
        {
            return ItemStack.Empty;
        }
        if (stack.IsEmpty()) slot.Set(ItemStack.Empty);
        else slot.SetChanged();
        return moved;
    }

    internal void ConsumeInputs()
    {
        if (!_container.GetItem(MapSlot).IsEmpty()) _container.RemoveItem(MapSlot, 1);
        if (!_container.GetItem(AdditionalSlot).IsEmpty()) _container.RemoveItem(AdditionalSlot, 1);
    }

    internal void ApplyPostProcess(ServerPlayer? player, ItemStack stack)
    {
        if (stack.IsEmpty() || stack.GetItem() is not MapItem map) return;
        var level = player?.Level as ServerLevel
                    ?? Access.Evaluate<ServerLevel?>((current, pos) => current, null);
        if (level is null) return;
        map.OnCraftedPostProcess(stack, level);
    }

    internal void PlayTakeSound()
        => Access.Execute((level, pos) =>
        {
            var gameTime = level.GameTime;
            if (_lastSoundTime == gameTime) return;
            level.PlaySound(SoundEvents.UiCartographyTableTakeResult, SoundSource.Blocks, pos, 1f, 1f);
            _lastSoundTime = gameTime;
        });

    public override void Removed(ServerPlayer player)
    {
        _resultContainer.RemoveItemNoUpdate(0);
        for (var i = 0; i < _container.Size; i++)
        {
            var stack = _container.RemoveItemNoUpdate(i);
            if (!stack.IsEmpty()) player.Drop(stack, randomly: false, thrownFromHand: false);
        }
    }

    private sealed class MapInputSlot : Slot
    {
        public MapInputSlot(Container container, int slotIndex, int x, int y)
            : base(container, slotIndex, x, y)
        {
        }

        public override bool MayPlace(ItemStack stack) => !stack.IsEmpty() && stack.Has(DataComponents.MAP_ID);
    }

    private sealed class AdditionalItemSlot : Slot
    {
        public AdditionalItemSlot(Container container, int slotIndex, int x, int y)
            : base(container, slotIndex, x, y)
        {
        }

        public override bool MayPlace(ItemStack stack)
            => !stack.IsEmpty() && stack.GetItem().Id.Path is "paper" or "map" or "glass_pane";
    }

    private sealed class CartographyResultSlot : Slot
    {
        private readonly CartographyTableMenu _menu;

        public CartographyResultSlot(CartographyTableMenu menu, Container container, int slotIndex, int x, int y)
            : base(container, slotIndex, x, y) => _menu = menu;

        public override bool MayPlace(ItemStack stack) => false;

        //Remove consumes one map and one additional item, maps to vanilla onTake
        public override ItemStack Remove(int count)
        {
            var taken = base.Remove(count);
            if (taken.IsEmpty()) return taken;
            _menu.ConsumeInputs();
            return taken;
        }

        public override void OnTake(ServerPlayer player, ItemStack stack)
        {
            _menu.ApplyPostProcess(player, stack);
            _menu.PlayTakeSound();
        }
    }
}
