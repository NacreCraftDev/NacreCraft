using NacreCraft.Codec;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using ChestType = NacreCraft.Registry.Enums.ChestType;
using WeatherState = NacreCraft.Game.World.Level.Block.WeatheringCopperCollection.WeatherState;

namespace NacreCraft.Game.World.Level.Block;

//WeatheringCopperChestBlock copper chest that oxidizes over time, maps to vanilla net.minecraft.world.level.block.WeatheringCopperChestBlock
//Inherits the chest pairing, waterlogging, container menu and least-oxidized placement rules from CopperChestBlock
//Oxidation keeps the chest block entity (and its contents) in place, matching vanilla shouldChangedStateKeepBlockEntity
public class WeatheringCopperChestBlock : CopperChestBlock, WeatheringCopper
{
    //CODEC block definition codec, maps to vanilla WeatheringCopperChestBlock.CODEC
    //Fields follow vanilla order: weathering_state, open_sound, close_sound then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of4<WeatheringCopperChestBlock, WeatherState, SoundEvent, SoundEvent, BlockPropertiesUnit>(
            BlockCodecs.WeatherStateCodec.FieldOf("weathering_state")
                .ForGetter<WeatheringCopperChestBlock, WeatherState>(block => block.GetAge()),
            BlockCodecs.SoundEventCodec.FieldOf("open_sound")
                .ForGetter<WeatheringCopperChestBlock, SoundEvent>(block => block.GetOpenChestSound()),
            BlockCodecs.SoundEventCodec.FieldOf("close_sound")
                .ForGetter<WeatheringCopperChestBlock, SoundEvent>(block => block.GetCloseChestSound()),
            BlockCodecs.PropertiesField<WeatheringCopperChestBlock>(),
            (weatherState, openSound, closeSound, _) =>
                new WeatheringCopperChestBlock(CanonicalName(weatherState), weatherState, openSound, closeSound)));

    public WeatheringCopperChestBlock(string name) : base(name) { }

    public WeatheringCopperChestBlock(string name, WeatherState weatherState) : base(name, weatherState) { }

    public WeatheringCopperChestBlock(string name, WeatherState weatherState, SoundEvent openSound, SoundEvent closeSound)
        : base(name, weatherState, openSound, closeSound) { }

    //Weathering chests are never waxed, maps to vanilla isWaxed
    public override bool IsWaxed() => false;

    //RandomTicks participates in random ticks, maps to vanilla isRandomlyTicking
    public override bool RandomTicks => true;

    //IsRandomlyTicking only blocks with a next oxidation stage keep ticking, maps to vanilla isRandomlyTicking
    public bool IsRandomlyTicking(BlockState state) => WeatheringCopper.GetNext(state.Owner).IsPresent;

    //ChangeOverTime advances oxidation and keeps the chest block entity so contents are not dropped; vanilla skips the
    //side effects for chest state changes through shouldChangedStateKeepBlockEntity
    void ChangeOverTimeBlock<WeatherState>.ChangeOverTime(BlockState state, ServerLevel level, BlockPos pos,
        RandomSource random)
    {
        const float eachBlockOncePerDayChance = 0.05688889f;
        if (random.NextFloat() >= eachBlockOncePerDayChance) return;
        var next = ((ChangeOverTimeBlock<WeatherState>)this).GetNextState(state, level, pos, random);
        if (next.IsPresent)
            level.SetBlock(pos, next.Get(),
                BlockUpdateFlags.Neighbours | BlockUpdateFlags.Clients | BlockUpdateFlags.SkipBlockEntitySideEffects);
    }

    //RandomTick advances oxidation when the right half is not blocking it, the chest block entity is present and no viewer has it open, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!IsRandomlyTicking(state)) return;
        if (state.GetValue(TypeProperty) == ChestType.right) return;
        if (level.GetBlockEntity<ChestBlockEntity>(pos) is not { } chest || chest.OpenCount > 0) return;
        ((ChangeOverTimeBlock<WeatherState>)this).ChangeOverTime(state, level, pos, random);
    }

    //GetAge the configured oxidation stage, maps to vanilla getAge
    public WeatherState GetAge() => GetState();

    //CanonicalName recovers the vanilla registry path implied by the oxidation stage for decode
    private static string CanonicalName(WeatherState state) => state switch
    {
        WeatherState.Exposed => "exposed_copper_chest",
        WeatherState.Weathered => "weathered_copper_chest",
        WeatherState.Oxidized => "oxidized_copper_chest",
        _ => "copper_chest",
    };

    //GetNext the next oxidation state with copied properties, maps to vanilla getNext
    public Optional<BlockState> GetNext(BlockState state) => WeatheringCopper.NextState(state);

    //GetChanceModifier oxidation chance multiplier for the current stage, maps to vanilla getChanceModifier
    public float GetChanceModifier() => WeatheringCopper.ChanceModifierFor(GetAge());
}
