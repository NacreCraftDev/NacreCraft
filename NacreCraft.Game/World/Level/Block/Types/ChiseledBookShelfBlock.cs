using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using Direction = NacreCraft.Primitives.Direction;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.World.Level.Block;

//ChiseledBookShelfBlock chiseled bookshelf, maps to vanilla net.minecraft.world.level.block.ChiseledBookShelfBlock
//Stores up to six books on two rows of three slots, each slot represented by an occupied state property
public class ChiseledBookShelfBlock : BaseEntityBlock, SelectableSlotContainer
{
    //FacingProperty horizontal facing, maps to vanilla FACING
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.HorizontalFacing;

    //Slot occupied properties, maps to vanilla SLOT_0_OCCUPIED through SLOT_5_OCCUPIED
    public static readonly BooleanProperty Slot0Occupied = new("slot_0_occupied");
    public static readonly BooleanProperty Slot1Occupied = new("slot_1_occupied");
    public static readonly BooleanProperty Slot2Occupied = new("slot_2_occupied");
    public static readonly BooleanProperty Slot3Occupied = new("slot_3_occupied");
    public static readonly BooleanProperty Slot4Occupied = new("slot_4_occupied");
    public static readonly BooleanProperty Slot5Occupied = new("slot_5_occupied");

    //SlotOccupiedProperties ordered six slot properties, maps to vanilla SLOT_OCCUPIED_PROPERTIES
    public static readonly IReadOnlyList<BooleanProperty> SlotOccupiedProperties = new[]
    {
        Slot0Occupied, Slot1Occupied, Slot2Occupied, Slot3Occupied, Slot4Occupied, Slot5Occupied,
    };

    //MAX_BOOKS_IN_STORAGE slot count, maps to vanilla MAX_BOOKS_IN_STORAGE
    private const int MaxBooksInStorage = 6;

    //BOOKS_PER_ROW columns per row, maps to vanilla BOOKS_PER_ROW
    private const int BooksPerRow = 3;

    //BookshelfBooks items that can be placed in the shelf, maps to vanilla ItemTags.BOOKSHELF_BOOKS
    private static readonly TagKey<Item> BookshelfBooks = TagKey<Item>.Create(Registries.ITEM,
        Identifier.WithDefaultNamespace("bookshelf_books"));

    private static readonly SoundEvent InsertSound = new(Identifier.WithDefaultNamespace("block.chiseled_bookshelf.insert"));
    private static readonly SoundEvent InsertEnchantedSound =
        new(Identifier.WithDefaultNamespace("block.chiseled_bookshelf.insert.enchanted"));
    private static readonly SoundEvent PickupSound = new(Identifier.WithDefaultNamespace("block.chiseled_bookshelf.pickup"));
    private static readonly SoundEvent PickupEnchantedSound =
        new(Identifier.WithDefaultNamespace("block.chiseled_bookshelf.pickup.enchanted"));

    private readonly string _name;

    public ChiseledBookShelfBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance chiseled bookshelf blast resistance 1.5, maps to vanilla strength(1.5f)
    public override float ExplosionResistance => 1.5f;

    //Properties states follow facing then slot_0..slot_5 in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
        ["slot_0_occupied"] = Slot0Occupied,
        ["slot_1_occupied"] = Slot1Occupied,
        ["slot_2_occupied"] = Slot2Occupied,
        ["slot_3_occupied"] = Slot3Occupied,
        ["slot_4_occupied"] = Slot4Occupied,
        ["slot_5_occupied"] = Slot5Occupied,
    };

    //Default state faces north with all slots empty, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
    {
        var state = base.CreateDefaultState()
            .SetValue(FacingProperty, StateDirection.north);
        foreach (var property in SlotOccupiedProperties) state = state.SetValue(property, false);
        return state;
    }

    //DestroySpeed chiseled bookshelf hardness 1.5, maps to vanilla strength(1.5f)
    public override float DestroySpeed => 1.5f;

    //SelectableSlotContainer two rows of three columns, maps to vanilla getRows/getColumns
    public int GetRows() => 2;

    public int GetColumns() => BooksPerRow;

    //GetHitSlot computes the slot index from a block hit, maps to vanilla SelectableSlotContainer.getHitSlot
    public Optional<int> GetHitSlot(BlockHitResult hitResult, Direction blockFacing)
    {
        if (blockFacing != hitResult.Direction) return Optional<int>.Empty();
        var hitBlockPos = hitResult.BlockPos.Offset(hitResult.Direction);
        var relativeX = hitResult.Location.X - hitBlockPos.X;
        var relativeY = hitResult.Location.Y - hitBlockPos.Y;
        var relativeZ = hitResult.Location.Z - hitBlockPos.Z;
        float x;
        float y;
        if (hitResult.Direction == Direction.North) { x = (float)(1.0 - relativeX); y = (float)relativeY; }
        else if (hitResult.Direction == Direction.South) { x = (float)relativeX; y = (float)relativeY; }
        else if (hitResult.Direction == Direction.West) { x = (float)relativeZ; y = (float)relativeY; }
        else if (hitResult.Direction == Direction.East) { x = (float)(1.0 - relativeZ); y = (float)relativeY; }
        else return Optional<int>.Empty();
        var row = GetSection(1.0f - y, GetRows());
        var column = GetSection(x, GetColumns());
        return Optional<int>.Of(column + row * GetColumns());
    }

    public Optional<int> GetHitSlot(BlockHitResult hitResult, StateDirection blockFacing)
        => GetHitSlot(hitResult, blockFacing.ToPrimitive());

    private static int GetSection(float relativeCoordinate, int maxSections)
    {
        var sectionSize = 16.0f / maxSections;
        return Mth.Clamp(Mth.Floor(relativeCoordinate * 16.0f / sectionSize), 0, maxSections - 1);
    }

    //NewBlockEntity creates the chiseled bookshelf block entity holding the six book slots and interaction state, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new ChiseledBookShelfBlockEntity(pos);

    //UseOn item interaction inserts a book into an empty slot, maps to vanilla useItemOn
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face,
        InteractionHand hand)
    {
        var held = player.GetItemInHand(hand);
        if (held.IsEmpty()) return UseOn(level, player, pos, state, face);
        if (!IsBookshelfBook(held)) return false;
        if (level.GetBlockEntity<BlockEntity>(pos) is not { } blockEntity || blockEntity is not Container shelf
            || shelf.Size < MaxBooksInStorage) return false;
        if (face != state.GetValue(FacingProperty).ToPrimitive()) return false;
        var slot = -1;
        for (var i = 0; i < MaxBooksInStorage; i++)
        {
            if (state.GetValue(SlotOccupiedProperties[i])) continue;
            slot = i;
            break;
        }
        if (slot < 0) return false;
        AddBook(level, pos, player, shelf, state, held, slot);
        return true;
    }

    //UseOn empty-hand interaction removes the book in the hit slot, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
    {
        if (level.GetBlockEntity<BlockEntity>(pos) is not { } blockEntity || blockEntity is not Container shelf
            || shelf.Size < MaxBooksInStorage) return false;
        if (face != state.GetValue(FacingProperty).ToPrimitive()) return false;
        var slot = -1;
        for (var i = 0; i < MaxBooksInStorage; i++)
        {
            if (!state.GetValue(SlotOccupiedProperties[i])) continue;
            slot = i;
            break;
        }
        if (slot < 0) return true;
        RemoveBook(level, pos, player, shelf, state, slot);
        return true;
    }

    //AddBook inserts one book and updates the slot occupied property, maps to vanilla addBook
    private static void AddBook(ServerLevel level, BlockPos pos, ServerPlayer player, Container shelf,
        BlockState state, ItemStack itemStack, int slot)
    {
        player.AwardStat(GameStats.ItemUsed.Get(itemStack.GetItem()));
        var enchanted = itemStack.GetItem().Id.Path == "enchanted_book";
        var sound = enchanted ? InsertEnchantedSound : InsertSound;
        shelf.SetItem(slot, itemStack.CopyWithCount(1));
        if (player.GameType != NacreCraft.Game.World.Level.GameType.Creative) itemStack.Shrink(1);
        level.SetBlock(pos, state.SetValue(SlotOccupiedProperties[slot], true), 3);
        level.PlaySound(sound, SoundSource.Blocks, pos, 1.0f, 1.0f);
    }

    //RemoveBook removes one book, drops it to the player and clears the slot occupied property, maps to vanilla removeBook
    private static void RemoveBook(ServerLevel level, BlockPos pos, ServerPlayer player, Container shelf,
        BlockState state, int slot)
    {
        var retrievedBook = shelf.RemoveItem(slot, 1);
        var enchanted = !retrievedBook.IsEmpty() && retrievedBook.GetItem().Id.Path == "enchanted_book";
        var sound = enchanted ? PickupEnchantedSound : PickupSound;
        level.PlaySound(sound, SoundSource.Blocks, pos, 1.0f, 1.0f);
        if (!player.Inventory.Add(retrievedBook)) player.Drop(retrievedBook, false, false);
        level.SetBlock(pos, state.SetValue(SlotOccupiedProperties[slot], false), 3);
        level.GameEvent(player, GameEvent.BlockChange, pos);
    }

    //AffectNeighborsAfterRemoval notifies neighbours so comparators recompute, maps to vanilla affectNeighborsAfterRemoval
    public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
        bool movedByPiston)
        => Containers.UpdateNeighboursAfterDestroy(state, level, pos);

    //GetStateForPlacement faces opposite the player's horizontal facing, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => DefaultBlockState
            .SetValue(FacingProperty, horizontalFacing.Opposite.ToState())
            .SetValue(Slot0Occupied, false).SetValue(Slot1Occupied, false).SetValue(Slot2Occupied, false)
            .SetValue(Slot3Occupied, false).SetValue(Slot4Occupied, false).SetValue(Slot5Occupied, false);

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

    public override bool HasAnalogOutputSignal => true;

    //GetAnalogOutputSignal comparator returns last interacted slot plus one, maps to vanilla getAnalogOutputSignal
    public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => level.GetBlockEntity<ChiseledBookShelfBlockEntity>(pos) is { } shelf
           && shelf.GetLastInteractedSlot() >= 0
            ? shelf.GetLastInteractedSlot() + 1
            : 0;

    //IsBookshelfBook whether the stack belongs to the bookshelf books tag, with a fallback for unbound tags
    private static bool IsBookshelfBook(ItemStack stack)
    {
        if (stack.IsEmpty()) return false;
        if (stack.Is(BookshelfBooks)) return true;
        var path = stack.GetItem().Id.Path;
        return path is "book" or "written_book" or "enchanted_book" or "writable_book" or "knowledge_book";
    }
}
