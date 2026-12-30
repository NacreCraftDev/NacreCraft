using NacreCraft.Game.World.Level.GameEvents;
using NacreCraft.Game.World.Level.GameEvents.Vibrations;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//CalibratedSculkSensorBlockEntity the calibrated sculk sensor vibration storage and frequency filter, maps to vanilla CalibratedSculkSensorBlockEntity
//Listens in a 16 block radius and filters vibrations by the comparator signal entering the facing side
public sealed class CalibratedSculkSensorBlockEntity : BlockEntity, VibrationSystem
{
    public const int ListenerRange = 16;

    private readonly VibrationSystem.Listener _listener;
    private readonly VibrationSystem.User _user;

    public CalibratedSculkSensorBlockEntity(BlockPos pos) : base(BlockEntityTypes.CALIBRATED_SCULK_SENSOR, pos)
    {
        _user = new CalibratedVibrationUser(this, pos);
        _listener = new VibrationSystem.Listener(this);
    }

    public int LastVibrationFrequency { get; set; }

    public VibrationSystem.Data VibrationData { get; } = new();

    public VibrationSystem.User VibrationUser => _user;

    public VibrationSystem.Listener Listener => _listener;

    public BlockState? BlockState => Level?.GetBlockState(Pos);

    public override void Tick()
    {
        if (Level is { } level) VibrationSystem.Ticker.Tick(level, VibrationData, _user);
    }

    public override void SaveAdditional(CompoundTag tag)
        => tag.PutInt("last_vibration_frequency", LastVibrationFrequency);

    public override void LoadAdditional(CompoundTag tag)
        => LastVibrationFrequency = tag.GetIntOr("last_vibration_frequency", 0);

    //CalibratedVibrationUser the sensor's listener behaviour with the 16 block radius and frequency filter, maps to vanilla CalibratedSculkSensorBlockEntity.VibrationUser
    private sealed class CalibratedVibrationUser(CalibratedSculkSensorBlockEntity sensor, BlockPos pos)
        : VibrationSystem.User
    {
        private readonly BlockPositionSource _positionSource = new(pos);

        public int ListenerRadius => ListenerRange;

        public PositionSource PositionSource => _positionSource;

        public bool CanTriggerAvoidVibration => true;

        public bool RequiresAdjacentChunksToBeTicking => true;

        //CanReceiveVibration filters by the comparator signal entering the facing side, then runs the base sensor checks
        public bool CanReceiveVibration(ServerLevel level, BlockPos sourcePos, GameEvent gameEvent,
            GameEvent.Context context)
        {
            if (sensor.BlockState is not { } state || !CalibratedSculkSensorBlock.CanActivate(state)) return false;
            var comparisonType = GetBackSignal(level, pos, state);
            var frequency = VibrationSystem.GetGameEventFrequency(gameEvent);
            if (comparisonType != 0 && frequency != comparisonType) return false;
            if (sourcePos == pos
                && (ReferenceEquals(gameEvent, GameEvent.BlockDestroy)
                    || ReferenceEquals(gameEvent, GameEvent.BlockPlace))) return false;
            return frequency != 0;
        }

        private static int GetBackSignal(ServerLevel level, BlockPos pos, BlockState state)
        {
            var direction = state.GetValue(CalibratedSculkSensorBlock.FACING).ToPrimitive().Opposite;
            return level.GetSignal(pos.Offset(direction), direction);
        }

        public void OnReceiveVibration(ServerLevel level, BlockPos sourcePos, GameEvent gameEvent,
            NacreCraft.Registry.Entity? entity, NacreCraft.Registry.Entity? projectileOwner,
            float receivingDistance)
        {
            if (sensor.BlockState is not { } state || !CalibratedSculkSensorBlock.CanActivate(state)) return;
            if (state.Owner is not CalibratedSculkSensorBlock block) return;
            var frequency = VibrationSystem.GetGameEventFrequency(gameEvent);
            sensor.LastVibrationFrequency = frequency;
            var power = VibrationSystem.GetRedstoneStrengthForDistance(receivingDistance, ListenerRange);
            block.Activate(entity, level, pos, state, power, frequency);
        }

        public void OnDataChanged() => sensor.Level?.BlockEntityChanged(sensor.Pos);
    }
}
