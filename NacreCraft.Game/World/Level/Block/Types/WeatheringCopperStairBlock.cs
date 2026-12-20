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
    private readonly WeatherState _weatherState;

    public WeatheringCopperStairBlock(string name) : base(name)
        => _weatherState = WeatheringCopper.StateFromName(name);

    public WeatheringCopperStairBlock(string name, WeatherState weatherState) : base(name)
        => _weatherState = weatherState;

    public WeatheringCopperStairBlock(string name, BlockState baseState) : base(name, baseState)
        => _weatherState = WeatheringCopper.StateFromName(name);

    public WeatheringCopperStairBlock(string name, WeatherState weatherState, BlockState baseState)
        : base(name, baseState)
        => _weatherState = weatherState;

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

    //GetNext the next oxidation state with copied properties, maps to vanilla getNext
    public Optional<BlockState> GetNext(BlockState state) => WeatheringCopper.NextState(state);

    //GetChanceModifier oxidation chance multiplier for the current stage, maps to vanilla getChanceModifier
    public float GetChanceModifier() => WeatheringCopper.ChanceModifierFor(_weatherState);
}
