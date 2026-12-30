using NacreCraft.Game.World.Level.GameEvents;
using NacreCraft.Game.World.Level.GameEvents.Vibrations;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.Enums;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using SculkPhase = NacreCraft.Registry.Enums.SculkSensorPhase;

namespace NacreCraft.Game.World.Level.Block;

//CalibratedSculkSensorBlock calibrated sculk sensor, maps to vanilla net.minecraft.world.level.block.CalibratedSculkSensorBlock
//Same vibration listener as the sculk sensor but with range 16, active ticks 10, and a FACEING-side comparator that filters vibrations by frequency
public class CalibratedSculkSensorBlock : BaseEntityBlock, SimpleWaterloggedBlock
{
    //FACING the calibrated filter input side, maps to vanilla CalibratedSculkSensorBlock.FACING
    public static readonly EnumProperty<StateDirection> FACING = BlockStateProperties.HorizontalFacing;

    //PHASE sensor phase, maps to vanilla SculkSensorBlock.PHASE
    public static readonly EnumProperty<SculkPhase> PHASE = BlockStateProperties.SculkSensorPhaseProperty;

    //POWER redstone output strength, maps to vanilla SculkSensorBlock.POWER
    public static readonly IntegerProperty POWER = BlockStateProperties.Power;

    //WATERLOGGED whether the sensor is waterlogged, maps to vanilla SculkSensorBlock.WATERLOGGED
    public static readonly BooleanProperty WATERLOGGED = BlockStateProperties.Waterlogged;

    //ActiveTicks how long the sensor stays active, maps to vanilla CalibratedSculkSensorBlock.getActiveTicks
    public const int ActiveTicks = 10;

    //CooldownTicks how long the sensor stays on cooldown, maps to vanilla COOLDOWN_TICKS
    public const int CooldownTicks = 10;

    //SensorShape slab-high sensor box, maps to vanilla SHAPE
    private static readonly VoxelShape SensorShape = NacreCraft.Registry.Block.Column(16.0, 0.0, 8.0);

    //Sensor sounds, maps to vanilla SCULK_CLICKING / SCULK_CLICKING_STOP / AMETHYST_BLOCK_RESONATE
    private static readonly SoundEvent ClickingSound =
        new(Identifier.WithDefaultNamespace("block.sculk_sensor.clicking"));
    private static readonly SoundEvent ClickingStopSound =
        new(Identifier.WithDefaultNamespace("block.sculk_sensor.clicking_stop"));
    private static readonly SoundEvent AmethystResonateSound =
        new(Identifier.WithDefaultNamespace("block.amethyst_block.resonate"));

    private readonly string _name;

    public CalibratedSculkSensorBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow facing|power|sculk_sensor_phase|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FACING,
        ["power"] = POWER,
        ["sculk_sensor_phase"] = PHASE,
        ["waterlogged"] = WATERLOGGED,
    };

    //Vanilla calibrated sensor default state is FACING=north PHASE=inactive POWER=0 WATERLOGGED=false
    protected override BlockState CreateDefaultState()
        => StateDefinition.PossibleStates[0]
            .SetValue(FACING, StateDirection.north)
            .SetValue(PHASE, SculkPhase.inactive)
            .SetValue(POWER, 0)
            .SetValue(WATERLOGGED, false);

    //Vanilla calibrated sculk sensor hardness 1.5
    public override float DestroySpeed => 1.5f;

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => SensorShape;

    public override bool IsSignalSource => true;

    public override int OwnSignal(ServerLevel level, BlockPos pos, BlockState state)
        => state.GetValue(POWER);

    //GetSignal calibrated sensor gives no signal toward the side its FACING points to, maps to vanilla override
    public override int GetSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => direction != state.GetValue(FACING).ToPrimitive() ? OwnSignal(level, pos, state) : 0;

    //GetDirectSignal only the top face passes the signal on directly, maps to vanilla SculkSensorBlock override
    public override int GetDirectSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => direction == Direction.Up ? GetSignal(level, pos, state, direction) : 0;

    //GetStateForPlacement preserves water and faces the player, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        var fluidState = level.GetFluidState(pos);
        return DefaultBlockState
            .SetValue(WATERLOGGED, fluidState.Type.IsSame(Fluids.Water))
            .SetValue(FACING, horizontalFacing.ToState());
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetStateForPlacement(level, pos, face, horizontalFacing);

    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(WATERLOGGED) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state)
        => new CalibratedSculkSensorBlockEntity(pos);

    //Tick advances the active/cooldown phase countdown, maps to vanilla SculkSensorBlock.tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        var phase = GetPhase(state);
        if (phase != SculkPhase.active)
        {
            if (phase != SculkPhase.cooldown) return;
            level.SetBlock(pos, SetPhase(state, SculkPhase.inactive), BlockUpdateFlags.All);
            if (!state.GetValue(WATERLOGGED))
                level.PlaySound(ClickingStopSound, SoundSource.Blocks, pos, 1.0f,
                    level.Random.NextFloat() * 0.2f + 0.8f);
            return;
        }
        Deactivate(level, pos, state);
    }

    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
    {
        base.OnPlace(level, pos, state, oldState, movedByPiston);
        if (ReferenceEquals(oldState.Owner, state.Owner)) return;
        if (state.GetValue(POWER) > 0 && !level.HasScheduledTick(pos, state.Owner))
            level.SetBlock(pos, state.SetValue(POWER, 0),
                BlockUpdateFlags.Clients | BlockUpdateFlags.KnownShape);
    }

    public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
        bool movedByPiston)
    {
        if (GetPhase(state) == SculkPhase.active) UpdateNeighbours(level, pos, state);
    }

    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(WATERLOGGED))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    private static void UpdateNeighbours(ServerLevel level, BlockPos pos, BlockState state)
    {
        var block = state.Owner;
        level.UpdateNeighborsAt(pos, block);
        level.UpdateNeighborsAt(pos.Offset(Direction.Down), block);
    }

    //GetPhase reads the sensor phase, maps to vanilla SculkSensorBlock.getPhase
    public static SculkPhase GetPhase(BlockState state)
        => state.GetValue(PHASE);

    //CanActivate whether the sensor is idle, maps to vanilla canActivate
    public static bool CanActivate(BlockState state)
        => GetPhase(state) == SculkPhase.inactive;

    private static BlockState SetPhase(BlockState state, SculkPhase phase)
        => state.SetValue(PHASE, phase);

    //Deactivate drops the sensor to cooldown and clears the redstone output, maps to vanilla deactivate
    public static void Deactivate(ServerLevel level, BlockPos pos, BlockState state)
    {
        level.SetBlock(pos,
            SetPhase(state, SculkPhase.cooldown).SetValue(POWER, 0), BlockUpdateFlags.All);
        level.ScheduleTick(pos, state.Owner, CooldownTicks);
        UpdateNeighbours(level, pos, state);
    }

    //GetActiveTicks active duration, ten ticks for the calibrated sensor, maps to vanilla getActiveTicks
    public virtual int GetActiveTicks() => ActiveTicks;

    //Activate puts the sensor into the active phase and emits the corresponding signal, maps to vanilla activate
    public void Activate(NacreCraft.Registry.Entity? sourceEntity, ServerLevel level, BlockPos pos,
        BlockState state, int calculatedPower, int vibrationFrequency)
    {
        level.SetBlock(pos,
            SetPhase(state, SculkPhase.active).SetValue(POWER, calculatedPower), BlockUpdateFlags.All);
        level.ScheduleTick(pos, state.Owner, GetActiveTicks());
        UpdateNeighbours(level, pos, state);
        TryResonateVibration(sourceEntity, level, pos, vibrationFrequency);
        level.GameEvent(sourceEntity, GameEvent.SculkSensorTendrilsClicking,
            new Vec3(pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5));
        if (!state.GetValue(WATERLOGGED))
            level.PlaySound(ClickingSound, SoundSource.Blocks, pos, 1.0f,
                level.Random.NextFloat() * 0.2f + 0.8f);
    }

    //TryResonateVibration pings amethyst vibrations resonators with the matching resonance event, maps to vanilla tryResonateVibration
    public static void TryResonateVibration(NacreCraft.Registry.Entity? sourceEntity, ServerLevel level,
        BlockPos pos, int vibrationFrequency)
    {
        if (vibrationFrequency <= 0 || vibrationFrequency > 15) return;
        var resonanceEvent = VibrationSystem.GetResonanceEventByFrequency(vibrationFrequency);
        foreach (var direction in Direction.Values)
        {
            var relativePos = pos.Offset(direction);
            if (level.GetBlockState(relativePos) is not { } neighbour) continue;
            if (!neighbour.Is(BlockTags.VibrationResonators)) continue;
            level.GameEvent(null, resonanceEvent, new Vec3(relativePos.X + 0.5, relativePos.Y + 0.5, relativePos.Z + 0.5),
                GameEvent.Context.Of(sourceEntity, neighbour));
            level.PlaySound(AmethystResonateSound, SoundSource.Blocks, relativePos, 1.0f, ResonancePitch(vibrationFrequency));
        }
    }

    //ResonancePitch maps the frequency to a note pitch, maps to vanilla RESONANCE_PITCH_BEND
    private static float ResonancePitch(int frequency)
    {
        var toneMap = new[] { 0, 0, 2, 4, 6, 7, 9, 10, 12, 14, 15, 18, 19, 21, 22, 24 };
        var note = toneMap[Math.Clamp(frequency, 0, 15)];
        return MathF.Pow(2.0f, (note - 12) / 12.0f);
    }

    public override bool HasAnalogOutputSignal => true;

    public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => GetPhase(state) == SculkPhase.active
            ? level.GetBlockEntity<CalibratedSculkSensorBlockEntity>(pos)?.LastVibrationFrequency ?? 0
            : 0;

    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    public override bool UseShapeForLightOcclusion => true;
}
