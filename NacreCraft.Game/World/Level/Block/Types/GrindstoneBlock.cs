using NacreCraft.Game.Server;
using GameStats = NacreCraft.Game.Stats.Stats;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using AttachFace = NacreCraft.Registry.Enums.AttachFace;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//GrindstoneBlock grindstone, maps to vanilla net.minecraft.world.level.block.GrindstoneBlock
//Wall, floor or ceiling attached by FACE and FACING, with a detailed leg shape and the grindstone menu
public class GrindstoneBlock : BlockBehaviour
{
    //FACE attachment face, maps to vanilla FaceAttachedHorizontalDirectionalBlock.FACE
    public static readonly EnumProperty<AttachFace> FACE = BlockStateProperties.AttachFaceProperty;

    //FACING horizontal facing, maps to vanilla HorizontalDirectionalBlock.FACING
    public static readonly EnumProperty<StateDirection> FACING = BlockStateProperties.HorizontalFacing;

    private readonly string _name;

    public GrindstoneBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow face|facing in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["face"] = FACE,
        ["facing"] = FACING,
    };

    //Vanilla grindstone default state is FACING=north FACE=wall
    protected override BlockState CreateDefaultState()
        => StateDefinition.PossibleStates[0]
            .SetValue(FACING, StateDirection.north)
            .SetValue(FACE, AttachFace.wall);

    //Vanilla grindstone hardness 2, needs a pickaxe
    public override float DestroySpeed => 2.0f;
    public override bool RequiresCorrectToolForDrops => true;

    //Grindstone body and legs rotated to all twelve attach face/facing combinations, maps to vanilla makeShapes
    private static readonly Dictionary<AttachFace, Dictionary<Direction, VoxelShape>> GrindstoneShapes =
        MakeShapes();

    private static Dictionary<AttachFace, Dictionary<Direction, VoxelShape>> MakeShapes()
    {
        var leftLegs = NacreCraft.Primitives.Phys.Shapes.Or(
            NacreCraft.Registry.Block.Box(2.0, 6.0, 7.0, 4.0, 10.0, 16.0),
            NacreCraft.Registry.Block.Box(2.0, 5.0, 3.0, 4.0, 11.0, 9.0));
        var rightLegs = NacreCraft.Primitives.Phys.Shapes.Rotate(leftLegs, OctahedralGroup.InvertX);
        var north = NacreCraft.Primitives.Phys.Shapes.Or(
            NacreCraft.Registry.Block.BoxZ(8.0, 2.0, 14.0, 0.0, 12.0),
            NacreCraft.Primitives.Phys.Shapes.Or(leftLegs, rightLegs));
        return RotateAttachFace(north);
    }

    //RotateAttachFace expands a north-facing shape into the three attach faces times four horizontal directions, maps to vanilla Shapes.rotateAttachFace
    private static Dictionary<AttachFace, Dictionary<Direction, VoxelShape>> RotateAttachFace(VoxelShape north)
        => new()
        {
            [AttachFace.wall] = NacreCraft.Primitives.Phys.Shapes.RotateHorizontal(north),
            [AttachFace.floor] = NacreCraft.Primitives.Phys.Shapes.RotateHorizontal(north,
                OctahedralGroups.BlockRotX270),
            [AttachFace.ceiling] = NacreCraft.Primitives.Phys.Shapes.RotateHorizontal(north,
                OctahedralGroups.BlockRotY180.Compose(OctahedralGroups.BlockRotX90)),
        };

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => GrindstoneShapes[state.GetValue(FACE)][state.GetValue(FACING).ToPrimitive()];

    public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context)
        => GetShape(state, level, pos, context);

    //Grindstone never drops when the block behind is removed, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state) => true;

    //GetStateForPlacement places on the floor/ceiling when clicked up/down, otherwise on the clicked wall, maps to face-attached placement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => face == Direction.Up
            ? DefaultBlockState.SetValue(FACE, AttachFace.floor).SetValue(FACING, horizontalFacing.ToState())
            : face == Direction.Down
                ? DefaultBlockState.SetValue(FACE, AttachFace.ceiling).SetValue(FACING, horizontalFacing.ToState())
                : DefaultBlockState.SetValue(FACE, AttachFace.wall).SetValue(FACING, face.ToState());

    //UseOn right-click opens the grindstone screen, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
        Direction face)
    {
        player.OpenMenu(new GrindstoneMenuProvider(level, pos));
        player.AwardStat(GameStats.Custom.Get(GameStats.CustomStat("interact_with_grindstone")));
        return true;
    }

    //Rotate turns the facing with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FACING,
            StructureTransforms.Rotate(rotation, state.GetValue(FACING).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FACING).ToPrimitive()));

    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    //GrindstoneMenuProvider menu provider bound to the grindstone position
    private sealed class GrindstoneMenuProvider(ServerLevel level, BlockPos pos) : MenuProvider
    {
        public Component DisplayName => Component.Translatable("container.grindstone_title");

        public AbstractContainerMenu CreateMenu(int containerId, PlayerInventory inventory, ServerPlayer player)
            => new GrindstoneMenu(containerId, inventory, ContainerLevelAccess.Create(level, pos));
    }
}
