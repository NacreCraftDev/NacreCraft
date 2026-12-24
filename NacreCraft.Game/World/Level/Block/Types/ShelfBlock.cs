using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using SideChainPart = NacreCraft.Registry.Enums.SideChainPart;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//ShelfBlock wooden shelf, maps to vanilla net.minecraft.world.level.block.ShelfBlock
//Stores three items, swaps single items by hand or the whole hotbar when powered, connects adjacent powered shelves via a side chain and is waterloggable
public class ShelfBlock : BaseEntityBlock, SimpleWaterloggedBlock, SideChainPartBlock, SelectableSlotContainer
{
    //FacingProperty horizontal facing, maps to vanilla FACING
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.HorizontalFacing;

    //PoweredProperty whether the shelf is powered, maps to vanilla POWERED
    public static readonly BooleanProperty PoweredProperty = BlockStateProperties.Powered;

    //SideChainPartProperty side-chain connection state, maps to vanilla SIDE_CHAIN_PART
    public static readonly EnumProperty<SideChainPart> SideChainPartProperty = new("side_chain", new[]
    {
        SideChainPart.unconnected, SideChainPart.right, SideChainPart.center, SideChainPart.left,
    });

    //WaterloggedProperty whether the shelf holds water, maps to vanilla WATERLOGGED
    public static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;

    //WoodenShelves wooden shelf block tag, maps to vanilla BlockTags.WOODEN_SHELVES
    private static readonly TagKey<NacreCraft.Registry.Block> WoodenShelves = TagKey<NacreCraft.Registry.Block>.Create(
        Registries.BLOCK, Identifier.WithDefaultNamespace("wooden_shelves"));

    private static readonly Dictionary<Direction, VoxelShape> ShapesByFacing = Shapes.RotateHorizontal(Shapes.Or(
        RegBlock.Box(0.0, 12.0, 11.0, 16.0, 16.0, 13.0),
        RegBlock.Box(0.0, 0.0, 13.0, 16.0, 16.0, 16.0),
        RegBlock.Box(0.0, 0.0, 11.0, 16.0, 4.0, 13.0)));

    private static readonly SoundEvent ActivateSound = new(Identifier.WithDefaultNamespace("block.shelf.activate"));
    private static readonly SoundEvent DeactivateSound = new(Identifier.WithDefaultNamespace("block.shelf.deactivate"));
    private static readonly SoundEvent TakeItemSound = new(Identifier.WithDefaultNamespace("block.shelf.take_item"));
    private static readonly SoundEvent PlaceItemSound = new(Identifier.WithDefaultNamespace("block.shelf.place_item"));
    private static readonly SoundEvent SingleSwapSound = new(Identifier.WithDefaultNamespace("block.shelf.single_swap"));
    private static readonly SoundEvent MultiSwapSound = new(Identifier.WithDefaultNamespace("block.shelf.multi_swap"));

    private const int MaxChainLength = 3;
    private const int Rows = 1;
    private const int Columns = 3;
    private const int SlotCount = Rows * Columns;

    private readonly string _name;

    public ShelfBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance shelf blast resistance 3, maps to vanilla strength(2.0f, 3.0f)
    public override float ExplosionResistance => 3.0f;

    //Properties states follow facing|powered|side_chain|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
        ["powered"] = PoweredProperty,
        ["side_chain"] = SideChainPartProperty,
        ["waterlogged"] = WaterloggedProperty,
    };

    //Default state faces north, unpowered, unconnected and dry, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(FacingProperty, StateDirection.north)
            .SetValue(PoweredProperty, false)
            .SetValue(SideChainPartProperty, SideChainPart.unconnected)
            .SetValue(WaterloggedProperty, false);

    //DestroySpeed shelf hardness 2, maps to vanilla strength(2.0f, 3.0f)
    public override float DestroySpeed => 2.0f;

    public override bool UseShapeForLightOcclusion => true;

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => ShapesByFacing[state.GetValue(FacingProperty).ToPrimitive()];

    //IsPathfindable shelves only pass water, maps to vanilla isPathfindable
    public override bool IsPathfindable(BlockState state, PathComputationType type)
        => type == PathComputationType.WATER && state.FluidState.IsWater;

    //NewBlockEntity creates the shelf block entity holding the three item slots, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new ShelfBlockEntity(pos);

    //AffectNeighborsAfterRemoval notifies neighbours and breaks any side chain, maps to vanilla affectNeighborsAfterRemoval
    public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
        bool movedByPiston)
    {
        Containers.UpdateNeighboursAfterDestroy(state, level, pos);
        UpdateNeighborsAfterPoweringDown(level, pos, state);
    }

    //NeighborChanged updates the powered flag and side chain state, maps to vanilla neighborChanged
    public override void NeighborChanged(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Block changedBlock, bool movedByPiston)
    {
        var signal = level.HasNeighborSignal(pos);
        if (state.GetValue(PoweredProperty) == signal) return;
        var newState = state.SetValue(PoweredProperty, signal);
        if (!signal) newState = newState.SetValue(SideChainPartProperty, SideChainPart.unconnected);
        level.SetBlock(pos, newState, 3);
        PlaySound(level, pos, signal ? ActivateSound : DeactivateSound);
        level.GameEvent(null, signal ? GameEvent.BlockActivate : GameEvent.BlockDeactivate, pos);
    }

    //GetStateForPlacement faces opposite the player and picks up existing power and water, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => DefaultBlockState
            .SetValue(FacingProperty, horizontalFacing.Opposite.ToState())
            .SetValue(PoweredProperty, level.HasNeighborSignal(pos))
            .SetValue(SideChainPartProperty, SideChainPart.unconnected)
            .SetValue(WaterloggedProperty, level.GetFluidState(pos).Is(Fluids.Water));

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetStateForPlacement(level, pos, face, horizontalFacing);

    //Rotate turns the facing with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));

    //SelectableSlotContainer one row of three columns, maps to vanilla getRows/getColumns
    public int GetRows() => Rows;

    public int GetColumns() => Columns;

    //GetHitSlot computes the slot index from a block hit, maps to vanilla SelectableSlotContainer.getHitSlot
    public Optional<int> GetHitSlot(BlockHitResult hitResult, Direction blockFacing)
    {
        if (blockFacing != hitResult.Direction) return Optional<int>.Empty();
        var hitBlockPos = hitResult.BlockPos.Offset(hitResult.Direction);
        var relativeX = hitResult.Location.X - hitBlockPos.X;
        var relativeY = hitResult.Location.Y - hitBlockPos.Y;
        var relativeZ = hitResult.Location.Z - hitBlockPos.Z;
        float x;
        float y;
        if (hitResult.Direction == Direction.North) { x = (float)(1.0 - relativeX); y = (float)relativeY; }
        else if (hitResult.Direction == Direction.South) { x = (float)relativeX; y = (float)relativeY; }
        else if (hitResult.Direction == Direction.West) { x = (float)relativeZ; y = (float)relativeY; }
        else if (hitResult.Direction == Direction.East) { x = (float)(1.0 - relativeZ); y = (float)relativeY; }
        else return Optional<int>.Empty();
        var row = GetSection(1.0f - y, GetRows());
        var column = GetSection(x, GetColumns());
        return Optional<int>.Of(column + row * GetColumns());
    }

    public Optional<int> GetHitSlot(BlockHitResult hitResult, StateDirection blockFacing)
        => GetHitSlot(hitResult, blockFacing.ToPrimitive());

    private static int GetSection(float relativeCoordinate, int maxSections)
    {
        var sectionSize = 16.0f / maxSections;
        return Mth.Clamp(Mth.Floor(relativeCoordinate * 16.0f / sectionSize), 0, maxSections - 1);
    }

    //UseOn swaps items with the shelf, maps to vanilla useItemOn
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face,
        InteractionHand hand)
    {
        if (hand == InteractionHand.OffHand) return false;
        if (level.GetBlockEntity<BlockEntity>(pos) is not { } blockEntity || blockEntity is not Container shelf
            || shelf.Size < SlotCount) return false;
        if (face != state.GetValue(FacingProperty).ToPrimitive()) return false;
        var held = player.GetItemInHand(hand);
        if (!state.GetValue(PoweredProperty))
        {
            var slot = 0;
            var removed = shelf.GetItem(slot);
            shelf.SetItem(slot, held.Copy());
            player.Inventory.SetItem(player.Inventory.SelectedSlot, removed);
            player.Inventory.SetChanged();
            PlaySound(level, pos, removed.IsEmpty() && held.IsEmpty() ? PlaceItemSound
                : removed.IsEmpty() ? PlaceItemSound
                : held.IsEmpty() ? TakeItemSound
                : SingleSwapSound);
            return true;
        }
        if (!SwapHotbar(level, pos, player)) return true;
        PlaySound(level, pos, MultiSwapSound);
        return true;
    }

    //UseOn bare-hand overload forwards the main hand to the hand-aware interaction, maps to vanilla useWithoutItem path
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
        => UseOn(level, player, pos, state, face, InteractionHand.MainHand);

    //SwapHotbar swaps the hotbar with all shelves connected to this one, maps to vanilla swapHotbar
    private bool SwapHotbar(ServerLevel level, BlockPos pos, ServerPlayer player)
    {
        var connectedBlocks = GetAllBlocksConnectedTo(level, pos);
        if (connectedBlocks.Count == 0) return false;
        var anySwapped = false;
        var inventory = player.Inventory;
        for (var partIndex = 0; partIndex < connectedBlocks.Count; partIndex++)
        {
            if (level.GetBlockEntity<Container>(connectedBlocks[partIndex]) is not { } shelf) continue;
            for (var slot = 0; slot < shelf.Size; slot++)
            {
                var inventorySlot = PlayerInventory.HotbarSlots
                    - (connectedBlocks.Count - partIndex) * shelf.Size + slot;
                if (inventorySlot < 0 || inventorySlot > inventory.Size) continue;
                var placedInventoryItem = inventory.RemoveItemNoUpdate(inventorySlot);
                var removedShelfItem = shelf.GetItem(slot);
                shelf.SetItem(slot, placedInventoryItem);
                if (placedInventoryItem.IsEmpty() && removedShelfItem.IsEmpty()) continue;
                inventory.SetItem(inventorySlot, removedShelfItem);
                anySwapped = true;
            }
            inventory.SetChanged();
        }
        return anySwapped;
    }

    //PlaySound plays a shelf sound at the block position, maps to vanilla playSound
    private static void PlaySound(ServerLevel level, BlockPos pos, SoundEvent sound)
        => level.PlaySound(sound, SoundSource.Blocks, pos, 1.0f, 1.0f);

    //OnPlace initializes the chain state, maps to vanilla onPlace
    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
    {
        if (state.GetValue(PoweredProperty))
            UpdateSelfAndNeighborsOnPoweringUp(level, pos, state, oldState);
        else
            UpdateNeighborsAfterPoweringDown(level, pos, state);
    }

    //Fluid state is a water source while waterlogged, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(WaterloggedProperty) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    //UpdateShape schedules the water tick while waterlogged, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(WaterloggedProperty))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    public override bool HasAnalogOutputSignal => true;

    //GetAnalogOutputSignal returns a three-bit slot occupancy mask toward the opposite of the facing, maps to vanilla getAnalogOutputSignal
    public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
    {
        if (direction != state.GetValue(FacingProperty).ToPrimitive().Opposite) return 0;
        if (level.GetBlockEntity<BlockEntity>(pos) is not Container shelf || shelf.Size < SlotCount) return 0;
        var item1Bit = shelf.GetItem(0).IsEmpty() ? 0 : 1;
        var item2Bit = shelf.GetItem(1).IsEmpty() ? 0 : 1;
        var item3Bit = shelf.GetItem(2).IsEmpty() ? 0 : 1;
        return item1Bit | item2Bit << 1 | item3Bit << 2;
    }

    //SideChainPartBlock implementation: current part of a state, maps to vanilla getSideChainPart
    public SideChainPart GetSideChainPart(BlockState state) => state.GetValue(SideChainPartProperty);

    //SetSideChainPart replaces the side chain part of a state, maps to vanilla setSideChainPart
    public BlockState SetSideChainPart(BlockState state, SideChainPart newPart)
        => state.SetValue(SideChainPartProperty, newPart);

    //GetFacing geometry facing of the shelf, maps to vanilla getFacing
    public Direction GetFacing(BlockState state) => state.GetValue(FacingProperty).ToPrimitive();

    //IsConnectable whether this shelf can link to a neighbour, maps to vanilla isConnectable
    public bool IsConnectable(BlockState state)
        => IsWoodenShelf(state) && state.HasProperty(PoweredProperty) && state.GetValue(PoweredProperty);

    //GetMaxChainLength maximum connected shelves, maps to vanilla getMaxChainLength
    public int GetMaxChainLength() => MaxChainLength;

    private static bool IsWoodenShelf(BlockState state)
        => state.Is(WoodenShelves) || state.Owner.Id.Path.EndsWith("_shelf", StringComparison.Ordinal);

    //GetAllBlocksConnectedTo collects the contiguous connected shelves around pos in chain order, maps to vanilla getAllBlocksConnectedTo
    public List<BlockPos> GetAllBlocksConnectedTo(ServerLevel level, BlockPos pos)
    {
        if (level.GetBlockState(pos) is not { } state || !IsConnectable(state)) return new List<BlockPos>();
        var neighbors = new Neighbors(this, level, GetFacing(state), pos);
        var results = new List<BlockPos> { pos };
        AddBlocksConnectingTowards(steps => neighbors.Left(steps), SideChainPart.left, blockPos => results.Insert(0, blockPos));
        AddBlocksConnectingTowards(steps => neighbors.Right(steps), SideChainPart.right, results.Add);
        return results;
    }

    private void AddBlocksConnectingTowards(Func<int, ChainNeighbor> getNeighbor, SideChainPart endPart,
        Action<BlockPos> accumulator)
    {
        for (var steps = 1; steps < GetMaxChainLength(); steps++)
        {
            var neighbor = getNeighbor(steps);
            if (neighbor.ConnectsTowards(endPart)) accumulator(neighbor.Position);
            if (neighbor.IsUnconnectableOrChainEnd()) break;
        }
    }

    //UpdateNeighborsAfterPoweringDown disconnects the left and right chain neighbours, maps to vanilla updateNeighborsAfterPoweringDown
    public void UpdateNeighborsAfterPoweringDown(ServerLevel level, BlockPos pos, BlockState state)
    {
        var neighbors = new Neighbors(this, level, GetFacing(state), pos);
        neighbors.Left().DisconnectFromRight();
        neighbors.Right().DisconnectFromLeft();
    }

    //UpdateSelfAndNeighborsOnPoweringUp connects this shelf to contiguous powered neighbors up to the chain limit, maps to vanilla updateSelfAndNeighborsOnPoweringUp
    public void UpdateSelfAndNeighborsOnPoweringUp(ServerLevel level, BlockPos pos, BlockState state,
        BlockState oldState)
    {
        if (!IsConnectable(state)) return;
        if (IsBeingUpdatedByNeighbor(state, oldState)) return;
        var neighbors = new Neighbors(this, level, GetFacing(state), pos);
        var newPart = SideChainPart.unconnected;
        var existingLeft = neighbors.Left().IsConnectable
            ? GetAllBlocksConnectedTo(level, neighbors.Left().Position).Count
            : 0;
        var existingRight = neighbors.Right().IsConnectable
            ? GetAllBlocksConnectedTo(level, neighbors.Right().Position).Count
            : 0;
        var currentLength = 1;
        if (CanConnect(existingLeft, currentLength))
        {
            newPart = WhenConnectedToTheLeft(newPart);
            neighbors.Left().ConnectToRight();
            currentLength += existingLeft;
        }
        if (CanConnect(existingRight, currentLength))
        {
            newPart = WhenConnectedToTheRight(newPart);
            neighbors.Right().ConnectToLeft();
        }
        SetPart(level, pos, newPart);
    }

    private bool CanConnect(int newBlocksToConnectTo, int currentChainLength)
        => newBlocksToConnectTo > 0 && currentChainLength + newBlocksToConnectTo <= GetMaxChainLength();

    private bool IsBeingUpdatedByNeighbor(BlockState state, BlockState oldState)
    {
        var gettingConnected = IsConnected(GetSideChainPart(state));
        var wasConnected = IsConnectable(oldState) && IsConnected(GetSideChainPart(oldState));
        return gettingConnected || wasConnected;
    }

    private static void SetPart(ServerLevel level, BlockPos pos, SideChainPart newPart)
    {
        if (level.GetBlockState(pos) is not { } state) return;
        if (state.Owner is not ShelfBlock shelf) return;
        if (shelf.GetSideChainPart(state) == newPart) return;
        level.SetBlock(pos, shelf.SetSideChainPart(state, newPart), 3);
    }

    //SideChainPart helpers ported from vanilla SideChainPart enum methods
    private static bool IsConnected(SideChainPart part) => part != SideChainPart.unconnected;

    private static bool IsConnectionTowards(SideChainPart part, SideChainPart endPart)
        => part == SideChainPart.center || part == endPart;

    private static bool IsChainEnd(SideChainPart part) => part != SideChainPart.center;

    private static SideChainPart WhenConnectedToTheRight(SideChainPart part) => part switch
    {
        SideChainPart.unconnected or SideChainPart.left => SideChainPart.left,
        _ => SideChainPart.center,
    };

    private static SideChainPart WhenConnectedToTheLeft(SideChainPart part) => part switch
    {
        SideChainPart.unconnected or SideChainPart.right => SideChainPart.right,
        _ => SideChainPart.center,
    };

    private static SideChainPart WhenDisconnectedFromTheRight(SideChainPart part) => part switch
    {
        SideChainPart.unconnected or SideChainPart.left => SideChainPart.unconnected,
        _ => SideChainPart.right,
    };

    private static SideChainPart WhenDisconnectedFromTheLeft(SideChainPart part) => part switch
    {
        SideChainPart.unconnected or SideChainPart.right => SideChainPart.unconnected,
        _ => SideChainPart.left,
    };

    //Neighbors cache of chain neighbours around a shelf, maps to vanilla SideChainPartBlock.Neighbors
    private sealed class Neighbors
    {
        private readonly ShelfBlock _block;
        private readonly ServerLevel _level;
        private readonly Direction _facing;
        private readonly BlockPos _center;
        private readonly Dictionary<BlockPos, ChainNeighbor> _cache = new();

        public Neighbors(ShelfBlock block, ServerLevel level, Direction facing, BlockPos center)
        {
            _block = block;
            _level = level;
            _facing = facing;
            _center = center;
        }

        public ChainNeighbor Left(int steps) => GetOrCreate(_facing.ClockWise, steps);

        public ChainNeighbor Right(int steps) => GetOrCreate(_facing.CounterClockWise, steps);

        public ChainNeighbor Left() => Left(1);

        public ChainNeighbor Right() => Right(1);

        private ChainNeighbor GetOrCreate(Direction direction, int steps)
        {
            var neighborPos = _center.Relative(direction, steps);
            if (_cache.TryGetValue(neighborPos, out var cached)) return cached;
            var created = CreateNeighbor(neighborPos);
            _cache[neighborPos] = created;
            return created;
        }

        private ChainNeighbor CreateNeighbor(BlockPos neighborPos)
        {
            if (_level.GetBlockState(neighborPos) is not { } neighborState) return ChainNeighbor.Empty(neighborPos);
            if (neighborState.Owner is not ShelfBlock neighborShelf) return ChainNeighbor.Empty(neighborPos);
            if (!neighborShelf.IsConnectable(neighborState) || neighborShelf.GetFacing(neighborState) != _facing)
                return ChainNeighbor.Empty(neighborPos);
            return new ChainNeighbor(_level, neighborShelf, neighborPos, neighborShelf.GetSideChainPart(neighborState));
        }
    }

    //ChainNeighbor one neighbour in the chain, maps to vanilla SideChainPartBlock.Neighbor
    private sealed class ChainNeighbor
    {
        private readonly ServerLevel? _level;
        private readonly ShelfBlock? _block;
        private readonly BlockPos _pos;
        private readonly SideChainPart _part;

        internal ChainNeighbor(ServerLevel? level, ShelfBlock? block, BlockPos pos, SideChainPart part)
        {
            _level = level;
            _block = block;
            _pos = pos;
            _part = part;
        }

        public static ChainNeighbor Empty(BlockPos pos) => new(null, null, pos, SideChainPart.unconnected);

        public BlockPos Position => _pos;

        public bool IsConnectable => _block is not null;

        public bool IsUnconnectableOrChainEnd() => _block is null || IsChainEnd(_part);

        public bool ConnectsTowards(SideChainPart endPart)
            => _block is not null && IsConnectionTowards(_part, endPart);

        public void ConnectToRight() => SetPart(WhenConnectedToTheRight(_part));

        public void ConnectToLeft() => SetPart(WhenConnectedToTheLeft(_part));

        public void DisconnectFromRight() => SetPart(WhenDisconnectedFromTheRight(_part));

        public void DisconnectFromLeft() => SetPart(WhenDisconnectedFromTheLeft(_part));

        private void SetPart(SideChainPart newPart)
        {
            var level = _level;
            var block = _block;
            if (level is null || block is null) return;
            if (level.GetBlockState(_pos) is not { } state || !ReferenceEquals(state.Owner, block)) return;
            if (block.GetSideChainPart(state) == newPart) return;
            level.SetBlock(_pos, block.SetSideChainPart(state, newPart), 3);
        }
    }
}
