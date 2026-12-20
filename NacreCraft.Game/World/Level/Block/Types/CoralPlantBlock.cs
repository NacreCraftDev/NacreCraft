using NacreCraft.Codec;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//CoralPlantBlock live coral plant, maps to vanilla net.minecraft.world.level.block.CoralPlantBlock
//A waterloggable coral plant that dies into its dead coral variant when no water is adjacent
public class CoralPlantBlock : BaseCoralPlantTypeBlock
{
    //Shape taller central column, maps to vanilla SHAPE
    private static readonly VoxelShape Shape = RegBlock.Column(12.0, 0.0, 15.0);

    //BlockRefCodec resolves blocks by registry key, maps to BuiltInRegistries.BLOCK.byNameCodec
    private static readonly Codec<RegBlock> BlockRefCodec = BlockCodecs.BlockKeyCodec.ComapFlatMap(
        key => BuiltInRegistries.BLOCK.GetValue(key) is { } block
            ? DataResult<RegBlock>.Success(block)
            : DataResult<RegBlock>.Error(() => $"Unknown block: {key.Identifier}"),
        block => BuiltInRegistries.BLOCK.GetResourceKey(block)
            ?? ResourceKey<RegBlock>.Create(Registries.BLOCK, block.Id));

    //CODEC block type codec carrying the dead coral plant block, maps to vanilla CoralPlantBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<CoralPlantBlock, RegBlock, BlockPropertiesUnit>(
            BlockRefCodec.FieldOf("dead").ForGetter<CoralPlantBlock, RegBlock>(b => b.DeadBlock),
            BlockCodecs.PropertiesField<CoralPlantBlock>(),
            (dead, _) => new CoralPlantBlock("coral_plant", dead)));

    private readonly string _deadBlockPath;
    private readonly NacreCraft.Registry.Block? _deadBlock;

    public CoralPlantBlock(string name) : this(name, "dead_" + name) { }

    public CoralPlantBlock(string name, string deadBlockPath) : base(name) => _deadBlockPath = deadBlockPath;

    public CoralPlantBlock(string name, NacreCraft.Registry.Block deadBlock) : base(name)
    {
        _deadBlock = deadBlock;
        _deadBlockPath = deadBlock.Id.Path;
    }

    //DeadBlock the dead coral plant this plant converts to
    public NacreCraft.Registry.Block DeadBlock => _deadBlock ?? Blocks.GetBlock(_deadBlockPath);

    //DeadState dead conversion state with waterlogging cleared, maps to vanilla tick's state write
    private BlockState DeadState()
    {
        var dead = DeadBlock.DefaultBlockState;
        if (dead.HasProperty(Waterlogged)) dead = dead.SetValue(Waterlogged, false);
        return dead;
    }

    //OnPlace schedules the death check, maps to vanilla onPlace
    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
    {
        TryScheduleDieTick(state, level, pos, level.Random);
        base.OnPlace(level, pos, state, oldState, movedByPiston);
    }

    //Tick converts the plant to dead coral when no water is nearby, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!ScanForWater(state, level, pos)) level.SetBlock(pos, DeadState(), 2);
    }

    //UpdateShape checks support, reschedules death and water, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour == Direction.Down && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        TryScheduleDieTick(state, level, pos, level.Random);
        if (state.GetValue(Waterlogged))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetShape taller central column, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context) => Shape;
}
