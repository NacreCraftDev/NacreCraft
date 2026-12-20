using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//MudBlock mud, maps to vanilla net.minecraft.world.level.block.MudBlock
//Fourteen pixels tall for collision and walking, but full-block for support and visual occlusion; pathfinding treats it as blocked
public class MudBlock : BlockBehaviour
{
    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(16.0, 0.0, 14.0);

    private readonly string _name;

    public MudBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context) => Shape;

    public override VoxelShape GetBlockSupportShape(BlockState state, BlockGetter level, BlockPos pos)
        => Shapes.Block();

    public override VoxelShape GetVisualShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context) => Shapes.Block();

    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;
}
