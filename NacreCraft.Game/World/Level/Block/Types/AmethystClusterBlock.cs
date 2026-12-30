using NacreCraft.Codec;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//AmethystClusterBlock amethyst cluster and buds, maps to vanilla net.minecraft.world.level.block.AmethystClusterBlock
//A waterloggable directional cluster attached to a sturdy face; width and height determine its voxel shape and the
//registry name determines its light emission (cluster 5, large bud 4, medium bud 2, small bud 1)
public class AmethystClusterBlock : AmethystBlock, SimpleWaterloggedBlock
{
    public static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.FacingProperty;

    //CODEC block type codec carrying height and width, maps to vanilla AmethystClusterBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of3<AmethystClusterBlock, float, float, BlockPropertiesUnit>(
            Codecs.Float.FieldOf("height").ForGetter<AmethystClusterBlock, float>(b => b._height),
            Codecs.Float.FieldOf("width").ForGetter<AmethystClusterBlock, float>(b => b._width),
            BlockCodecs.PropertiesField<AmethystClusterBlock>(),
            (height, width, _) => new AmethystClusterBlock("amethyst_cluster", height, width)));

    private readonly int _lightEmission;
    private readonly float _height;
    private readonly float _width;
    private readonly Dictionary<Direction, VoxelShape> _shapes;

    public AmethystClusterBlock(string name) : this(name, HeightOf(name), WidthOf(name)) { }

    public AmethystClusterBlock(string name, float height, float width) : base(name)
    {
        _lightEmission = LightOf(name);
        _height = height;
        _width = width;
        _shapes = Shapes.RotateAll(NacreCraft.Registry.Block.BoxZ(width, 16.0 - height, 16.0));
    }

    //Clusters have hardness 1.5 and do not require a tool, maps to vanilla registration properties
    public override bool RequiresCorrectToolForDrops => false;

    //LightEmission cluster 5, large bud 4, medium bud 2 and small bud 1, maps to vanilla registration light levels
    public override int LightEmission => _lightEmission;

    private static int LightOf(string name) => name switch
    {
        "amethyst_cluster" => 5,
        "large_amethyst_bud" => 4,
        "medium_amethyst_bud" => 2,
        "small_amethyst_bud" => 1,
        _ => 0,
    };

    private static float HeightOf(string name) => name switch
    {
        "amethyst_cluster" => 7.0f,
        "large_amethyst_bud" => 5.0f,
        "medium_amethyst_bud" => 4.0f,
        "small_amethyst_bud" => 3.0f,
        _ => 7.0f,
    };

    private static float WidthOf(string name) => name switch
    {
        "small_amethyst_bud" => 8.0f,
        _ => 10.0f,
    };

    //Properties states follow facing|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
        ["waterlogged"] = WaterloggedProperty,
    };

    //Default state faces up and is dry, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(FacingProperty, StateDirection.up)
            .SetValue(WaterloggedProperty, false);

    //GetShape picks the rotated shape from the facing property, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => _shapes[state.GetValue(FacingProperty).ToPrimitive()];

    //CanSurvive the face of the adjacent block opposite the facing must be sturdy, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var direction = state.GetValue(FacingProperty).ToPrimitive();
        var adjacentPos = pos.Offset(direction.Opposite);
        var adjacentState = level.GetBlockState(adjacentPos);
        return adjacentState is { Owner: BlockBehaviour behaviour }
            && behaviour.IsFaceSturdy(level, adjacentPos, adjacentState.Value, direction);
    }

    //UpdateShape schedules the water tick and drops the cluster when its supporting face disappears, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(WaterloggedProperty))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        if (directionToNeighbour == state.GetValue(FacingProperty).ToPrimitive().Opposite
            && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetStateForPlacement faces the clicked face and picks up replaced water, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => DefaultBlockState
            .SetValue(FacingProperty, face.ToState())
            .SetValue(WaterloggedProperty, level.GetFluidState(pos).Is(Fluids.Water));

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetStateForPlacement(level, pos, face, horizontalFacing, horizontalFacing);

    //Rotate turns the facing with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));

    //GetFluidState a waterlogged cluster holds a water source, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(WaterloggedProperty) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);
}
