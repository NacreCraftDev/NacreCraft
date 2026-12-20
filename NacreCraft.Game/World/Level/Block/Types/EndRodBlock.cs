using NacreCraft.Game.World.Particle;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//EndRodBlock end rod, maps to vanilla net.minecraft.world.level.block.EndRodBlock
//A directional four-pixel rod emitting light 14; placing against the same block continues the rod instead of doubling back
public class EndRodBlock : RodBlock
{
    //FacingProperty rod axis direction, maps to vanilla RodBlock.FACING
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.FacingProperty;

    //RodShapes four-pixel rod shape by axis, maps to vanilla RodBlock.SHAPES
    private static readonly Dictionary<Direction.Axis, VoxelShape> RodShapes =
        Shapes.RotateAllAxis(RegBlock.Cube(4.0, 4.0, 16.0));

    public EndRodBlock(string name) : base(name) { }

    //Properties states follow facing in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
    };

    //Default state points up, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(FacingProperty, StateDirection.up);

    //DestroySpeed end rod breaks instantly, maps to vanilla instabreak
    public override float DestroySpeed => 0.0f;

    //LightEmission end rods emit light level 14, maps to vanilla lightLevel
    public override int LightEmission => 14;

    //GetShape rod shape chosen by the facing axis, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context)
        => RodShapes[state.GetValue(FacingProperty).ToPrimitive().AxisValue];

    //GetStateForPlacement continues an existing rod facing the clicked face, otherwise faces the clicked face, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        var neighbourState = level.GetBlockState(pos.Offset(face.Opposite));
        if (neighbourState is { } neighbour && ReferenceEquals(neighbour.Owner, this)
            && neighbour.GetValue(FacingProperty).ToPrimitive() == face)
            return DefaultBlockState.SetValue(FacingProperty, face.Opposite.ToState());
        return DefaultBlockState.SetValue(FacingProperty, face.ToState());
    }

    //IsPathfindable rods are never pathfindable, maps to vanilla isPathfindable
    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    //AnimateTick emits end rod sparkles in front of the rod, maps to vanilla animateTick
    public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (random.NextInt(5) != 0) return;
        if (ParticleTypes.Find(Identifier.WithDefaultNamespace("end_rod")) is not SimpleParticleType particle) return;
        var direction = state.GetValue(FacingProperty).ToPrimitive();
        var x = pos.X + 0.55 - random.NextFloat() * 0.1f;
        var y = pos.Y + 0.55 - random.NextFloat() * 0.1f;
        var z = pos.Z + 0.55 - random.NextFloat() * 0.1f;
        var radius = 0.4f - (random.NextFloat() + random.NextFloat()) * 0.4f;
        var position = new Vec3(x + direction.StepX * radius, y + direction.StepY * radius,
            z + direction.StepZ * radius);
        var velocity = new Vec3(random.NextGaussian() * 0.005, random.NextGaussian() * 0.005,
            random.NextGaussian() * 0.005);
        level.SendParticles(particle.Options, position, velocity, 1.0f, 1);
    }

    //Rotate turns the facing with the structure rotation, maps to vanilla RodBlock.rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla RodBlock.mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => state.SetValue(FacingProperty,
            StructureTransforms.MirrorDirection(mirror, state.GetValue(FacingProperty).ToPrimitive()).ToState());
}
