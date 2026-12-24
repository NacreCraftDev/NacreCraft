using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items.Context;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Items;

//BlockItem block item, maps to vanilla net.minecraft.world.item.BlockItem
//Holds the associated block; use_item_on places the default state of PlacedBlock
public class BlockItem : Item
{
    private readonly string _name;

    //PlacedBlock the block placed on placement
    public NacreCraft.Registry.Block PlacedBlock { get; }

    //WallBlock wall variant placed when clicking a horizontal side, maps to the wall variant of vanilla StandingAndWallBlockItem
    public NacreCraft.Registry.Block? WallBlock { get; }

    public BlockItem(string name, NacreCraft.Registry.Block placedBlock)
        : this(name, placedBlock, null)
    {
    }

    protected BlockItem(string name, NacreCraft.Registry.Block placedBlock, NacreCraft.Registry.Block? wallBlock)
    {
        _name = name;
        PlacedBlock = placedBlock;
        WallBlock = wallBlock;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //MustSurvive whether the placed state must pass canSurvive, scaffolding overrides to false, maps to vanilla mustSurvive
    public virtual bool MustSurvive => true;

    //UpdatePlacementContext adjusts the placement context before placement, scaffolding overrides to climb placed scaffolding
    public virtual BlockPlaceContext? UpdatePlacementContext(BlockPlaceContext context) => context;

    //GetPlacementState resolves the block state this item places for the given context, maps to vanilla BlockItem.getPlacementState
    public virtual BlockState? GetPlacementState(BlockPlaceContext context)
    {
        var level = context.GetLevel();
        var pos = context.GetClickedPos();
        var face = context.GetClickedFace();
        var placedBlock = face.IsHorizontal && WallBlock is { } wall ? wall : PlacedBlock;
        var click = context.GetClickLocation();
        var local = new Vec3(click.X - pos.X, click.Y - pos.Y, click.Z - pos.Z);
        var state = placedBlock is BlockBehaviour behaviour
            ? behaviour.GetStateForPlacement(level, pos, face, context.GetHorizontalDirection(),
                context.GetNearestLookingDirection(), local)
            : placedBlock.DefaultBlockState;
        if (state is not { } placedState) return null;
        if (MustSurvive && placedState.Owner is BlockBehaviour placedBehaviour
            && !placedBehaviour.CanSurvive(level, pos, placedState))
            return null;
        return placedState;
    }

    //PlaceBlock writes the placed block into the level, maps to vanilla BlockItem.placeBlock
    public virtual bool PlaceBlock(PersistentServerLevel level, PlayerList players, BlockPos pos, BlockState state,
        BlockPlaceContext context)
        => ServerBlockUpdates.SetBlock(level, players, pos, state);

    //UpdateCustomBlockEntityTag flushes item block entity data and may open a sign editor, maps to vanilla updateCustomBlockEntityTag
    public virtual bool UpdateCustomBlockEntityTag(PersistentServerLevel level, BlockPos pos, ServerPlayer player,
        ItemStack itemStack, BlockState placedState)
        => UpdateCustomBlockEntityTag(level, pos, itemStack);

    //AfterPlacement runs after the block entity components and setPlacedBy have been applied
    public virtual void AfterPlacement(PersistentServerLevel level, PlayerList players, BlockPos pos, BlockState state,
        ServerPlayer player, ItemStack itemStack, BlockPlaceContext context)
    {
    }

    //UpdateCustomBlockEntityTag flushes the block entity data carried by the item into the just-placed block entity, maps to the vanilla static method of the same name
    //None of the block entity types registered here need an op restriction, so the vanilla onlyOpCanSetNbt check is skipped
    public static bool UpdateCustomBlockEntityTag(PersistentServerLevel level, BlockPos pos, ItemStack itemStack)
    {
        if (itemStack.Get(DataComponents.BLOCK_ENTITY_DATA)
            is not TypedEntityData<Holder<NacreCraft.Registry.BlockEntityType<object>>> customData) return false;
        if (level.GetBlockEntity<BlockEntity>(pos) is not { } blockEntity) return false;
        //The data type on the item must match the placed block's block entity type, otherwise the data must not be applied
        if (!Equals(blockEntity.Type, customData.Type.Value)) return false;
        return customData.LoadInto(blockEntity);
    }
}
