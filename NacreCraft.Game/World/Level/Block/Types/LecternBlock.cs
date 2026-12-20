using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;
using GameStats = NacreCraft.Game.Stats.Stats;
using StateDirection = NacreCraft.Registry.Enums.Direction;

namespace NacreCraft.Game.World.Level.Block;

//LecternBlock lectern, maps to vanilla net.minecraft.world.level.block.LecternBlock
//Holds one book, opens the lectern menu, emits a short redstone pulse when a page turns and signal strength by page
public class LecternBlock : BaseEntityBlock
{
    //FacingProperty horizontal facing, maps to vanilla FACING
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.HorizontalFacing;

    //PoweredProperty whether the page turn pulse is active, maps to vanilla POWERED
    public static readonly BooleanProperty PoweredProperty = BlockStateProperties.Powered;

    //HasBookProperty whether a book is placed on the lectern, maps to vanilla HAS_BOOK
    public static readonly BooleanProperty HasBookProperty = new("has_book");

    //PageChangeImpulseTicks duration of the page-change signal pulse, maps to vanilla PAGE_CHANGE_IMPULSE_TICKS
    private const int PageChangeImpulseTicks = 2;

    //LecternBooks items that can be placed on a lectern, maps to vanilla ItemTags.LECTERN_BOOKS
    private static readonly TagKey<Item> LecternBooks = TagKey<Item>.Create(Registries.ITEM,
        Identifier.WithDefaultNamespace("lectern_books"));

    //Sound played when a book is placed, maps to vanilla SoundEvents.BOOK_PUT
    private static readonly SoundEvent BookPutSound = new(Identifier.WithDefaultNamespace("item.book.put"));

    private static readonly VoxelShape ShapeCollision = Shapes.Or(
        RegBlock.Column(16.0, 0.0, 2.0), RegBlock.Column(8.0, 2.0, 14.0));

    private static readonly Dictionary<Direction, VoxelShape> ShapesByFacing = Shapes.RotateHorizontal(Shapes.Or(
        RegBlock.BoxZ(16.0, 10.0, 14.0, 1.0, 5.333333),
        RegBlock.BoxZ(16.0, 12.0, 16.0, 5.333333, 9.666667),
        RegBlock.BoxZ(16.0, 14.0, 18.0, 9.666667, 14.0),
        ShapeCollision));

    private readonly string _name;

    public LecternBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance lectern blast resistance 2.5, maps to vanilla strength(2.5f)
    public override float ExplosionResistance => 2.5f;

    //Properties states follow facing|has_book|powered in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
        ["has_book"] = HasBookProperty,
        ["powered"] = PoweredProperty,
    };

    //Default state faces north with no book and no pulse, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(FacingProperty, StateDirection.north)
            .SetValue(HasBookProperty, false)
            .SetValue(PoweredProperty, false);

    //DestroySpeed lectern hardness 2.5, maps to vanilla strength(2.5f)
    public override float DestroySpeed => 2.5f;

    //Occlusion uses the collision shape, maps to vanilla getOcclusionShape returning SHAPE_COLLISION
    public override bool UseShapeForLightOcclusion => true;

    public override VoxelShape GetOcclusionShape(BlockState state, BlockGetter level, BlockPos pos)
        => ShapeCollision;

    public override VoxelShape GetOcclusionShape(BlockState state) => ShapeCollision;

    public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context) => ShapeCollision;

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => ShapesByFacing[state.GetValue(FacingProperty).ToPrimitive()];

    //GetStateForPlacement faces opposite the player's horizontal facing, maps to vanilla getStateForPlacement
    //The vanilla book-in-block-entity-data check needs the held item stack, which the placement hook does not provide
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => DefaultBlockState
            .SetValue(FacingProperty, horizontalFacing.Opposite.ToState())
            .SetValue(HasBookProperty, false);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetStateForPlacement(level, pos, face, horizontalFacing);

    //Rotate turns the facing with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));

    //NewBlockEntity NC has no LecternBlockEntity yet; book storage, page data and the lectern menu are an external gap
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => null;

    //TryPlaceBook places a book when the lectern is empty, maps to vanilla tryPlaceBook
    public static bool TryPlaceBook(NacreCraft.Registry.Entity? sourceEntity, ServerLevel level, BlockPos pos,
        BlockState state, ItemStack item)
    {
        if (state.GetValue(HasBookProperty)) return false;
        PlaceBook(sourceEntity, level, pos, state, item);
        return true;
    }

    //PlaceBook stores the book into a lectern container when present, then resets the book state and plays the place sound
    private static void PlaceBook(NacreCraft.Registry.Entity? sourceEntity, ServerLevel level, BlockPos pos,
        BlockState state, ItemStack book)
    {
        if (level.GetBlockEntity<BlockEntity>(pos) is not { } blockEntity || blockEntity is not Container lectern
            || lectern.Size <= 0) return;
        var inserted = book.CopyWithCount(1);
        lectern.SetItem(0, inserted);
        if (sourceEntity is not Player player || !player.HasInfiniteMaterials()) book.Shrink(1);
        ResetBookState(sourceEntity, level, pos, state, true);
        level.PlaySound(BookPutSound, SoundSource.Blocks, pos, 1.0f, 1.0f);
    }

    //ResetBookState updates the book and powered flags and notifies the block below, maps to vanilla resetBookState
    public static void ResetBookState(NacreCraft.Registry.Entity? sourceEntity, ServerLevel level, BlockPos pos,
        BlockState state, bool hasBook)
    {
        var newState = state.SetValue(PoweredProperty, false).SetValue(HasBookProperty, hasBook);
        level.SetBlock(pos, newState, 3);
        level.GameEvent(sourceEntity, GameEvent.BlockChange, pos);
        UpdateBelow(level, pos, state);
    }

    //SignalPageChange fires a short powered pulse and plays the page turn event, maps to vanilla signalPageChange
    public static void SignalPageChange(ServerLevel level, BlockPos pos, BlockState state)
    {
        ChangePowered(level, pos, state, true);
        level.ScheduleTick(pos, state.Owner, PageChangeImpulseTicks);
        level.LevelEvent(LevelEvent.SoundPageTurn, pos, 0);
    }

    private static void ChangePowered(ServerLevel level, BlockPos pos, BlockState state, bool isPowered)
    {
        level.SetBlock(pos, state.SetValue(PoweredProperty, isPowered), 3);
        UpdateBelow(level, pos, state);
    }

    private static void UpdateBelow(ServerLevel level, BlockPos pos, BlockState state)
        => level.UpdateNeighborsAt(pos.Offset(Direction.Down), state.Owner);

    //Tick ends the page-turn pulse, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
        => ChangePowered(level, pos, state, false);

    //AffectNeighborsAfterRemoval updates the block below if it was powering it, maps to vanilla affectNeighborsAfterRemoval
    public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
        bool movedByPiston)
    {
        if (state.GetValue(PoweredProperty)) UpdateBelow(level, pos, state);
    }

    public override bool IsSignalSource => true;

    //OwnSignal full signal while the page-turn pulse is active, maps to vanilla ownSignal
    public override int OwnSignal(ServerLevel level, BlockPos pos, BlockState state)
        => state.GetValue(PoweredProperty) ? 15 : 0;

    //GetDirectSignal only gives direct signal upward while powered, maps to vanilla getDirectSignal
    public override int GetDirectSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => direction == Direction.Up && state.GetValue(PoweredProperty) ? 15 : 0;

    public override bool HasAnalogOutputSignal => true;

    //GetAnalogOutputSignal page-progress comparator output, maps to vanilla getAnalogOutputSignal
    //With no LecternBlockEntity there is no page count; a container-data block entity is used when available
    public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
    {
        if (!state.GetValue(HasBookProperty)) return 0;
        if (level.GetBlockEntity<BlockEntity>(pos) is not ContainerData data || data.Count <= 0) return 0;
        return data.Get(0) + 1;
    }

    //UseOn item interaction places a book or opens the screen, maps to vanilla useItemOn
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face,
        InteractionHand hand)
    {
        var held = player.GetItemInHand(hand);
        if (state.GetValue(HasBookProperty))
        {
            OpenScreen(level, pos, player);
            return true;
        }
        if (held.IsEmpty()) return UseOn(level, player, pos, state, face);
        if (!IsLecternBook(held)) return false;
        TryPlaceBook(player, level, pos, state, held);
        return true;
    }

    //UseOn empty-hand interaction opens the lectern screen when it holds a book, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
    {
        if (!state.GetValue(HasBookProperty)) return true;
        OpenScreen(level, pos, player);
        return true;
    }

    private static void OpenScreen(ServerLevel level, BlockPos pos, ServerPlayer player)
    {
        if (level.GetBlockEntity<BlockEntity>(pos) is MenuProvider provider)
        {
            player.OpenMenu(provider);
            player.AwardStat(GameStats.Custom.Get(GameStats.CustomStat("interact_with_lectern")));
        }
    }

    public override MenuProvider? GetMenuProvider(BlockState state, ServerLevel level, BlockPos pos)
        => state.GetValue(HasBookProperty) ? base.GetMenuProvider(state, level, pos) : null;

    //IsLecternBook whether the stack belongs to the lectern books tag, with a fallback for unbound tag data
    private static bool IsLecternBook(ItemStack stack)
    {
        if (stack.IsEmpty()) return false;
        if (stack.Is(LecternBooks)) return true;
        var path = stack.GetItem().Id.Path;
        return path is "book" or "written_book" or "enchanted_book" or "writable_book" or "knowledge_book";
    }

    //IsPathfindable lecterns are not passable for path finding, maps to vanilla isPathfindable returning false
    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;
}
