using NacreCraft.Codec;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using WeatherState = NacreCraft.Game.World.Level.Block.WeatheringCopperCollection.WeatherState;

namespace NacreCraft.Game.World.Level.Block;

//WeatheringCopperStairBlock copper stairs that oxidize over time, maps to vanilla net.minecraft.world.level.block.WeatheringCopperStairBlock
//Shares all stair shape/placement/waterlogging behavior with StairBlock and adds the age-driven random tick weathering
public class WeatheringCopperStairBlock : StairBlock, WeatheringCopper
{
    //CODEC block definition codec, maps to vanilla WeatheringCopperStairBlock.CODEC
    //Fields follow vanilla order: weathering_state, base_state then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of3<WeatheringCopperStairBlock, WeatherState, BlockState, BlockPropertiesUnit>(
            BlockCodecs.WeatherStateCodec.FieldOf("weathering_state")
                .ForGetter<WeatheringCopperStairBlock, WeatherState>(block => block.GetAge()),
            BlockStateCodec.Instance.FieldOf("base_state")
                .ForGetter<WeatheringCopperStairBlock, BlockState>(block => block.GetBaseState()),
            BlockCodecs.PropertiesField<WeatheringCopperStairBlock>(),
            (weatherState, baseState, _) =>
                new WeatheringCopperStairBlock(CanonicalName(weatherState), weatherState, baseState)));

    private readonly string _name;
    private readonly WeatherState _weatherState;
    private readonly BlockState? _codecBaseState;

    public WeatheringCopperStairBlock(string name) : base(name)
    {
        _name = name;
        _weatherState = WeatheringCopper.StateFromName(name);
        _codecBaseState = null;
    }

    public WeatheringCopperStairBlock(string name, WeatherState weatherState) : base(name)
    {
        _name = name;
        _weatherState = weatherState;
        _codecBaseState = null;
    }

    public WeatheringCopperStairBlock(string name, BlockState baseState) : base(name, baseState)
    {
        _name = name;
        _weatherState = WeatheringCopper.StateFromName(name);
        _codecBaseState = baseState;
    }

    public WeatheringCopperStairBlock(string name, WeatherState weatherState, BlockState baseState)
        : base(name, baseState)
    {
        _name = name;
        _weatherState = weatherState;
        _codecBaseState = baseState;
    }

    //Vanilla cut copper stairs have hardness 3 and need the correct tool
    public override float DestroySpeed => 3.0f;
    public override bool RequiresCorrectToolForDrops => true;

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

    //GetBaseState the base state carried by the codec, deriving the matching cut copper block when none was supplied
    public BlockState GetBaseState() => _codecBaseState ?? DeriveBaseState();

    private BlockState DeriveBaseState()
    {
        const string suffix = "_stairs";
        var baseName = _name.EndsWith(suffix, StringComparison.Ordinal) ? _name[..^suffix.Length] : _name;
        return Blocks.TryGetBlock(baseName, out var baseBlock) ? baseBlock.DefaultBlockState : DefaultBlockState;
    }

    //CanonicalName recovers the vanilla registry path implied by the oxidation stage for decode
    private static string CanonicalName(WeatherState state) => state switch
    {
        WeatherState.Exposed => "exposed_cut_copper_stairs",
        WeatherState.Weathered => "weathered_cut_copper_stairs",
        WeatherState.Oxidized => "oxidized_cut_copper_stairs",
        _ => "cut_copper_stairs",
    };

    //GetNext the next oxidation state with copied properties, maps to vanilla getNext
    public Optional<BlockState> GetNext(BlockState state) => WeatheringCopper.NextState(state);

    //GetChanceModifier oxidation chance multiplier for the current stage, maps to vanilla getChanceModifier
    public float GetChanceModifier() => WeatheringCopper.ChanceModifierFor(_weatherState);
}
