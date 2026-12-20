using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//RodBlock base of rods such as end rods and lightning rods, maps to vanilla net.minecraft.world.level.block.RodBlock
//A four-pixel rod that runs along the axis of its six-way facing property; rotation and mirroring follow the facing
public class RodBlock : DirectionalBlock
{
    //RodShapes the four-pixel rod along each axis, maps to vanilla SHAPES
    private static readonly Dictionary<Direction.Axis, VoxelShape> RodShapes =
        Shapes.RotateAllAxis(NacreCraft.Registry.Block.Cube(4.0, 4.0, 16.0));

    public RodBlock(string name) : base(name) { }

    //GetShape picks the shape along the axis of the facing property, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => RodShapes[state.GetValue(FacingProperty).ToPrimitive().AxisValue];

    //Rotate turns the facing with the structure rotation; vertical directions stay unchanged, maps to vanilla rotate
    public override BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public override BlockState Mirror(BlockState state, StructureMirror mirror)
        => state.SetValue(FacingProperty,
            StructureTransforms.MirrorDirection(mirror, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //IsPathfindable rods are never passable, maps to vanilla isPathfindable
    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;
}
