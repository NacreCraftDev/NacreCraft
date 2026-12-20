using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.World.Level.Block;

//HopperBlock hopper, maps to vanilla net.minecraft.world.level.block.HopperBlock
//Pulls item entities in, pushes items downward and into the container above; redirects its facing when placed on a side
public class HopperBlock : BaseEntityBlock
{
    //EnabledProperty whether the hopper is enabled, maps to vanilla ENABLED
    public static readonly BooleanProperty EnabledProperty = new("enabled");

    //FacingHopperProperty the facing of the hopper excluding up, maps to vanilla FACING_HOPPER
    public static readonly EnumProperty<StateDirection> FacingHopperProperty = new("facing", new[]
    {
        StateDirection.down, StateDirection.north, StateDirection.south, StateDirection.west, StateDirection.east,
    });

    private static readonly VoxelShape Inside = RegBlock.Column(12.0, 11.0, 16.0);
    private static readonly Dictionary<Direction, VoxelShape> ShapesByFacing = BuildShapes();
    private static readonly Dictionary<Direction, VoxelShape> InteractionShapes = BuildInteractionShapes();

    private readonly string _name;

    public HopperBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance hopper blast resistance 4.8, maps to vanilla strength(3.0f, 4.8f)
    public override float ExplosionResistance => 4.8f;

    //Properties states follow enabled|facing in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["enabled"] = EnabledProperty,
        ["facing"] = FacingHopperProperty,
    };

    //Default state faces down and is enabled, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(FacingHopperProperty, StateDirection.down)
            .SetValue(EnabledProperty, true);

    //DestroySpeed hopper hardness 3, maps to vanilla strength(3.0f, 4.8f)
    public override float DestroySpeed => 3.0f;

    //RequiresCorrectToolForDrops hoppers need a pickaxe to drop, maps to vanilla requiresCorrectToolForDrops
    public override bool RequiresCorrectToolForDrops => true;

    //Hopper is not a full light occluder, maps to vanilla noOcclusion
    public override bool CanOcclude => false;

    //Vanilla hopper shape, maps to makeShapes
    private static Dictionary<Direction, VoxelShape> BuildShapes()
    {
        var spoutlessOutline = Shapes.Or(RegBlock.Column(16.0, 10.0, 16.0), RegBlock.Column(8.0, 4.0, 10.0));
        var spoutlessHopper = Shapes.Join(spoutlessOutline, Inside, BooleanOps.OnlyFirst);
        var spouts = Shapes.RotateAll(RegBlock.BoxZ(4.0, 4.0, 8.0, 0.0, 8.0), new Vec3(8.0, 6.0, 8.0).Multiply(0.0625));
        var result = new Dictionary<Direction, VoxelShape>();
        foreach (var direction in Direction.Values)
            result[direction] = Shapes.Or(spoutlessHopper,
                Shapes.Join(spouts[direction], Shapes.Block(), BooleanOps.And));
        return result;
    }

    //InteractionShapes the matching interaction boxes, maps to vanilla interactionShapes
    private static Dictionary<Direction, VoxelShape> BuildInteractionShapes()
    {
        var rotated = Shapes.RotateHorizontal(Shapes.Or(Inside, RegBlock.BoxZ(4.0, 8.0, 10.0, 0.0, 4.0)));
        rotated[Direction.Down] = Inside;
        return rotated;
    }

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => ShapesByFacing[state.GetValue(FacingHopperProperty).ToPrimitive()];

    public override VoxelShape GetInteractionShape(BlockState state, BlockGetter level, BlockPos pos)
        => InteractionShapes[state.GetValue(FacingHopperProperty).ToPrimitive()];

    //GetStateForPlacement faces opposite the clicked face, with vertical faces falling back to down, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        var direction = face.Opposite;
        var facing = direction.AxisValue == Direction.Axis.Y ? Direction.Down : direction;
        return DefaultBlockState
            .SetValue(FacingHopperProperty, facing.ToState())
            .SetValue(EnabledProperty, true);
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetStateForPlacement(level, pos, face, horizontalFacing);

    //NewBlockEntity NC has no HopperBlockEntity yet; item transfer, cooldowns and the hopper menu are an external gap
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => null;

    //OnPlace checks the powered state when the block is newly placed, maps to vanilla onPlace
    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
    {
        if (ReferenceEquals(oldState.Owner, state.Owner)) return;
        CheckPoweredState(level, pos, state);
    }

    //UseOn right-click opens the hopper menu, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
    {
        if (level.GetBlockEntity<BlockEntity>(pos) is MenuProvider provider)
        {
            player.OpenMenu(provider);
            player.AwardStat(GameStats.Custom.Get(GameStats.CustomStat("inspect_hopper")));
        }
        return true;
    }

    //NeighborChanged re-evaluates the enabled state on any signal change, maps to vanilla neighborChanged
    public override void NeighborChanged(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Block changedBlock, bool movedByPiston)
        => CheckPoweredState(level, pos, state);

    //CheckPoweredState disables the hopper while any neighbor outputs a signal, maps to vanilla checkPoweredState
    private static void CheckPoweredState(ServerLevel level, BlockPos pos, BlockState state)
    {
        var shouldBeOn = !level.HasNeighborSignal(pos);
        if (shouldBeOn != state.GetValue(EnabledProperty))
            level.SetBlock(pos, state.SetValue(EnabledProperty, shouldBeOn), 2);
    }

    //AffectNeighborsAfterRemoval notifies neighbours so comparators recompute, maps to vanilla affectNeighborsAfterRemoval
    public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
        bool movedByPiston)
        => Containers.UpdateNeighboursAfterDestroy(state, level, pos);

    public override bool HasAnalogOutputSignal => true;

    //GetAnalogOutputSignal comparator reads container fullness, maps to vanilla getAnalogOutputSignal
    public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => AbstractContainerMenu.GetRedstoneSignalFromBlockEntity(level.GetBlockEntity<BlockEntity>(pos));

    //Rotate turns the facing with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingHopperProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingHopperProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror,
            state.GetValue(FacingHopperProperty).ToPrimitive()));

    //OnEntityInside pulls item entities into the hopper container, maps to HopperBlockEntity.entityInside
    //When a hopper block entity is present it is a Container; without one this is a no-op
    public override void OnEntityInside(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Entity? entity)
    {
        if (entity is not ItemEntity itemEntity || itemEntity.IsRemoved) return;
        if (level.GetBlockEntity<Container>(pos) is not { } container) return;
        var stack = itemEntity.Item;
        if (stack.IsEmpty()) return;
        var remaining = ContainerHelper.AddItem(container, stack);
        itemEntity.Item = remaining;
        if (itemEntity.Item.IsEmpty()) itemEntity.Discard();
    }

    //IsPathfindable hoppers are not passable for path finding, maps to vanilla isPathfindable returning false
    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;
}
