using NacreCraft.Codec;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//CoralBlock live coral block, maps to vanilla net.minecraft.world.level.block.CoralBlock
//Without water on any side it schedules a conversion to its dead coral block
public class CoralBlock : BlockBehaviour
{
    //DeadCheckDelayMin/Max scheduled conversion delay range, maps to vanilla 60 + random(40)
    private const int DeadCheckDelayMin = 60;
    private const int DeadCheckDelayRange = 40;

    //BlockRefCodec resolves blocks by registry key, maps to BuiltInRegistries.BLOCK.byNameCodec
    private static readonly Codec<RegBlock> BlockRefCodec = BlockCodecs.BlockKeyCodec.ComapFlatMap(
        key => BuiltInRegistries.BLOCK.GetValue(key) is { } block
            ? DataResult<RegBlock>.Success(block)
            : DataResult<RegBlock>.Error(() => $"Unknown block: {key.Identifier}"),
        block => BuiltInRegistries.BLOCK.GetResourceKey(block)
            ?? ResourceKey<RegBlock>.Create(Registries.BLOCK, block.Id));

    //CODEC block type codec carrying the dead coral block, maps to vanilla CoralBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<CoralBlock, RegBlock, BlockPropertiesUnit>(
            BlockRefCodec.FieldOf("dead").ForGetter<CoralBlock, RegBlock>(b => b.DeadBlock),
            BlockCodecs.PropertiesField<CoralBlock>(),
            (dead, _) => new CoralBlock("coral", dead)));

    private readonly string _name;
    private readonly string _deadBlockPath;
    private readonly NacreCraft.Registry.Block? _deadBlock;

    public CoralBlock(string name) : this(name, "dead_" + name) { }

    public CoralBlock(string name, string deadBlockPath)
    {
        _name = name;
        _deadBlockPath = deadBlockPath;
    }

    public CoralBlock(string name, NacreCraft.Registry.Block deadBlock)
    {
        _name = name;
        _deadBlock = deadBlock;
        _deadBlockPath = deadBlock.Id.Path;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //DeadBlock the dead coral block state this coral converts to
    public NacreCraft.Registry.Block DeadBlock => _deadBlock ?? Blocks.GetBlock(_deadBlockPath);

    //DestroySpeed live coral block hardness 1.5, maps to vanilla strength(1.5f, 6.0f)
    public override float DestroySpeed => 1.5f;

    //RequiresCorrectToolForDrops live coral blocks need a pickaxe to drop, maps to vanilla requiresCorrectToolForDrops
    public override bool RequiresCorrectToolForDrops => true;

    //Tick turns the coral block dead when no water is adjacent, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!ScanForWater(level, pos)) level.SetBlock(pos, DeadBlock.DefaultBlockState, 2);
    }

    //UpdateShape schedules the death check when no water is nearby, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (!ScanForWater(level, pos))
            level.ScheduleTick(pos, this, DeadCheckDelayMin + level.Random.NextInt(DeadCheckDelayRange));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //ScanForWater whether any of the six neighbors holds water, maps to vanilla scanForWater
    protected static bool ScanForWater(ServerLevel level, BlockPos blockPos)
    {
        foreach (var direction in Direction.Values)
        {
            if (level.GetFluidState(blockPos.Offset(direction)).IsWater) return true;
        }
        return false;
    }

    //ScanForWater BlockGetter overload, maps to vanilla scanForWater(BlockGetter, BlockPos)
    protected static bool ScanForWater(BlockGetter level, BlockPos blockPos)
    {
        foreach (var direction in Direction.Values)
        {
            var neighbourPos = blockPos.Offset(direction);
            if (level.GetBlockState(neighbourPos.X, neighbourPos.Y, neighbourPos.Z).FluidState.IsWater) return true;
        }
        return false;
    }

    //GetStateForPlacement schedules the death check when placed dry, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        if (!ScanForWater(level, pos))
            level.ScheduleTick(pos, this, DeadCheckDelayMin + level.Random.NextInt(DeadCheckDelayRange));
        return DefaultBlockState;
    }
}
