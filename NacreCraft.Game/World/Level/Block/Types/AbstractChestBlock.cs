using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//AbstractChestBlock block type, maps to vanilla net.minecraft.world.level.block.AbstractChestBlock
//Base class of chest-like blocks; NC has no generic block entity type parameter, so the associated entity type is stored as a plain field
//The double-chest pairing contract delegates to NC's DoubleBlockCombiner
public class AbstractChestBlock : BaseEntityBlock
{
    private readonly string _name;

    //BlockEntityType the block entity type of this chest, maps to the vanilla blockEntityType supplier
    protected readonly BlockEntityType? BlockEntityType;

    public AbstractChestBlock(string name) : base(name) => _name = name;

    public AbstractChestBlock(string name, BlockEntityType? blockEntityType) : base(name)
    {
        _name = name;
        BlockEntityType = blockEntityType;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance chest-like blocks resist blasts at 2.5, maps to the chest blast resistance
    public override float ExplosionResistance => 2.5f;

    //NewBlockEntity chests create their block entity from the associated type; the base has none so it returns null
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => null;

    //Combine resolves the single or double chest block entities around pos, maps to vanilla AbstractChestBlock.combine
    public virtual DoubleBlockCombiner.NeighborCombineResult<ChestBlockEntity> Combine(BlockState state,
        ServerLevel level, BlockPos pos, bool blocked)
        => DoubleBlockCombiner.CombineWithNeighbour<ChestBlockEntity>(
            BlockEntityType ?? BlockEntityTypes.CHEST,
            s => s.GetValue(BlockStateProperties.ChestTypeProperty) switch
            {
                NacreCraft.Registry.Enums.ChestType.left => DoubleBlockCombiner.BlockType.First,
                NacreCraft.Registry.Enums.ChestType.right => DoubleBlockCombiner.BlockType.Second,
                _ => DoubleBlockCombiner.BlockType.Single,
            },
            s => s.GetValue(BlockStateProperties.ChestTypeProperty) == NacreCraft.Registry.Enums.ChestType.left
                ? s.GetValue(BlockStateProperties.HorizontalFacing).ToPrimitive().ClockWise
                : s.GetValue(BlockStateProperties.HorizontalFacing).ToPrimitive().CounterClockWise,
            BlockStateProperties.HorizontalFacing,
            state, level, pos, (_, _) => blocked);
}
