using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//BaseCoralFanBlock dead coral fan, maps to vanilla net.minecraft.world.level.block.BaseCoralFanBlock
//Waterloggable fan floor variant that no longer converts; uses the low four pixel fan shape
public class BaseCoralFanBlock : BaseCoralPlantTypeBlock
{
    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(12.0, 0.0, 4.0);

    public BaseCoralFanBlock(string name) : base(name) { }

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => Shape;
}
