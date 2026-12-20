using NacreCraft.Codec;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using Half = NacreCraft.Registry.Enums.Half;
using RegBlock = NacreCraft.Registry.Block;
using StairsShape = NacreCraft.Registry.Enums.StairsShape;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//StairBlock block type, maps to vanilla net.minecraft.world.level.block.StairBlock
//Shapes follow the facing, half and stairs shape computed from adjacent stairs; waterlogging and rotation/mirror follow vanilla
public class StairBlock : BlockBehaviour, SimpleWaterloggedBlock
{
    //CODEC stair codec carrying the base block state, maps to vanilla StairBlock.CODEC
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC =
        BlockCodecs.Wrap(RecordCodecBuilder.Of2<StairBlock, BlockState, BlockPropertiesUnit>(
            BlockStateCodec.Instance.FieldOf("base_state")
                .ForGetter((StairBlock block) => block.BaseState),
            BlockCodecs.PropertiesField<StairBlock>(),
            (baseState, _) => new StairBlock("stair", baseState)));

    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.HorizontalFacing;
    public static readonly EnumProperty<Half> HalfProperty = BlockStateProperties.HalfProperty;
    public static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;

    //ShapeProperty stairs shape; value order follows blocks.txt and the StairsShape declaration order
    public static readonly EnumProperty<StairsShape> ShapeProperty = new("shape", new[]
    {
        StairsShape.straight, StairsShape.inner_left, StairsShape.inner_right,
        StairsShape.outer_left, StairsShape.outer_right,
    });

    //ShapeOuter one quarter of the base and upper step, maps to vanilla SHAPE_OUTER
    private static readonly VoxelShape ShapeOuter =
        Shapes.Or(RegBlock.Column(16.0, 0.0, 8.0), RegBlock.Box(0.0, 8.0, 0.0, 8.0, 16.0, 8.0));

    //ShapeStraight and ShapeInner extend the outer shape by quarter turns, maps to vanilla SHAPE_STRAIGHT/SHAPE_INNER
    private static readonly VoxelShape ShapeStraight =
        Shapes.Or(ShapeOuter, Shapes.Rotate(ShapeOuter, OctahedralGroups.BlockRotY90));

    private static readonly VoxelShape ShapeInner =
        Shapes.Or(ShapeStraight, Shapes.Rotate(ShapeStraight, OctahedralGroups.BlockRotY90));

    private static readonly Dictionary<Direction, VoxelShape> ShapeBottomOuter = Shapes.RotateHorizontal(ShapeOuter);
    private static readonly Dictionary<Direction, VoxelShape> ShapeBottomStraight = Shapes.RotateHorizontal(ShapeStraight);
    private static readonly Dictionary<Direction, VoxelShape> ShapeBottomInner = Shapes.RotateHorizontal(ShapeInner);
    private static readonly Dictionary<Direction, VoxelShape> ShapeTopOuter =
        Shapes.RotateHorizontal(ShapeOuter, OctahedralGroup.InvertY);
    private static readonly Dictionary<Direction, VoxelShape> ShapeTopStraight =
        Shapes.RotateHorizontal(ShapeStraight, OctahedralGroup.InvertY);
    private static readonly Dictionary<Direction, VoxelShape> ShapeTopInner =
        Shapes.RotateHorizontal(ShapeInner, OctahedralGroup.InvertY);

    //CenterOfBlock default click point when a caller has no hit point
    private static readonly Vec3 CenterOfBlock = new(0.5, 0.5, 0.5);

    private readonly string _name;
    private readonly BlockState? _baseState;

    public StairBlock(string name) => _name = name;

    //StairBlock from a base state also inherits its blast resistance, maps to vanilla's baseState constructor argument
    public StairBlock(string name, BlockState baseState) : this(name) => _baseState = baseState;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //BaseState base block state of the stair, falling back to the vanilla base block derived from the stair name
    public BlockState BaseState => _baseState ?? Blocks.GetState(BaseBlockPathFor(_name));

    //GetBaseState getter form of BaseState used by codecs and subclasses
    public BlockState GetBaseState() => BaseState;

    //BaseBlockPathFor maps a stair registry path to the base block path passed at vanilla registration
    private static string BaseBlockPathFor(string name)
    {
        var stem = name.EndsWith("_stairs", StringComparison.Ordinal) ? name[..^"_stairs".Length] : name;
        return stem switch
        {
            "oak" or "spruce" or "birch" or "jungle" or "acacia" or "cherry" or "dark_oak" or "pale_oak"
                or "mangrove" or "bamboo" or "crimson" or "warped" => stem + "_planks",
            "brick" => "bricks",
            "quartz" => "quartz_block",
            "purpur" => "purpur_block",
            _ when stem.EndsWith("_brick", StringComparison.Ordinal) => stem + "s",
            _ when stem.EndsWith("_tile", StringComparison.Ordinal) => stem + "s",
            _ => stem,
        };
    }

    //ExplosionResistance follows the base block when a base state was given, maps to vanilla getExplosionResistance
    public override float ExplosionResistance
        => _baseState is { } baseState ? baseState.Owner.ExplosionResistance : base.ExplosionResistance;

    //Properties states follow facing|half|shape|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
        ["half"] = HalfProperty,
        ["shape"] = ShapeProperty,
        ["waterlogged"] = WaterloggedProperty,
    };

    //Default state faces north, sits on the bottom half and is straight, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(FacingProperty, StateDirection.north)
            .SetValue(HalfProperty, Half.bottom)
            .SetValue(ShapeProperty, StairsShape.straight)
            .SetValue(WaterloggedProperty, false);

    public override bool UseShapeForLightOcclusion => true;

    //GetShape picks the shape table by half and stairs shape, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
    {
        var isBottom = state.GetValue(HalfProperty) == Half.bottom;
        var facing = state.GetValue(FacingProperty).ToPrimitive();
        var shape = state.GetValue(ShapeProperty);
        var table = shape switch
        {
            StairsShape.straight => isBottom ? ShapeBottomStraight : ShapeTopStraight,
            StairsShape.inner_right or StairsShape.inner_left => isBottom ? ShapeBottomInner : ShapeTopInner,
            _ => isBottom ? ShapeBottomOuter : ShapeTopOuter,
        };
        var key = shape switch
        {
            StairsShape.inner_left => facing.CounterClockWise,
            StairsShape.outer_right => facing.ClockWise,
            _ => facing,
        };
        return table[key];
    }

    //GetStateForPlacement core: facing is the player's horizontal facing, half follows the clicked face and click height
    private BlockState GetPlacementState(ServerLevel level, BlockPos pos, Direction face, Direction horizontalFacing,
        Vec3 hitLocal)
    {
        var replacedFluidState = level.GetFluidState(pos);
        var half = face == Direction.Down || face != Direction.Up && hitLocal.Y > 0.5 ? Half.top : Half.bottom;
        var state = DefaultBlockState
            .SetValue(FacingProperty, horizontalFacing.ToState())
            .SetValue(HalfProperty, half)
            .SetValue(WaterloggedProperty, replacedFluidState.Is(Fluids.Water));
        return state.SetValue(ShapeProperty, GetStairsShape(state, level, pos));
    }

    //GetStateForPlacement four-argument version assumes a center click point
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetPlacementState(level, pos, face, horizontalFacing, CenterOfBlock);

    //GetStateForPlacement five-argument version assumes a center click point
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetPlacementState(level, pos, face, horizontalFacing, CenterOfBlock);

    //GetStateForPlacement full version uses the local hit height for the clicked face, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection, Vec3 hitLocal)
        => GetPlacementState(level, pos, face, horizontalFacing, hitLocal);

    //UpdateShape recomputes the stairs shape when a horizontal neighbor changes and schedules the water tick, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(WaterloggedProperty))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        if (directionToNeighbour.IsHorizontal)
            return state.SetValue(ShapeProperty, GetStairsShape(state, level, pos));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetStairsShape derives straight/inner/outer from the stairs in front and behind, maps to vanilla getStairsShape
    private static StairsShape GetStairsShape(BlockState state, ServerLevel level, BlockPos pos)
    {
        var facing = state.GetValue(FacingProperty).ToPrimitive();
        var behindState = level.GetBlockState(pos.Offset(facing)) ?? Blocks.AIR.DefaultBlockState;
        if (IsStairs(behindState) && state.GetValue(HalfProperty) == behindState.GetValue(HalfProperty))
        {
            var behindFacing = behindState.GetValue(FacingProperty).ToPrimitive();
            if (behindFacing.GetAxis() != facing.GetAxis()
                && CanTakeShape(state, level, pos, behindFacing.Opposite))
                return behindFacing == facing.CounterClockWise ? StairsShape.outer_left : StairsShape.outer_right;
        }
        var frontState = level.GetBlockState(pos.Offset(facing.Opposite)) ?? Blocks.AIR.DefaultBlockState;
        if (IsStairs(frontState) && state.GetValue(HalfProperty) == frontState.GetValue(HalfProperty))
        {
            var frontFacing = frontState.GetValue(FacingProperty).ToPrimitive();
            if (frontFacing.GetAxis() != facing.GetAxis() && CanTakeShape(state, level, pos, frontFacing))
                return frontFacing == facing.CounterClockWise ? StairsShape.inner_left : StairsShape.inner_right;
        }
        return StairsShape.straight;
    }

    //CanTakeShape whether the neighbor at the side can join into an inner or outer corner, maps to vanilla canTakeShape
    private static bool CanTakeShape(BlockState state, ServerLevel level, BlockPos pos, Direction neighbour)
    {
        var neighbourState = level.GetBlockState(pos.Offset(neighbour)) ?? Blocks.AIR.DefaultBlockState;
        return !IsStairs(neighbourState)
            || neighbourState.GetValue(FacingProperty) != state.GetValue(FacingProperty)
            || neighbourState.GetValue(HalfProperty) != state.GetValue(HalfProperty);
    }

    //IsStairs whether the state belongs to a stair block
    public static bool IsStairs(BlockState state) => state.Owner is StairBlock;

    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(WaterloggedProperty) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    //Rotate turns the facing with the structure rotation, maps to vanilla StairBlock.rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing and swaps inner/outer sides when the mirror applies, maps to vanilla StairBlock.mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
    {
        var facing = state.GetValue(FacingProperty).ToPrimitive();
        var shape = state.GetValue(ShapeProperty);
        if (mirror == StructureMirror.LeftRight && facing.GetAxis() == Direction.Axis.Z)
        {
            var rotated = Rotate(state, StructureRotation.Clockwise180);
            return shape switch
            {
                StairsShape.inner_left => rotated.SetValue(ShapeProperty, StairsShape.inner_right),
                StairsShape.inner_right => rotated.SetValue(ShapeProperty, StairsShape.inner_left),
                StairsShape.outer_left => rotated.SetValue(ShapeProperty, StairsShape.outer_right),
                StairsShape.outer_right => rotated.SetValue(ShapeProperty, StairsShape.outer_left),
                _ => rotated,
            };
        }
        if (mirror == StructureMirror.FrontBack && facing.GetAxis() == Direction.Axis.X)
        {
            var rotated = Rotate(state, StructureRotation.Clockwise180);
            return shape switch
            {
                StairsShape.inner_left => rotated.SetValue(ShapeProperty, StairsShape.inner_left),
                StairsShape.inner_right => rotated.SetValue(ShapeProperty, StairsShape.inner_right),
                StairsShape.outer_left => rotated.SetValue(ShapeProperty, StairsShape.outer_right),
                StairsShape.outer_right => rotated.SetValue(ShapeProperty, StairsShape.outer_left),
                _ => rotated,
            };
        }
        return state;
    }
}
