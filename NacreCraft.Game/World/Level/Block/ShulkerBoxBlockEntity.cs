using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Monster;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Nbt;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Level.Block;

//ShulkerBoxBlockEntity shulker box block entity, maps to vanilla net.minecraft.world.level.block.entity.ShulkerBoxBlockEntity
//27-slot container whose lid opens and closes over ten ticks, pushing colliding entities aside while animating
public sealed class ShulkerBoxBlockEntity : BlockEntity, Container, MenuProvider, IBlockEntityTriggerEvent
{
    public const int Columns = 9;
    public const int Rows = 3;
    public const int ContainerSize = 27;
    public const int EventSetOpenCount = 1;
    public const int OpeningTickLength = 10;
    public const float MaxLidHeight = 0.5f;
    public const float MaxLidRotation = 270.0f;

    private static readonly SoundEvent ShulkerBoxOpenSound =
        new(Identifier.WithDefaultNamespace("block.shulker_box.open"));
    private static readonly SoundEvent ShulkerBoxCloseSound =
        new(Identifier.WithDefaultNamespace("block.shulker_box.close"));

    public enum AnimationStatus
    {
        Closed,
        Opening,
        Opened,
        Closing,
    }

    private readonly SimpleContainer _items = new(ContainerSize);
    private int _openCount;
    private AnimationStatus _animationStatus = AnimationStatus.Closed;
    private float _progress;
    private float _progressOld;
    private DyeColor? _color;
    private bool _colorResolved;

    public ShulkerBoxBlockEntity(BlockPos pos) : base(BlockEntityTypes.SHULKER_BOX, pos) { }

    public Component DisplayName => Component.Translatable("container.shulkerBox");

    public AbstractContainerMenu CreateMenu(int containerId, PlayerInventory inventory, ServerPlayer player)
        => new ShulkerBoxMenu(containerId, inventory, this);

    public int Size => ContainerSize;

    public ItemStack GetItem(int slot) => _items.GetItem(slot);

    public void SetItem(int slot, ItemStack stack) => _items.SetItem(slot, stack);

    public ItemStack RemoveItem(int slot, int count) => _items.RemoveItem(slot, count);

    public ItemStack RemoveItemNoUpdate(int slot) => _items.RemoveItemNoUpdate(slot);

    public void SetChanged()
    {
        _items.SetChanged();
        Level?.BlockEntityChanged(Pos);
    }

    public bool IsEmpty() => _items.IsEmpty();

    public void ClearContent() => _items.ClearContent();

    //CanPlaceItem prevents shulker boxes from nesting inside another shulker box, maps to vanilla canPlaceItemThroughFace
    public bool CanPlaceItem(int slot, ItemStack stack)
        => stack.IsEmpty()
           || (stack.GetItem().CanFitInsideContainerItems && !stack.GetItem().Id.Path.EndsWith("shulker_box", StringComparison.Ordinal));

    public int OpenCount => _openCount;

    public AnimationStatus Status => _animationStatus;

    public bool IsClosed => _animationStatus == AnimationStatus.Closed;

    public float Progress => _progress;

    public DyeColor? Color
    {
        get
        {
            if (!_colorResolved && Level is ServerLevel level && level.GetBlockState(Pos)?.Owner is ShulkerBoxBlock block)
            {
                _color = block.GetColor();
                _colorResolved = true;
            }
            return _color;
        }
    }

    public float GetProgress(float partialTick) => Mth.Lerp(partialTick, _progressOld, _progress);

    public AABB GetBoundingBox(BlockState state)
    {
        var facing = state.GetValue(BlockStateProperties.FacingProperty).ToPrimitive();
        return Shulker.GetProgressAabb(1.0f, facing, 0.5f * GetProgress(1.0f), new Vec3(0.5, 0.0, 0.5));
    }

    //TriggerEvent updates open count and starts the lid animation, maps to vanilla BlockEntity.triggerEvent
    public bool TriggerEvent(int paramA, int paramB)
    {
        if (paramA != EventSetOpenCount) return false;
        _openCount = paramB;
        if (paramB == 0) _animationStatus = AnimationStatus.Closing;
        if (paramB == 1) _animationStatus = AnimationStatus.Opening;
        return true;
    }

    //StartOpen increments the viewer count and opens the lid when the first viewer arrives
    public void StartOpen(Player? player)
    {
        if (player is not null && player.IsSpectator()) return;
        if (_openCount < 0) _openCount = 0;
        _openCount++;
        SignalOpenCount();
        if (_openCount != 1 || Level is not ServerLevel level) return;
        level.GameEvent(player, GameEvent.ContainerOpen, Pos);
        level.PlaySound(ShulkerBoxOpenSound, SoundSource.Blocks, Pos, 0.5f,
            level.Random.NextFloat() * 0.1f + 0.9f);
    }

    //StopOpen decrements the viewer count and closes the lid when the last viewer leaves
    public void StopOpen(Player? player)
    {
        if (player is not null && player.IsSpectator()) return;
        _openCount--;
        SignalOpenCount();
        if (_openCount > 0 || Level is not ServerLevel level) return;
        level.GameEvent(player, GameEvent.ContainerClose, Pos);
        level.PlaySound(ShulkerBoxCloseSound, SoundSource.Blocks, Pos, 0.5f,
            level.Random.NextFloat() * 0.1f + 0.9f);
    }

    private void SignalOpenCount()
    {
        if (Level is not ServerLevel level || level.GetBlockState(Pos) is not { } state) return;
        level.BlockEvent(Pos, state.Owner, EventSetOpenCount, _openCount);
    }

    public bool StillValid(ServerPlayer player)
    {
        if (Level is not ServerLevel level) return false;
        if (level.GetBlockEntity<ShulkerBoxBlockEntity>(Pos) is not { } current) return false;
        if (!ReferenceEquals(current, this)) return false;
        var center = new Vec3(Pos.X + 0.5, Pos.Y + 0.5, Pos.Z + 0.5);
        return player.Position.DistanceToSqr(center) <= 64.0;
    }

    //Tick advances the lid animation and pushes entities out of the opening space
    public override void Tick()
    {
        if (Level is not ServerLevel level) return;
        if (level.GetBlockState(Pos) is not { } state) return;
        _progressOld = _progress;
        switch (_animationStatus)
        {
            case AnimationStatus.Closed:
                _progress = 0.0f;
                break;
            case AnimationStatus.Opening:
                _progress += 0.1f;
                if (_progressOld == 0.0f) DoNeighborUpdates(level, Pos, state);
                if (_progress >= 1.0f)
                {
                    _animationStatus = AnimationStatus.Opened;
                    _progress = 1.0f;
                    DoNeighborUpdates(level, Pos, state);
                }
                MoveCollidedEntities(level, Pos, state);
                break;
            case AnimationStatus.Opened:
                _progress = 1.0f;
                break;
            case AnimationStatus.Closing:
                _progress -= 0.1f;
                if (_progressOld == 1.0f) DoNeighborUpdates(level, Pos, state);
                if (_progress <= 0.0f)
                {
                    _animationStatus = AnimationStatus.Closed;
                    _progress = 0.0f;
                    DoNeighborUpdates(level, Pos, state);
                }
                break;
        }
    }

    private static void DoNeighborUpdates(ServerLevel level, BlockPos pos, BlockState state)
    {
        if (state.Owner is BlockBehaviour behaviour)
            behaviour.UpdateIndirectNeighbourShapes(level, pos, state, 3, BlockUpdateFlags.UpdateLimitDefault);
        level.UpdateNeighborsAt(pos, state.Owner);
    }

    private void MoveCollidedEntities(ServerLevel level, BlockPos pos, BlockState state)
    {
        if (state.Owner is not ShulkerBoxBlock) return;
        var facing = state.GetValue(BlockStateProperties.FacingProperty).ToPrimitive();
        var aabb = Shulker.GetProgressDeltaAabb(1.0f, facing, _progressOld, _progress,
            new Vec3(pos.X, pos.Y, pos.Z));
        foreach (var entity in level.GetEntitiesOfClass<NacreCraft.Registry.Entity>(aabb))
        {
            if (entity.PistonPushReaction == NacreCraft.Registry.Enums.PushReaction.ignore) continue;
            entity.Move(new Vec3(
                (aabb.Max.X - aabb.Min.X + 0.01) * facing.StepX,
                (aabb.Max.Y - aabb.Min.Y + 0.01) * facing.StepY,
                (aabb.Max.Z - aabb.Min.Z + 0.01) * facing.StepZ));
        }
    }

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        var items = new ListTag();
        for (var i = 0; i < ContainerSize; i++)
        {
            var stack = _items.GetItem(i);
            if (stack.IsEmpty()) continue;
            var entry = new CompoundTag();
            entry.PutByte("Slot", (byte)i);
            ItemStack.WriteNbt(entry, "item", stack);
            items.Add(entry);
        }
        tag.Put("Items", items);
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        _items.ClearContent();
        if (tag.GetList("Items") is not { } items) return;
        foreach (var element in items)
        {
            if (element is not CompoundTag entry) continue;
            var slot = entry.GetByteValue("Slot");
            if (slot >= ContainerSize) continue;
            _items.SetItem(slot, ItemStack.ReadNbt(entry.GetCompound("item")));
        }
    }

    //OnRemoved drops every stored stack before the block leaves the world
    public override void OnRemoved()
    {
        if (Level is ServerLevel level) Containers.DropContents(level, Pos, this);
    }
}
