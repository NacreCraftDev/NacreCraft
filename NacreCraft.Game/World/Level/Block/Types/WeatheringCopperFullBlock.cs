using NacreCraft.Codec;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using WeatherState = NacreCraft.Game.World.Level.Block.WeatheringCopperCollection.WeatherState;

namespace NacreCraft.Game.World.Level.Block;

//WeatheringCopperFullBlock full copper building blocks such as copper block, cut copper and chiseled copper, maps to vanilla net.minecraft.world.level.block.WeatheringCopperFullBlock
//A full cube with no extra state properties; it oxidizes over random ticks
public class WeatheringCopperFullBlock : BlockBehaviour, WeatheringCopper
{
    //CODEC block definition codec, maps to vanilla WeatheringCopperFullBlock.CODEC
    //Fields follow vanilla order: weathering_state then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<WeatheringCopperFullBlock, WeatherState, BlockPropertiesUnit>(
            BlockCodecs.WeatherStateCodec.FieldOf("weathering_state")
                .ForGetter<WeatheringCopperFullBlock, WeatherState>(block => block.GetAge()),
            BlockCodecs.PropertiesField<WeatheringCopperFullBlock>(),
            (weatherState, _) => new WeatheringCopperFullBlock(CanonicalName(weatherState), weatherState)));

    private readonly string _name;
    private readonly WeatherState _weatherState;

    public WeatheringCopperFullBlock(string name) : this(name, WeatheringCopper.StateFromName(name)) { }

    public WeatheringCopperFullBlock(string name, WeatherState weatherState)
    {
        _name = name;
        _weatherState = weatherState;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Vanilla copper building blocks have hardness 3 and need the correct tool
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

    //CanonicalName recovers the vanilla registry path implied by the oxidation stage for decode
    private static string CanonicalName(WeatherState state) => state switch
    {
        WeatherState.Exposed => "exposed_copper",
        WeatherState.Weathered => "weathered_copper",
        WeatherState.Oxidized => "oxidized_copper",
        _ => "copper_block",
    };

    //GetNext the next oxidation state with copied properties, maps to vanilla getNext
    public Optional<BlockState> GetNext(BlockState state) => WeatheringCopper.NextState(state);

    //GetChanceModifier oxidation chance multiplier for the current stage, maps to vanilla getChanceModifier
    public float GetChanceModifier() => WeatheringCopper.ChanceModifierFor(_weatherState);
}
