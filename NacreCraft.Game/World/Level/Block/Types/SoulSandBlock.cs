using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//SoulSandBlock soul sand block, maps to vanilla net.minecraft.world.level.block.SoulSandBlock
//The collision shape is slightly shorter than the visual block, slowing entities that walk across it
public class SoulSandBlock : BlockBehaviour
{
    //Shape collision shape, two pixels shorter than a full block, maps to vanilla SHAPE
    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(16.0, 0.0, 14.0);

    private readonly string _name;

    public SoulSandBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //DestroySpeed soul sand hardness 0.5, maps to vanilla strength(0.5f)
    public override float DestroySpeed => 0.5f;

    //GetCollisionShape the shortened collision shape, maps to vanilla getCollisionShape
    public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context) => Shape;

    //GetBlockSupportShape attachments see a full block, maps to vanilla getBlockSupportShape
    public override VoxelShape GetBlockSupportShape(BlockState state, BlockGetter level, BlockPos pos)
        => Shapes.Block();

    //GetVisualShape renders as a full block, maps to vanilla getVisualShape
    public override VoxelShape GetVisualShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context) => Shapes.Block();

    //IsPathfindable soul sand is never pathfindable, maps to vanilla isPathfindable
    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    //GetShadeBrightness soul sand is dimly shaded, maps to vanilla getShadeBrightness
    public override float GetShadeBrightness(BlockState state, BlockGetter level, BlockPos pos) => 0.2f;

    //SpeedFactor soul sand reduces walking speed, maps to vanilla speedFactor(0.4f)
    public virtual float SpeedFactor => 0.4f;
}
