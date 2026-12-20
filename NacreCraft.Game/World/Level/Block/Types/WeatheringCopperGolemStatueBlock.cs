using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using WeatherState = NacreCraft.Game.World.Level.Block.WeatheringCopperCollection.WeatherState;

namespace NacreCraft.Game.World.Level.Block;

//WeatheringCopperGolemStatueBlock copper golem statue that oxidizes over time, maps to vanilla net.minecraft.world.level.block.WeatheringCopperGolemStatueBlock
//Inherits the pose, waterlogging, comparator output and rotation behavior from CopperGolemStatueBlock
public class WeatheringCopperGolemStatueBlock : CopperGolemStatueBlock, WeatheringCopper
{
    //CODEC block definition codec, maps to vanilla WeatheringCopperGolemStatueBlock.CODEC
    //Fields follow vanilla order: weathering_state then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<WeatheringCopperGolemStatueBlock, WeatherState, BlockPropertiesUnit>(
            BlockCodecs.WeatherStateCodec.FieldOf("weathering_state")
                .ForGetter<WeatheringCopperGolemStatueBlock, WeatherState>(block => block.GetAge()),
            BlockCodecs.PropertiesField<WeatheringCopperGolemStatueBlock>(),
            (weatherState, _) => new WeatheringCopperGolemStatueBlock(CanonicalName(weatherState), weatherState)));

    private readonly WeatherState _weatherState;

    public WeatheringCopperGolemStatueBlock(string name) : base(name)
        => _weatherState = WeatheringCopper.StateFromName(name);

    public WeatheringCopperGolemStatueBlock(string name, WeatherState weatherState) : base(name, weatherState)
        => _weatherState = weatherState;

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

    //UseOn with an axe removes an unaffected statue as a copper golem; honeycomb is passed through; other items cycle the pose
    //NC does not yet have the CopperGolem entity or statue block entity types, so the statue-removal branch falls through as vanilla does when creation returns null
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
        Direction face, InteractionHand hand)
        => HandleUse(level, state, pos, player, player.GetItemInHand(hand));

    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
        Direction face)
        => HandleUse(level, state, pos, player, player.MainHandItem);

    private bool HandleUse(ServerLevel level, BlockState state, BlockPos pos, ServerPlayer player, ItemStack itemStack)
    {
        if (IsAxe(itemStack))
        {
            //Vanilla requires an unaffected statue with a statue block entity and a successfully created CopperGolem
            if (GetAge() == WeatherState.Unaffected) return false;
            return false;
        }
        if (IsHoneycomb(itemStack)) return false;
        UpdatePose(level, state, pos, player);
        return true;
    }

    //GetAge the configured oxidation stage, maps to vanilla getAge
    public WeatherState GetAge() => _weatherState;

    //CanonicalName recovers the vanilla registry path implied by the oxidation stage for decode
    private static string CanonicalName(WeatherState state) => state switch
    {
        WeatherState.Exposed => "exposed_copper_golem_statue",
        WeatherState.Weathered => "weathered_copper_golem_statue",
        WeatherState.Oxidized => "oxidized_copper_golem_statue",
        _ => "copper_golem_statue",
    };

    //GetNext the next oxidation state with copied properties, maps to vanilla getNext
    public Optional<BlockState> GetNext(BlockState state) => WeatheringCopper.NextState(state);

    //GetChanceModifier oxidation chance multiplier for the current stage, maps to vanilla getChanceModifier
    public float GetChanceModifier() => WeatheringCopper.ChanceModifierFor(_weatherState);
}
