using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.Enums;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using Half = NacreCraft.Registry.Enums.Half;
using RegBlock = NacreCraft.Registry.Block;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;
using WeatherState = NacreCraft.Game.World.Level.Block.WeatheringCopperCollection.WeatherState;

namespace NacreCraft.Game.World.Level.Block;

//WeatheringCopperTrapDoorBlock copper trapdoor that oxidizes over time, maps to vanilla net.minecraft.world.level.block.WeatheringCopperTrapDoorBlock
//The vanilla TrapDoorBlock base is local to Blocks.cs and sealed, so the trapdoor shape, placement, waterlogging, redstone and
//interaction rules are implemented here directly alongside the age-driven random tick weathering
public class WeatheringCopperTrapDoorBlock : BlockBehaviour, SimpleWaterloggedBlock, WeatheringCopper
{
    //CODEC block definition codec, maps to vanilla WeatheringCopperTrapDoorBlock.CODEC
    //Fields follow vanilla order: block_set_type, weathering_state then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of3<WeatheringCopperTrapDoorBlock, string, WeatherState, BlockPropertiesUnit>(
            BlockCodecs.BlockSetTypeCodec.FieldOf("block_set_type")
                .ForGetter<WeatheringCopperTrapDoorBlock, string>(block => block.GetBlockSetType()),
            BlockCodecs.WeatherStateCodec.FieldOf("weathering_state")
                .ForGetter<WeatheringCopperTrapDoorBlock, WeatherState>(block => block.GetAge()),
            BlockCodecs.PropertiesField<WeatheringCopperTrapDoorBlock>(),
            (blockSetType, weatherState, _) =>
                new WeatheringCopperTrapDoorBlock(CanonicalName(blockSetType, weatherState), blockSetType,
                    weatherState)));

    public static readonly EnumProperty<NacreCraft.Registry.Enums.Direction> FacingProperty =
        BlockStateProperties.HorizontalFacing;
    public static readonly EnumProperty<Half> HalfProperty = BlockStateProperties.HalfProperty;
    public static readonly BooleanProperty OpenProperty = BlockStateProperties.Open;
    public static readonly BooleanProperty PoweredProperty = BlockStateProperties.Powered;
    public static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;

    //TrapDoorShapes the six-direction shapes rotated from a three-pixel panel on the north face, maps to vanilla TrapDoorBlock.SHAPES
    private static readonly Dictionary<Direction, VoxelShape> TrapDoorShapes =
        Shapes.RotateAll(NacreCraft.Registry.Block.BoxZ(16.0, 13.0, 16.0));

    private static readonly Vec3 CenterOfBlock = new(0.5, 0.5, 0.5);

    private readonly string _name;
    private readonly string _blockSetType;
    private readonly WeatherState _weatherState;

    public WeatheringCopperTrapDoorBlock(string name) : this(name, WeatheringCopper.StateFromName(name)) { }

    public WeatheringCopperTrapDoorBlock(string name, WeatherState weatherState)
        : this(name, BlockSetTypeFromName(name), weatherState) { }

    public WeatheringCopperTrapDoorBlock(string name, string blockSetType, WeatherState weatherState)
    {
        _name = name;
        _blockSetType = blockSetType;
        _weatherState = weatherState;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //GetBlockSetType the block set type deciding trapdoor sounds and opening behavior, maps to vanilla TrapDoorBlock.getType
    public string GetBlockSetType() => _blockSetType;

    //Copper trapdoors open by hand and need the correct tool to drop, maps to vanilla BlockSetType.COPPER
    public bool CanOpenByHand => true;
    public override float DestroySpeed => 3.0f;
    public override bool RequiresCorrectToolForDrops => true;

    //Properties states follow facing|half|open|powered|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
        ["half"] = HalfProperty,
        ["open"] = OpenProperty,
        ["powered"] = PoweredProperty,
        ["waterlogged"] = WaterloggedProperty,
    };

    //Default state faces north, is closed on the bottom half and dry, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(FacingProperty, NacreCraft.Registry.Enums.Direction.north)
            .SetValue(HalfProperty, Half.bottom)
            .SetValue(OpenProperty, false)
            .SetValue(PoweredProperty, false)
            .SetValue(WaterloggedProperty, false);

    //GetShape the panel stands toward the facing when open and hugs the top or bottom per the half when closed, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
    {
        var key = state.GetValue(OpenProperty)
            ? state.GetValue(FacingProperty).ToPrimitive()
            : state.GetValue(HalfProperty) == Half.top ? Direction.Down : Direction.Up;
        return TrapDoorShapes[key];
    }

    //IsPathfindable passable on land or through the air when open and in water when waterlogged, maps to vanilla isPathfindable
    public override bool IsPathfindable(BlockState state, PathComputationType type) => type switch
    {
        PathComputationType.LAND => state.GetValue(OpenProperty),
        PathComputationType.WATER => state.GetValue(WaterloggedProperty),
        _ => state.GetValue(OpenProperty),
    };

    //UseOn copper trapdoors open by hand; toggles the open state and plays the sound, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
    {
        if (!CanOpenByHand) return false;
        Toggle(level, pos, state, player);
        return true;
    }

    //OnExplosionHit a wind charge toggles an unpowered copper trapdoor, maps to vanilla onExplosionHit
    public override void OnExplosionHit(BlockState state, ServerLevel level, BlockPos pos,
        NacreCraft.Game.World.Level.Explosion explosion, Action<ItemStack, BlockPos> onHit)
    {
        if (explosion.CanTriggerBlocks && !state.GetValue(PoweredProperty)) Toggle(level, pos, state, null);
        base.OnExplosionHit(state, level, pos, explosion, onHit);
    }

    //Toggle flips the open state, reschedules the water tick when waterlogged and plays the sound, maps to vanilla toggle
    private void Toggle(ServerLevel level, BlockPos pos, BlockState state, ServerPlayer? player)
    {
        var updated = state.Cycle(OpenProperty);
        level.SetBlock(pos, updated, BlockUpdateFlags.Clients);
        if (updated.GetValue(WaterloggedProperty))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        PlaySound(level, pos, updated.GetValue(OpenProperty), player);
    }

    //PlaySound open and close sound with the 0.9 to 1.0 pitch jitter, maps to vanilla playSound
    private void PlaySound(ServerLevel level, BlockPos pos, bool opening, ServerPlayer? player)
    {
        var sound = opening ? SoundEvents.CopperTrapdoorOpen : SoundEvents.CopperTrapdoorClose;
        level.PlaySound(sound, SoundSource.Blocks, pos, 1f, Random.Shared.NextSingle() * 0.1f + 0.9f);
        level.GameEvent(player, opening ? GameEvent.BlockOpen : GameEvent.BlockClose, pos);
    }

    //NeighborChanged opens and closes on a signal flip and records the new powered state, maps to vanilla neighborChanged
    public override void NeighborChanged(ServerLevel level, BlockPos pos, BlockState state, RegBlock changedBlock,
        bool movedByPiston)
    {
        var signal = level.HasNeighborSignal(pos);
        if (signal == state.GetValue(PoweredProperty)) return;
        if (state.GetValue(OpenProperty) != signal)
        {
            state = state.SetValue(OpenProperty, signal);
            PlaySound(level, pos, signal, null);
        }
        level.SetBlock(pos, state.SetValue(PoweredProperty, signal), BlockUpdateFlags.Clients);
        if (state.GetValue(WaterloggedProperty))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
    }

    //GetStateForPlacement a side click faces the clicked side and takes the half from the hit height; an existing signal
    //places it already open and powered while replaced water waterlogs it, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection, Vec3 hitLocal)
    {
        var state = face.IsHorizontal
            ? DefaultBlockState
                .SetValue(FacingProperty, face.ToState())
                .SetValue(HalfProperty, hitLocal.Y > 0.5 ? Half.top : Half.bottom)
            : DefaultBlockState
                .SetValue(FacingProperty, horizontalFacing.Opposite.ToState())
                .SetValue(HalfProperty, face == Direction.Up ? Half.bottom : Half.top);
        if (level.HasNeighborSignal(pos))
            state = state.SetValue(OpenProperty, true).SetValue(PoweredProperty, true);
        return state.SetValue(WaterloggedProperty, level.GetFluidState(pos).Is(Fluids.Water));
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetStateForPlacement(level, pos, face, horizontalFacing, lookingDirection, CenterOfBlock);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetStateForPlacement(level, pos, face, horizontalFacing, horizontalFacing, CenterOfBlock);

    //GetFluidState a waterlogged trapdoor holds a water source, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(WaterloggedProperty) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    //UpdateShape reschedules the water tick while waterlogged, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(WaterloggedProperty))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //Rotate turns the facing with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));

    //RandomTicks participates in random ticks, maps to vanilla isRandomlyTicking
    public override bool RandomTicks => true;

    //IsRandomlyTicking only blocks with a next oxidation stage keep ticking, maps to vanilla isRandomlyTicking
    public bool IsRandomlyTicking(BlockState state) => WeatheringCopper.GetNext(state.Owner).IsPresent;

    //RandomTick advances oxidation when the shuffled chance succeeds, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!IsRandomlyTicking(state)) return;
        ((ChangeOverTimeBlock<WeatherState>)this).ChangeOverTime(state, level, pos, random);
    }

    //GetAge the configured oxidation stage, maps to vanilla getAge
    public WeatherState GetAge() => _weatherState;

    //BlockSetTypeFromName infers the vanilla block set type from the registry name, copper trapdoors always use copper
    private static string BlockSetTypeFromName(string name)
    {
        if (name.Contains("copper_trapdoor", StringComparison.Ordinal)) return "copper";
        const string suffix = "_trapdoor";
        return name.EndsWith(suffix, StringComparison.Ordinal) ? name[..^suffix.Length] : "copper";
    }

    //CanonicalName recovers a registry path from the decoded block set type and oxidation stage
    private static string CanonicalName(string blockSetType, WeatherState state)
        => blockSetType != "copper"
            ? blockSetType + "_trapdoor"
            : state switch
            {
                WeatherState.Exposed => "exposed_copper_trapdoor",
                WeatherState.Weathered => "weathered_copper_trapdoor",
                WeatherState.Oxidized => "oxidized_copper_trapdoor",
                _ => "copper_trapdoor",
            };

    //GetNext the next oxidation state with copied properties, maps to vanilla getNext
    public Optional<BlockState> GetNext(BlockState state) => WeatheringCopper.NextState(state);

    //GetChanceModifier oxidation chance multiplier for the current stage, maps to vanilla getChanceModifier
    public float GetChanceModifier() => WeatheringCopper.ChanceModifierFor(_weatherState);
}
