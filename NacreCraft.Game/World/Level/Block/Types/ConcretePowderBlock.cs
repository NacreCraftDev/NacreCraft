using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//ConcretePowderBlock concrete powder, maps to vanilla net.minecraft.world.level.block.ConcretePowderBlock
//A falling block that solidifies into its concrete block on placement, neighbor contact with water or landing
public class ConcretePowderBlock : FallingBlock
{
    private readonly string _concretePath;
    private readonly RegBlock? _concrete;

    //BlockRefCodec resolves blocks by registry key, maps to BuiltInRegistries.BLOCK.byNameCodec
    private static readonly Codec<RegBlock> BlockRefCodec = BlockCodecs.BlockKeyCodec.ComapFlatMap(
        key => BuiltInRegistries.BLOCK.GetValue(key) is { } block
            ? DataResult<RegBlock>.Success(block)
            : DataResult<RegBlock>.Error(() => $"Unknown block: {key.Identifier}"),
        block => BuiltInRegistries.BLOCK.GetResourceKey(block)
            ?? ResourceKey<RegBlock>.Create(Registries.BLOCK, block.Id));

    //CODEC block type codec carrying the concrete block it solidifies into, maps to vanilla ConcretePowderBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<ConcretePowderBlock, RegBlock, BlockPropertiesUnit>(
            BlockRefCodec.FieldOf("concrete").ForGetter<ConcretePowderBlock, RegBlock>(b => b.ConcreteBlock),
            BlockCodecs.PropertiesField<ConcretePowderBlock>(),
            (concrete, _) => new ConcretePowderBlock("concrete_powder", concrete)));

    public ConcretePowderBlock(string name) : base(name)
        => _concretePath = name.Replace("_concrete_powder", "_concrete", StringComparison.Ordinal);

    public ConcretePowderBlock(string name, string concretePath) : base(name) => _concretePath = concretePath;

    public ConcretePowderBlock(string name, RegBlock concrete) : base(name)
    {
        _concrete = concrete;
        _concretePath = concrete.Id.Path;
    }

    //ConcreteBlock the concrete block this powder solidifies into
    public RegBlock ConcreteBlock => _concrete ?? Blocks.GetBlock(_concretePath);

    //ConcreteState default state of the concrete block
    private BlockState ConcreteState => ConcreteBlock.DefaultBlockState;

    //DestroySpeed concrete powder hardness 0.5, maps to vanilla strength(0.5f)
    public override float DestroySpeed => 0.5f;

    //OnLand solidifies on landing when the landing cell touches water, maps to vanilla onLand
    public override void OnLand(ServerLevel level, BlockPos pos, BlockState state, BlockState replacedBlock,
        FallingBlockEntity entity)
    {
        if (ShouldSolidify(level, pos, replacedBlock))
            level.SetBlock(pos, ConcreteState, 3);
    }

    //GetStateForPlacement solidifies immediately when placed in or next to water, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        var replacedBlock = GetState(level, pos);
        if (ShouldSolidify(level, pos, replacedBlock)) return ConcreteState;
        return base.GetStateForPlacement(level, pos, face, horizontalFacing);
    }

    //ShouldSolidify whether the cell is water or touches water on a non-sturdy face, maps to vanilla shouldSolidify
    private static bool ShouldSolidify(ServerLevel level, BlockPos pos, BlockState replacedBlock)
        => CanSolidify(replacedBlock) || TouchesLiquid(level, pos);

    //TouchesLiquid checks the six neighbors for water flowing into the cell, maps to vanilla touchesLiquid
    private static bool TouchesLiquid(ServerLevel level, BlockPos pos)
    {
        var testPos = pos;
        foreach (var direction in Direction.Values)
        {
            var blockState = GetState(level, testPos);
            if (direction == Direction.Down && !CanSolidify(blockState)) continue;
            testPos = pos.Offset(direction);
            blockState = GetState(level, testPos);
            if (!CanSolidify(blockState) || IsSturdyFace(level, pos, blockState, direction.Opposite)) continue;
            return true;
        }
        return false;
    }

    //CanSolidify whether the state holds water, maps to vanilla canSolidify
    private static bool CanSolidify(BlockState state) => state.FluidState.IsWater;

    //GetState reads a block state, falling back to air for unloaded cells
    private static BlockState GetState(ServerLevel level, BlockPos pos)
        => level.GetBlockState(pos) ?? Blocks.AIR.DefaultBlockState;

    //IsSturdyFace whether the neighbor state has a sturdy face toward the direction, maps to vanilla isFaceSturdy
    private static bool IsSturdyFace(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => state.Owner is BlockBehaviour behaviour && behaviour.IsFaceSturdy(level, pos, state, direction);

    //UpdateShape solidifies when water reaches the powder, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (TouchesLiquid(level, pos)) return ConcreteState;
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetDustColor concrete powder uses its map color, maps to vanilla getDustColor
    public override int GetDustColor(BlockState state, BlockGetter level, BlockPos pos)
        => ColoredFallingBlock.DustColorForBlockName(Name);
}
