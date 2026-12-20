using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using WeatherState = NacreCraft.Game.World.Level.Block.WeatheringCopperCollection.WeatherState;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//CopperBulbBlock copper bulb, maps to vanilla net.minecraft.world.level.block.CopperBulbBlock
//A redstone-toggled lamp that flips its lit state on every rising edge and emits comparator output 15 while lit
//The light emission depends on the oxidation stage of the bulb: 15, 12, 8 and 4 for the four stages
public class CopperBulbBlock : BlockBehaviour
{
    //Vanilla copper bulb sound events are not yet registered in SoundEvents, so the two local constants carry the same ids
    private static readonly SoundEvent CopperBulbTurnOn = new(Identifier.WithDefaultNamespace("block.copper_bulb.turn_on"));
    private static readonly SoundEvent CopperBulbTurnOff = new(Identifier.WithDefaultNamespace("block.copper_bulb.turn_off"));

    public static readonly BooleanProperty Lit = BlockStateProperties.Lit;
    public static readonly BooleanProperty Powered = BlockStateProperties.Powered;

    private readonly string _name;
    private readonly WeatherState _weatherState;

    public CopperBulbBlock(string name) : this(name, WeatheringCopper.StateFromName(name)) { }

    public CopperBulbBlock(string name, WeatherState weatherState)
    {
        _name = name;
        _weatherState = weatherState;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //The oxidation stage parsed from the registry name or supplied by the weathering subclass
    public WeatherState GetWeatherState() => _weatherState;

    //Vanilla copper bulb has hardness 3 and needs the correct tool
    public override float DestroySpeed => 3.0f;
    public override bool RequiresCorrectToolForDrops => true;

    //Properties states follow lit|powered in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["lit"] = Lit,
        ["powered"] = Powered,
    };

    //Default state is unlit and unpowered, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(Lit, false).SetValue(Powered, false);

    //Vanilla copper bulbs never conduct redstone, maps to isRedstoneConductor(Blocks::never)
    public override bool IsRedstoneConductor(ServerLevel level, BlockPos pos, BlockState state) => false;

    //GetLightEmission emits the per-stage bulb brightness only while lit, maps to Blocks.litBlockEmission of the registration light levels
    public override int GetLightEmission(BlockState state)
        => state.GetValue(Lit) ? LightForStage(_weatherState) : 0;

    private static int LightForStage(WeatherState state) => state switch
    {
        WeatherState.Unaffected => 15,
        WeatherState.Exposed => 12,
        WeatherState.Weathered => 8,
        _ => 4,
    };

    //OnPlace checks the input signal when a different block is replaced by this bulb, maps to vanilla onPlace
    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
    {
        if (!ReferenceEquals(oldState.Owner, state.Owner)) CheckAndFlip(state, level, pos);
    }

    //NeighborChanged re-checks the input signal whenever a neighbor changes, maps to vanilla neighborChanged
    public override void NeighborChanged(ServerLevel level, BlockPos pos, BlockState state, RegBlock changedBlock,
        bool movedByPiston)
        => CheckAndFlip(state, level, pos);

    //CheckAndFlip flips the lit state on a powered rising edge and stores the new powered state, maps to vanilla checkAndFlip
    public void CheckAndFlip(BlockState state, ServerLevel level, BlockPos pos)
    {
        var signal = level.HasNeighborSignal(pos);
        if (signal == state.GetValue(Powered)) return;
        var newState = state;
        if (!state.GetValue(Powered))
        {
            newState = newState.Cycle(Lit);
            var sound = newState.GetValue(Lit) ? CopperBulbTurnOn : CopperBulbTurnOff;
            level.PlaySound(sound, SoundSource.Blocks, pos, 1f, 1f);
        }
        level.SetBlock(pos, newState.SetValue(Powered, signal),
            BlockUpdateFlags.Neighbours | BlockUpdateFlags.Clients);
    }

    //HasAnalogOutputSignal comparators read the lit state, maps to vanilla hasAnalogOutputSignal
    public override bool HasAnalogOutputSignal => true;

    //GetAnalogOutputSignal returns 15 while lit and 0 otherwise, maps to vanilla getAnalogOutputSignal
    public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
    {
        var current = level.GetBlockState(pos) ?? state;
        return current.GetValue(Lit) ? 15 : 0;
    }
}
