using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//PiglinWallSkullBlock a piglin wall head with a wider outline than the other wall skulls, maps to vanilla net.minecraft.world.level.block.PiglinWallSkullBlock
public class PiglinWallSkullBlock : WallSkullBlock
{
    //PiglinWallShapes wider piglin outline for each horizontal facing, maps to vanilla SHAPES
    private static readonly Dictionary<Direction, VoxelShape> PiglinWallShapes =
        Shapes.RotateHorizontal(RegBlock.BoxZ(10.0, 8.0, 8.0, 16.0));

    public PiglinWallSkullBlock(string name) : base(name, SkullBlock.Types.piglin) { }

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => PiglinWallShapes[state.GetValue(FacingProperty).ToPrimitive()];
}
