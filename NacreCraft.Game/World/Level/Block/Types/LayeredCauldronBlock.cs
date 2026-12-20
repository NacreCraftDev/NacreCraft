using NacreCraft.Codec;
using NacreCraft.Game.Core.Cauldron;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//LayeredCauldronBlock water or powder snow cauldron with a 1-3 fill level, maps to vanilla net.minecraft.world.level.block.LayeredCauldronBlock
public class LayeredCauldronBlock : AbstractCauldronBlock
{
    public const int MinFillLevel = 1;
    public const int MaxFillLevel = 3;

    //LEVEL cauldron fill level property 1-3, maps to vanilla LayeredCauldronBlock.LEVEL
    public static readonly IntegerProperty LEVEL = BlockStateProperties.LevelCauldron;

    private readonly CauldronInteraction.Dispatcher _interactionMap;
    private readonly Precipitation _precipitationType;

    //CODEC block type codec carrying precipitation and interaction table, maps to vanilla LayeredCauldronBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of3<LayeredCauldronBlock, Precipitation, CauldronInteraction.Dispatcher, BlockPropertiesUnit>(
            BlockCodecs.PrecipitationCodec.FieldOf("precipitation")
                .ForGetter<LayeredCauldronBlock, Precipitation>(b => b._precipitationType),
            CauldronInteractions.CODEC.FieldOf("interactions")
                .ForGetter<LayeredCauldronBlock, CauldronInteraction.Dispatcher>(b => b._interactionMap),
            BlockCodecs.PropertiesField<LayeredCauldronBlock>(),
            (precipitation, interactions, _) =>
                new LayeredCauldronBlock("layered_cauldron", precipitation, interactions)));

    public LayeredCauldronBlock(string name) : this(name, CauldronInteractions.WATER)
    {
    }

    public LayeredCauldronBlock(string name, CauldronInteraction.Dispatcher interactionMap)
        : this(name, DerivePrecipitation(name, interactionMap), interactionMap)
    {
    }

    public LayeredCauldronBlock(string name, Precipitation precipitationType,
        CauldronInteraction.Dispatcher interactionMap) : base(name)
    {
        _precipitationType = precipitationType;
        _interactionMap = interactionMap;
    }

    //DerivePrecipitation water cauldron uses rain and powder snow cauldron uses snow, matching vanilla registrations
    private static Precipitation DerivePrecipitation(string name, CauldronInteraction.Dispatcher interactionMap)
        => name == "powder_snow_cauldron" || ReferenceEquals(interactionMap, CauldronInteractions.POWDER_SNOW)
            ? Precipitation.Snow
            : Precipitation.Rain;

    public override CauldronInteraction.Dispatcher InteractionMap() => _interactionMap;

    //IsFull whether the cauldron reached the maximum fill level, maps to vanilla isFull
    public override bool IsFull(BlockState state) => state.GetValue(LEVEL) == MaxFillLevel;

    //CanReceiveStalactiteDrip only a water cauldron accepts water drips, powder snow cauldrons reject them, maps to vanilla canReceiveStalactiteDrip
    public override bool CanReceiveStalactiteDrip(Fluid fluid)
        => fluid.IsSame(Fluids.Water) && ReferenceEquals(_interactionMap, CauldronInteractions.WATER);

    //ReceiveStalactiteDrip raises the fill level by one up to the maximum, maps to vanilla receiveStalactiteDrip
    public override void ReceiveStalactiteDrip(BlockState state, ServerLevel level, BlockPos pos, Fluid fluid)
    {
        if (IsFull(state)) return;
        var newState = state.SetValue(LEVEL, state.GetValue(LEVEL) + 1);
        level.SetBlock(pos, newState, BlockUpdateFlags.All);
        level.GameEvent(null, GameEvent.BlockChange, new Vec3(pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5),
            GameEvent.Context.Of(newState));
        level.LevelEvent(LevelEvent.SoundDripWaterIntoCauldron, pos, 0);
    }

    //LowerFillLevel decrements the fill level by one and turns an emptied cauldron into the empty block, maps to vanilla lowerFillLevel
    public static void LowerFillLevel(BlockState state, ServerLevel level, BlockPos pos)
    {
        var newLevel = state.GetValue(LEVEL) - 1;
        var newState = newLevel == 0 ? Blocks.Cauldron.DefaultBlockState : state.SetValue(LEVEL, newLevel);
        level.SetBlock(pos, newState);
        level.GameEvent(null, GameEvent.BlockChange, pos);
    }
}

