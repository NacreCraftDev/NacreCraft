using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//BaseCoralPlantBlock dead coral plant, maps to vanilla net.minecraft.world.level.block.BaseCoralPlantBlock
//Waterloggable coral plant that no longer converts; the taller fifteen pixel shape distinguishes it from the live CoralPlantBlock
public class BaseCoralPlantBlock : BaseCoralPlantTypeBlock
{
    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(12.0, 0.0, 15.0);

    public BaseCoralPlantBlock(string name) : base(name) { }

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => Shape;
}
