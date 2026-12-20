using NacreCraft.Codec;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using WeatherState = NacreCraft.Game.World.Level.Block.WeatheringCopperCollection.WeatherState;

namespace NacreCraft.Game.World.Level.Block;

//WeatheringCopperGrateBlock copper grate that oxidizes over time, maps to vanilla net.minecraft.world.level.block.WeatheringCopperGrateBlock
//Shares the waterlogged transparent behavior with WaterloggedTransparentBlock and adds the age-driven random tick weathering
public class WeatheringCopperGrateBlock : WaterloggedTransparentBlock, WeatheringCopper
{
    //CODEC block definition codec, maps to vanilla WeatheringCopperGrateBlock.CODEC
    //Fields follow vanilla order: weathering_state then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<WeatheringCopperGrateBlock, WeatherState, BlockPropertiesUnit>(
            BlockCodecs.WeatherStateCodec.FieldOf("weathering_state")
                .ForGetter<WeatheringCopperGrateBlock, WeatherState>(block => block.GetAge()),
            BlockCodecs.PropertiesField<WeatheringCopperGrateBlock>(),
            (weatherState, _) => new WeatheringCopperGrateBlock(CanonicalName(weatherState), weatherState)));

    private readonly WeatherState _weatherState;

    public WeatheringCopperGrateBlock(string name) : base(name)
        => _weatherState = WeatheringCopper.StateFromName(name);

    public WeatheringCopperGrateBlock(string name, WeatherState weatherState) : base(name)
        => _weatherState = weatherState;

    //Vanilla copper grate has hardness 3 and needs the correct tool
    public override float DestroySpeed => 3.0f;
    public override bool RequiresCorrectToolForDrops => true;

    //Copper grates never conduct redstone, maps to vanilla isRedstoneConductor(Blocks::never)
    public override bool IsRedstoneConductor(ServerLevel level, BlockPos pos, BlockState state) => false;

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
        WeatherState.Exposed => "exposed_copper_grate",
        WeatherState.Weathered => "weathered_copper_grate",
        WeatherState.Oxidized => "oxidized_copper_grate",
        _ => "copper_grate",
    };

    //GetNext the next oxidation state with copied properties, maps to vanilla getNext
    public Optional<BlockState> GetNext(BlockState state) => WeatheringCopper.NextState(state);

    //GetChanceModifier oxidation chance multiplier for the current stage, maps to vanilla getChanceModifier
    public float GetChanceModifier() => WeatheringCopper.ChanceModifierFor(_weatherState);
}
