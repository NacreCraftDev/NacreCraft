using NacreCraft.Codec;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//CoralWallFanBlock live coral wall fan, maps to vanilla net.minecraft.world.level.block.CoralWallFanBlock
//A waterloggable fan attached to a sturdy side face that dies into its dead wall fan variant keeping its facing
public class CoralWallFanBlock : BaseCoralWallFanBlock
{
    //BlockRefCodec resolves blocks by registry key, maps to BuiltInRegistries.BLOCK.byNameCodec
    private static readonly Codec<RegBlock> BlockRefCodec = BlockCodecs.BlockKeyCodec.ComapFlatMap(
        key => BuiltInRegistries.BLOCK.GetValue(key) is { } block
            ? DataResult<RegBlock>.Success(block)
            : DataResult<RegBlock>.Error(() => $"Unknown block: {key.Identifier}"),
        block => BuiltInRegistries.BLOCK.GetResourceKey(block)
            ?? ResourceKey<RegBlock>.Create(Registries.BLOCK, block.Id));

    //CODEC block type codec carrying the dead coral wall fan block, maps to vanilla CoralWallFanBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<CoralWallFanBlock, RegBlock, BlockPropertiesUnit>(
            BlockRefCodec.FieldOf("dead").ForGetter<CoralWallFanBlock, RegBlock>(b => b.DeadBlock),
            BlockCodecs.PropertiesField<CoralWallFanBlock>(),
            (dead, _) => new CoralWallFanBlock("coral_wall_fan", dead)));

    private readonly string _deadBlockPath;
    private readonly NacreCraft.Registry.Block? _deadBlock;

    public CoralWallFanBlock(string name) : this(name, "dead_" + name) { }

    public CoralWallFanBlock(string name, string deadBlockPath) : base(name) => _deadBlockPath = deadBlockPath;

    public CoralWallFanBlock(string name, NacreCraft.Registry.Block deadBlock) : base(name)
    {
        _deadBlock = deadBlock;
        _deadBlockPath = deadBlock.Id.Path;
    }

    //DeadBlock the dead wall fan this fan converts to
    public NacreCraft.Registry.Block DeadBlock => _deadBlock ?? Blocks.GetBlock(_deadBlockPath);

    //DeadState dead conversion state with waterlogging cleared and facing preserved
    private BlockState DeadState(BlockState source)
    {
        var dead = DeadBlock.DefaultBlockState;
        if (dead.HasProperty(Waterlogged)) dead = dead.SetValue(Waterlogged, false);
        if (dead.HasProperty(FacingProperty) && source.HasProperty(FacingProperty))
            dead = dead.SetValue(FacingProperty, source.GetValue(FacingProperty));
        return dead;
    }

    //OnPlace schedules the death check, maps to vanilla onPlace
    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
    {
        TryScheduleDieTick(state, level, pos, level.Random);
        base.OnPlace(level, pos, state, oldState, movedByPiston);
    }

    //Tick converts the fan to dead coral keeping its facing when no water is nearby, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!ScanForWater(state, level, pos)) level.SetBlock(pos, DeadState(state), 2);
    }

    //UpdateShape checks support, reschedules water and death, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour.Opposite == state.GetValue(FacingProperty).ToPrimitive()
            && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        if (state.GetValue(Waterlogged))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        TryScheduleDieTick(state, level, pos, level.Random);
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }
}
