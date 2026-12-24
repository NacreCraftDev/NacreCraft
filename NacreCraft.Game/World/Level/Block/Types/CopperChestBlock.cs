using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.Enums;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using Direction = NacreCraft.Primitives.Direction;
using ChestType = NacreCraft.Registry.Enums.ChestType;
using RegBlock = NacreCraft.Registry.Block;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;
using GameStats = NacreCraft.Game.Stats.Stats;
using WeatherState = NacreCraft.Game.World.Level.Block.WeatheringCopperCollection.WeatherState;

namespace NacreCraft.Game.World.Level.Block;

//CopperChestBlock copper chest, maps to vanilla net.minecraft.world.level.block.CopperChestBlock
//Two copper chests with matching facing merge into a double chest, waterlogging is supported, and the chest variant is
//chosen from the least oxidized connected half; the chest block entity is the shared ChestBlockEntity type
public class CopperChestBlock : BlockBehaviour, SimpleWaterloggedBlock
{
    //Vanilla copper chest sound ids are not yet in SoundEvents, so these local constants carry the same ids
    private static readonly SoundEvent CopperChestOpenSound = new(Identifier.WithDefaultNamespace("block.copper_chest.open"));
    private static readonly SoundEvent CopperChestCloseSound = new(Identifier.WithDefaultNamespace("block.copper_chest.close"));
    private static readonly SoundEvent CopperChestWeatheredOpenSound = new(Identifier.WithDefaultNamespace("block.copper_chest_weathered.open"));
    private static readonly SoundEvent CopperChestWeatheredCloseSound = new(Identifier.WithDefaultNamespace("block.copper_chest_weathered.close"));
    private static readonly SoundEvent CopperChestOxidizedOpenSound = new(Identifier.WithDefaultNamespace("block.copper_chest_oxidized.open"));
    private static readonly SoundEvent CopperChestOxidizedCloseSound = new(Identifier.WithDefaultNamespace("block.copper_chest_oxidized.close"));

    public static readonly EnumProperty<NacreCraft.Registry.Enums.Direction> FacingProperty =
        BlockStateProperties.HorizontalFacing;
    public static readonly EnumProperty<ChestType> TypeProperty = BlockStateProperties.ChestTypeProperty;
    public static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;

    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(14.0, 0.0, 14.0);
    private static readonly Dictionary<Direction, VoxelShape> HalfShapes =
        Shapes.RotateHorizontal(NacreCraft.Registry.Block.BoxZ(14.0, 0.0, 14.0, 0.0, 15.0));

    //CODEC block type codec carrying the oxidation stage and chest sounds, maps to vanilla CopperChestBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of4<CopperChestBlock, WeatherState, SoundEvent, SoundEvent, BlockPropertiesUnit>(
            BlockCodecs.WeatherStateCodec.FieldOf("weathering_state")
                .ForGetter<CopperChestBlock, WeatherState>(b => b.GetState()),
            BlockCodecs.SoundEventCodec.FieldOf("open_sound")
                .ForGetter<CopperChestBlock, SoundEvent>(b => b.GetOpenChestSound()),
            BlockCodecs.SoundEventCodec.FieldOf("close_sound")
                .ForGetter<CopperChestBlock, SoundEvent>(b => b.GetCloseChestSound()),
            BlockCodecs.PropertiesField<CopperChestBlock>(),
            (weatherState, openSound, closeSound, _) =>
                new CopperChestBlock("copper_chest", weatherState, openSound, closeSound)));

    private readonly string _name;
    private readonly WeatherState _weatherState;
    private readonly SoundEvent _openSound;
    private readonly SoundEvent _closeSound;

    public CopperChestBlock(string name) : this(name, WeatheringCopper.StateFromName(name)) { }

    public CopperChestBlock(string name, WeatherState weatherState)
        : this(name, weatherState, GetHingeSound(weatherState, true), GetHingeSound(weatherState, false)) { }

    public CopperChestBlock(string name, WeatherState weatherState, SoundEvent openSound, SoundEvent closeSound)
    {
        _name = name;
        _weatherState = weatherState;
        _openSound = openSound;
        _closeSound = closeSound;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Copper chests have hardness 3 and need the correct tool, maps to vanilla registration properties
    public override float DestroySpeed => 3.0f;
    public override bool RequiresCorrectToolForDrops => true;

    //Properties states follow facing|type|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
        ["type"] = TypeProperty,
        ["waterlogged"] = WaterloggedProperty,
    };

    //Default state faces north, is a single dry chest, maps to vanilla ChestBlock constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(FacingProperty, NacreCraft.Registry.Enums.Direction.north)
            .SetValue(TypeProperty, ChestType.single)
            .SetValue(WaterloggedProperty, false);

    //GetState the oxidation stage of this copper chest, maps to vanilla CopperChestBlock.getState
    public WeatherState GetState() => _weatherState;

    //IsWaxed whether the chest variant is waxed; plain CopperChestBlock covers the waxed variants while the weathering subclass returns false
    public virtual bool IsWaxed() => true;

    //GetOpenChestSound the open sound selected at registration, maps to vanilla ChestBlock.getOpenChestSound
    public SoundEvent GetOpenChestSound() => _openSound;

    //GetCloseChestSound the close sound selected at registration, maps to vanilla ChestBlock.getCloseChestSound
    public SoundEvent GetCloseChestSound() => _closeSound;

    //GetHingeSound the open/close sound for an oxidation stage; exposed uses the plain sound like vanilla, maps to vanilla getHingeSound
    public static SoundEvent GetHingeSound(WeatherState state, bool open) => state switch
    {
        WeatherState.Weathered => open ? CopperChestWeatheredOpenSound : CopperChestWeatheredCloseSound,
        WeatherState.Oxidized => open ? CopperChestOxidizedOpenSound : CopperChestOxidizedCloseSound,
        _ => open ? CopperChestOpenSound : CopperChestCloseSound,
    };

    //CreateBlockEntity copper chests share the vanilla chest block entity type, maps to vanilla newBlockEntity
    public override BlockEntity? CreateBlockEntity(BlockPos pos, BlockState state) => new ChestBlockEntity(pos);

    //HasBlockEntity chest has a block entity, pistons cannot push it
    public override bool HasBlockEntity => true;

    //GetShape single chest is 14 wide, left/right halves use the 15-deep connected shape, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => state.GetValue(TypeProperty) == ChestType.single
            ? Shape
            : HalfShapes[GetConnectedDirection(state)];

    //GetConnectedDirection direction of the other half: left half is clockwise, right half is counterclockwise, maps to vanilla method of the same name
    public static Direction GetConnectedDirection(BlockState state)
    {
        var facing = state.GetValue(FacingProperty).ToPrimitive();
        return state.GetValue(TypeProperty) == ChestType.left ? facing.ClockWise : facing.CounterClockWise;
    }

    //ChestCanConnectTo whether a neighbor state can pair into a double copper chest, maps to vanilla chestCanConnectTo
    public virtual bool ChestCanConnectTo(BlockState blockState)
        => IsCopperChestOwner(blockState.Owner) && blockState.HasProperty(TypeProperty);

    private static bool IsCopperChestOwner(RegBlock owner)
        => owner is CopperChestBlock
            || owner is not null
               && (owner.Id.Path == "copper_chest"
                   || owner.Id.Path.EndsWith("_copper_chest", StringComparison.Ordinal));

    //GetStateForPlacement picks the facing and chest type from adjacent single chests, waterlogs from replaced water
    //and picks the least oxidized connected chest variant, maps to vanilla CopperChestBlock.getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
    {
        var facing = horizontalFacing.Opposite;
        var state = DefaultBlockState
            .SetValue(FacingProperty, facing.ToState())
            .SetValue(TypeProperty, GetChestType(level, pos, facing))
            .SetValue(WaterloggedProperty, level.GetFluidState(pos).Is(Fluids.Water));
        return GetLeastOxidizedChestOfConnectedBlocks(state, level, pos);
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetStateForPlacement(level, pos, face, horizontalFacing, horizontalFacing);

    private ChestType GetChestType(ServerLevel? level, BlockPos pos, Direction facing)
    {
        if (CandidatePartnerFacing(level, pos, facing.ClockWise) is { } clockwise && clockwise == facing)
            return ChestType.left;
        if (CandidatePartnerFacing(level, pos, facing.CounterClockWise) is { } counterClockwise
            && counterClockwise == facing)
            return ChestType.right;
        return ChestType.single;
    }

    private Direction? CandidatePartnerFacing(ServerLevel? level, BlockPos pos, Direction neighbourDirection)
    {
        if (level is null) return null;
        var state = level.GetBlockState(pos.Offset(neighbourDirection));
        if (state is not { } neighbour || !ChestCanConnectTo(neighbour)) return null;
        if (neighbour.GetValue(TypeProperty) != ChestType.single) return null;
        return neighbour.GetValue(FacingProperty).ToPrimitive();
    }

    //GetLeastOxidizedChestOfConnectedBlocks when two chests with different oxidation stages pair, both become the less oxidized variant
    //Waxed/unwaxed mismatches are normalized onto the unwaxed variant first, maps to vanilla method of the same name
    private static BlockState GetLeastOxidizedChestOfConnectedBlocks(BlockState state, ServerLevel level, BlockPos pos)
    {
        if (state.GetValue(TypeProperty) == ChestType.single) return state;
        if (state.Owner is not CopperChestBlock copperChestBlock) return state;
        var connectedPos = pos.Offset(GetConnectedDirection(state));
        var connectedState = level.GetBlockState(connectedPos);
        if (connectedState is not { } neighbour) return state;
        if (neighbour.Owner is not CopperChestBlock connectedChestBlock) return state;
        var updatedState = state;
        var connectedPredicted = neighbour;
        if (copperChestBlock.IsWaxed() != connectedChestBlock.IsWaxed())
        {
            updatedState = UnwaxBlock(copperChestBlock, state).OrElse(updatedState);
            connectedPredicted = UnwaxBlock(connectedChestBlock, neighbour).OrElse(connectedPredicted);
        }
        var leastOxidizedBlock = copperChestBlock.GetState().CompareTo(connectedChestBlock.GetState()) <= 0
            ? updatedState.Owner
            : connectedPredicted.Owner;
        return WeatheringCopper.WithPropertiesOf(leastOxidizedBlock, updatedState);
    }

    //UnwaxBlock maps a waxed copper chest onto its unwaxed counterpart by removing the waxed_ prefix, maps to vanilla unwaxBlock
    private static Optional<BlockState> UnwaxBlock(CopperChestBlock copperChestBlock, BlockState state)
    {
        if (!copperChestBlock.IsWaxed()) return Optional<BlockState>.Of(state);
        var path = state.Owner.Id.Path;
        if (!path.StartsWith("waxed_", StringComparison.Ordinal)) return Optional<BlockState>.Empty();
        var unwaxedName = path["waxed_".Length..];
        if (!Blocks.TryGetBlock(unwaxedName, out var unwaxed)) return Optional<BlockState>.Empty();
        return Optional<BlockState>.Of(WeatheringCopper.WithPropertiesOf(unwaxed, state));
    }

    //GetFromCopperBlock converts a copper building block into the matching copper chest variant, maps to vanilla getFromCopperBlock
    public static BlockState GetFromCopperBlock(RegBlock copperBlock, Direction facing, ServerLevel level, BlockPos pos)
    {
        var chestName = CopperBlockToChestName(copperBlock.Id.Path);
        var chestBlock = Blocks.GetBlock(chestName);
        if (chestBlock is CopperChestBlock copperChest)
        {
            var chestType = copperChest.GetChestType(level, pos, facing);
            var state = copperChest.DefaultBlockState
                .SetValue(FacingProperty, facing.ToState())
                .SetValue(TypeProperty, chestType);
            return GetLeastOxidizedChestOfConnectedBlocks(state, level, pos);
        }
        var fallback = chestBlock.DefaultBlockState
            .SetValue(FacingProperty, facing.ToState())
            .SetValue(TypeProperty, ChestType.single);
        return fallback.HasProperty(WaterloggedProperty)
            ? fallback.SetValue(WaterloggedProperty, level.GetFluidState(pos).Is(Fluids.Water))
            : fallback;
    }

    private static string CopperBlockToChestName(string copperName) => copperName switch
    {
        "copper_block" => "copper_chest",
        "exposed_copper" => "exposed_copper_chest",
        "weathered_copper" => "weathered_copper_chest",
        "oxidized_copper" => "oxidized_copper_chest",
        "waxed_copper_block" => "waxed_copper_chest",
        "waxed_exposed_copper" => "waxed_exposed_copper_chest",
        "waxed_weathered_copper" => "waxed_weathered_copper_chest",
        "waxed_oxidized_copper" => "waxed_oxidized_copper_chest",
        _ => "copper_chest",
    };

    //UpdateShape updates the double-chest pairing, schedules the water tick and follows a connected copper chest's variant, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(WaterloggedProperty))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        var blockState = state;
        if (ChestCanConnectTo(neighbourState) && directionToNeighbour.IsHorizontal)
        {
            var neighbourType = neighbourState.GetValue(TypeProperty);
            if (blockState.GetValue(TypeProperty) == ChestType.single && neighbourType != ChestType.single
                && blockState.GetValue(FacingProperty) == neighbourState.GetValue(FacingProperty)
                && GetConnectedDirection(neighbourState) == directionToNeighbour.Opposite)
                blockState = blockState.SetValue(TypeProperty, Opposite(neighbourType));
        }
        else if (GetConnectedDirection(blockState) == directionToNeighbour)
        {
            blockState = blockState.SetValue(TypeProperty, ChestType.single);
        }
        if (ChestCanConnectTo(neighbourState)
            && blockState.GetValue(TypeProperty) != ChestType.single
            && GetConnectedDirection(blockState) == directionToNeighbour)
            return WeatheringCopper.WithPropertiesOf(neighbourState.Owner, blockState);
        return blockState;
    }

    private static ChestType Opposite(ChestType type) => type == ChestType.left ? ChestType.right : ChestType.left;

    //GetFluidState a waterlogged copper chest holds a water source, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(WaterloggedProperty) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    //UseOn opens the single or combined container menu, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
    {
        if (TryGetDouble(level, pos, state) is { } pair)
        {
            player.OpenMenu(new DoubleChestMenuProvider(pair.First, pair.Second));
            player.AwardStat(GameStats.Custom.Get(GameStats.OpenChest));
            return true;
        }
        if (level.GetBlockEntity<ChestBlockEntity>(pos) is not { } chest) return false;
        player.OpenMenu(chest);
        player.AwardStat(GameStats.Custom.Get(GameStats.OpenChest));
        return true;
    }

    //TryGetDouble gets both halves of a double chest; the two halves must be complementary and both copper chests, maps to vanilla DoubleBlockCombiner
    private static (ChestBlockEntity First, ChestBlockEntity Second)? TryGetDouble(ServerLevel level, BlockPos pos,
        BlockState state)
    {
        var type = state.GetValue(TypeProperty);
        if (type == ChestType.single) return null;
        var partnerPos = pos.Offset(GetConnectedDirection(state));
        var partnerState = level.GetBlockState(partnerPos);
        if (partnerState is not { } partner || !ChestCanConnectStatic(partner)) return null;
        var partnerType = partner.GetValue(TypeProperty);
        if (partnerType == ChestType.single || partnerType == type) return null;
        if (level.GetBlockEntity<ChestBlockEntity>(pos) is not { } self) return null;
        if (level.GetBlockEntity<ChestBlockEntity>(partnerPos) is not { } other) return null;
        return type == ChestType.right ? (self, other) : (other, self);
    }

    private static bool ChestCanConnectStatic(BlockState blockState)
        => IsCopperChestOwner(blockState.Owner) && blockState.HasProperty(TypeProperty);

    //DoubleChestMenuProvider double chest menu, title uses vanilla container.chestDouble
    private sealed class DoubleChestMenuProvider(ChestBlockEntity first, ChestBlockEntity second) : MenuProvider
    {
        public Component DisplayName => Component.Translatable("container.chestDouble");

        public AbstractContainerMenu CreateMenu(int containerId, PlayerInventory inventory, ServerPlayer player)
            => ChestMenu.SixRows(containerId, inventory, new CompoundContainer(first, second));
    }

    //HasAnalogOutputSignal comparators read chest fullness, maps to vanilla hasAnalogOutputSignal
    public override bool HasAnalogOutputSignal => true;

    //GetAnalogOutputSignal computes the comparator signal from the single or combined container, maps to vanilla getAnalogOutputSignal
    public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
    {
        Container? container = null;
        if (TryGetDouble(level, pos, state) is { } pair)
            container = new CompoundContainer(pair.First, pair.Second);
        else if (level.GetBlockEntity<ChestBlockEntity>(pos) is { } single)
            container = single;
        return AbstractContainerMenu.GetRedstoneSignalFromContainer(container);
    }

    //IsPathfindable chests are never passable, maps to vanilla isPathfindable
    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    //Rotate turns the facing with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));
}
