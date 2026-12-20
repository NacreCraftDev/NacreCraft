using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using Direction = NacreCraft.Primitives.Direction;
using Pose = NacreCraft.Registry.Enums.Pose;
using RegBlock = NacreCraft.Registry.Block;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;
using WeatherState = NacreCraft.Game.World.Level.Block.WeatheringCopperCollection.WeatherState;

namespace NacreCraft.Game.World.Level.Block;

//CopperGolemStatueBlock copper golem statue, maps to vanilla net.minecraft.world.level.block.CopperGolemStatueBlock
//A horizontal-facing, waterloggable statue with four poses; using it cycles the pose and the pose ordinal drives the
//comparator output. The vanilla block entity only holds a custom name and the golem conversion, which requires the
//missing CopperGolem entity and CopperGolemStatue block entity type registrations
public class CopperGolemStatueBlock : BlockBehaviour, SimpleWaterloggedBlock
{
    public static readonly EnumProperty<Pose> PoseProperty = new("copper_golem_pose", new[]
    {
        Pose.standing, Pose.sitting, Pose.running, Pose.star,
    });
    public static readonly EnumProperty<NacreCraft.Registry.Enums.Direction> FacingProperty =
        BlockStateProperties.HorizontalFacing;
    public static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;

    //Vanilla copper golem sound id is not yet in SoundEvents, so this local constant carries the same id
    private static readonly SoundEvent CopperGolemBecomeStatue = new(Identifier.WithDefaultNamespace("entity.copper_golem_become_statue"));

    //The axes item tag is not declared in NC's ItemTags yet, so the local tag key carries the vanilla axes tag id
    protected static readonly TagKey<Item> AxesTag =
        TagKey<Item>.Create(Registries.ITEM, Identifier.WithDefaultNamespace("axes"));

    //StatueShape a ten-pixel square column fourteen pixels tall, maps to vanilla Block.column(10, 0, 14)
    private static readonly VoxelShape StatueShape = NacreCraft.Registry.Block.Column(10.0, 0.0, 14.0);

    //CODEC block type codec carrying the oxidation stage, maps to vanilla CopperGolemStatueBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<CopperGolemStatueBlock, WeatherState, BlockPropertiesUnit>(
            BlockCodecs.WeatherStateCodec.FieldOf("weathering_state")
                .ForGetter<CopperGolemStatueBlock, WeatherState>(b => b.GetWeatheringState()),
            BlockCodecs.PropertiesField<CopperGolemStatueBlock>(),
            (weatherState, _) => new CopperGolemStatueBlock("copper_golem_statue", weatherState)));

    private readonly string _name;
    private readonly WeatherState _weatherState;

    public CopperGolemStatueBlock(string name) : this(name, WeatheringCopper.StateFromName(name)) { }

    public CopperGolemStatueBlock(string name, WeatherState weatherState)
    {
        _name = name;
        _weatherState = weatherState;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Vanilla copper golem statue has hardness 3, maps to strength(3, 6)
    public override float DestroySpeed => 3.0f;

    //Properties states follow copper_golem_pose|facing|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["copper_golem_pose"] = PoseProperty,
        ["facing"] = FacingProperty,
        ["waterlogged"] = WaterloggedProperty,
    };

    //Default state faces north, stands and is dry, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(PoseProperty, Pose.standing)
            .SetValue(FacingProperty, NacreCraft.Registry.Enums.Direction.north)
            .SetValue(WaterloggedProperty, false);

    //GetWeatheringState the oxidation stage of this statue, maps to vanilla getWeatheringState
    public WeatherState GetWeatheringState() => _weatherState;

    //GetStateForPlacement faces opposite the player's horizontal facing and picks up replaced water, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => DefaultBlockState
            .SetValue(FacingProperty, horizontalFacing.Opposite.ToState())
            .SetValue(WaterloggedProperty, level.GetFluidState(pos).Is(Fluids.Water));

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetStateForPlacement(level, pos, face, horizontalFacing, horizontalFacing);

    //GetShape the statue always uses the same ten-pixel column, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => StatueShape;

    //Rotate turns the horizontal facing with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the horizontal facing, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));

    //UseOn bare-hand use cycles the pose; axes are left to the axe interaction path, maps to vanilla useItemOn
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
        Direction face, InteractionHand hand)
        => UseWithItem(level, state, pos, player, player.GetItemInHand(hand));

    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
        Direction face)
        => UseWithItem(level, state, pos, player, player.MainHandItem);

    protected virtual bool UseWithItem(ServerLevel level, BlockState state, BlockPos pos, ServerPlayer player,
        ItemStack itemStack)
    {
        if (IsAxe(itemStack)) return false;
        UpdatePose(level, state, pos, player);
        return true;
    }

    //UpdatePose plays the become-statue sound, advances the pose and posts a block change event, maps to vanilla updatePose
    protected void UpdatePose(ServerLevel level, BlockState state, BlockPos pos, ServerPlayer? player)
    {
        level.PlaySound(CopperGolemBecomeStatue, SoundSource.Blocks, pos, 1f, 1f);
        level.SetBlock(pos, state.Cycle(PoseProperty), BlockUpdateFlags.Neighbours | BlockUpdateFlags.Clients);
        level.GameEvent(player, GameEvent.BlockChange, pos);
    }

    protected static bool IsAxe(ItemStack itemStack)
        => !itemStack.IsEmpty()
            && (itemStack.Is(AxesTag)
                || itemStack.GetItem().Id.Path.EndsWith("_axe", StringComparison.Ordinal));

    protected static bool IsHoneycomb(ItemStack itemStack)
        => !itemStack.IsEmpty() && itemStack.GetItem().Id.Path == "honeycomb";

    //IsPathfindable only water cells whose fluid is water are passable, maps to vanilla isPathfindable
    public override bool IsPathfindable(BlockState state, PathComputationType type)
        => type == PathComputationType.WATER && state.FluidState.IsWater;

    //HasAnalogOutputSignal comparators read the pose, maps to vanilla hasAnalogOutputSignal
    public override bool HasAnalogOutputSignal => true;

    //GetAnalogOutputSignal returns the pose ordinal plus one, maps to vanilla getAnalogOutputSignal
    public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => (int)state.GetValue(PoseProperty) + 1;

    //AffectNeighborsAfterRemoval updates comparators after removal, maps to vanilla affectNeighborsAfterRemoval
    public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
        bool movedByPiston)
        => level.UpdateNeighborsAt(pos, state.Owner);

    //GetFluidState a waterlogged statue holds a water source, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(WaterloggedProperty) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    //UpdateShape reschedules the water tick while waterlogged, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(WaterloggedProperty))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }
}
