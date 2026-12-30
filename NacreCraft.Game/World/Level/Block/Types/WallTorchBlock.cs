using NacreCraft.Codec;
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

//WallTorchBlock wall torch, maps to vanilla net.minecraft.world.level.block.WallTorchBlock
//A torch mounted on a sturdy side face, facing away from its support; shares light, shape size and particles with TorchBlock
public class WallTorchBlock : TorchBlock
{
    //CODEC block definition codec, maps to vanilla WallTorchBlock.CODEC
    //Fields follow vanilla order: particle_options then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<WallTorchBlock, SimpleParticleType, BlockPropertiesUnit>(
            BlockCodecs.SimpleParticleTypeCodec.FieldOf("particle_options")
                .ForGetter<WallTorchBlock, SimpleParticleType>(block => block.GetFlameParticle()),
            BlockCodecs.PropertiesField<WallTorchBlock>(),
            (particle, _) =>
            {
                var particlePath = ParticlePath(particle);
                return new WallTorchBlock(CanonicalName(particlePath), particlePath);
            }));

    //FacingProperty horizontal facing of the torch, maps to vanilla FACING
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.HorizontalFacing;

    //WallTorchShapes torch shape for each horizontal facing, maps to vanilla SHAPES
    private static readonly Dictionary<Direction, VoxelShape> WallTorchShapes =
        Shapes.RotateHorizontal(RegBlock.BoxZ(5.0, 3.0, 13.0, 11.0, 16.0));

    public WallTorchBlock(string name) : base(name) { }

    public WallTorchBlock(string name, string flameParticleName) : base(name, flameParticleName) { }

    //CanonicalName recovers the vanilla registry path implied by the flame particle for decode
    private static string CanonicalName(string particlePath) => particlePath switch
    {
        "soul_fire_flame" => "soul_wall_torch",
        "copper_fire_flame" => "copper_wall_torch",
        _ => "wall_torch",
    };

    //Properties states follow facing in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
    };

    //Default state faces north, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(FacingProperty, StateDirection.north);

    //GetShape torch shape chosen by the facing, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context)
        => WallTorchShapes[state.GetValue(FacingProperty).ToPrimitive()];

    //CanSurvive the face of the block opposite the facing must be sturdy, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
        => CanSurvive(level, pos, state.GetValue(FacingProperty).ToPrimitive());

    //CanSurvive helper with an explicit facing
    public static bool CanSurvive(IBlockReader level, BlockPos pos, Direction facing)
    {
        var relativePos = pos.Offset(facing.Opposite);
        return level.GetBlockState(relativePos) is { } relativeState
            && relativeState.Owner is BlockBehaviour behaviour
            && behaviour.IsFaceSturdy(level, relativePos, relativeState, facing);
    }

    //CanSurvive BlockGetter overload, maps to vanilla canSurvive(LevelReader, pos, facing)
    public static bool CanSurvive(BlockGetter level, BlockPos pos, Direction facing)
    {
        var relativePos = pos.Offset(facing.Opposite);
        var relativeState = level.GetBlockState(relativePos.X, relativePos.Y, relativePos.Z);
        return relativeState.Owner is BlockBehaviour behaviour
            && behaviour.IsFaceSturdy(level, relativePos, relativeState, facing, SupportType.Full);
    }

    //GetStateForPlacement picks the first horizontal look direction whose support survives, maps to vanilla getStateForPlacement
    private BlockState? GetPlacementState(ServerLevel level, BlockPos pos, Direction face, Direction horizontalFacing,
        Direction lookingDirection)
    {
        var primary = face.IsHorizontal ? face.Opposite
            : lookingDirection.IsHorizontal ? lookingDirection
            : horizontalFacing;
        if (!primary.IsHorizontal) primary = horizontalFacing;
        if (!primary.IsHorizontal) primary = Direction.North;
        Direction[] candidates =
        {
            primary, primary.ClockWise, primary.CounterClockWise, primary.Opposite,
        };
        foreach (var direction in candidates)
        {
            var state = DefaultBlockState.SetValue(FacingProperty, direction.Opposite.ToState());
            if (CanSurvive(level, pos, state)) return state;
        }
        return null;
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetPlacementState(level, pos, face, horizontalFacing, horizontalFacing);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetPlacementState(level, pos, face, horizontalFacing, lookingDirection);

    //UpdateShape drops the torch when its support disappears, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour.Opposite == state.GetValue(FacingProperty).ToPrimitive()
            && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        return state;
    }

    //AnimateTick emits smoke and flame particles near the wall side, maps to vanilla animateTick
    public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        var direction = state.GetValue(FacingProperty).ToPrimitive();
        var opposite = direction.Opposite;
        var position = new Vec3(pos.X + 0.5 + 0.27 * opposite.StepX, pos.Y + 0.7 + 0.22,
            pos.Z + 0.5 + 0.27 * opposite.StepZ);
        if (ParticleTypes.Smoke is { } smoke)
            level.SendParticles(smoke.Options, position, 1);
        if (ParticleTypes.Find(Identifier.WithDefaultNamespace(FlameParticleName)) is SimpleParticleType flame)
            level.SendParticles(flame.Options, position, 1);
    }

    //Rotate turns the facing with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));
}
