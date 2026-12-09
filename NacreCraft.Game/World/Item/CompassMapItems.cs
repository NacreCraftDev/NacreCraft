using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Items;

//CompassItem a compass, maps to vanilla net.minecraft.world.item.CompassItem
//Lodestone binding uses the lodestone_tracker component; the actual lodestone block is not ported
public sealed class CompassItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public bool IsFoil(ItemStack stack) => stack.Get<object>(DataComponents.LODESTONE_TRACKER) is not null;

    //InventoryTick refreshes the tracker, maps to vanilla inventoryTick
    public void InventoryTick(ItemStack stack, ServerLevel level, NacreCraft.Registry.Entity owner)
    {
        if (stack.Get<object>(DataComponents.LODESTONE_TRACKER) is not LodestoneTracker tracker) return;
        var updated = tracker.Tick(level);
        if (!ReferenceEquals(updated, tracker)) stack.Set(DataComponents.LODESTONE_TRACKER, updated);
    }

    //UseOn binds a compass to a lodestone block, maps to vanilla useOn
    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack)
    {
        if (level.GetBlockState(pos) is not { } state || state.Owner.Id.Path != "lodestone") return InteractionResult.Pass;
        stack.Set(DataComponents.LODESTONE_TRACKER,
            new LodestoneTracker(Optional<GlobalPos>.Of(GlobalPos.Of(level.Dimension, pos)), true));
        return InteractionResult.SuccessServer;
    }
}

//MapItem a filled map, maps to vanilla net.minecraft.world.item.MapItem
//NC has no saved map data yet; the item carries a map id and the factory creates a filled map stack
public sealed class MapItem(string name) : Item
{
    public const int ImageWidth = 128;
    public const int ImageHeight = 128;
    private static int _nextMapId;

    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public static ItemStack Create(ServerLevel level, int x, int z, byte scale, bool trackingPosition, bool unlimitedTracking)
    {
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("filled_map"));
        if (item is null) return ItemStack.Empty;
        var stack = new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
        stack.Set(DataComponents.MAP_ID, _nextMapId++);
        return stack;
    }

    public static int GetMapId(ItemStack stack)
        => stack.Get<object>(DataComponents.MAP_ID) is int id ? id : -1;
}

//EmptyMapItem an empty map, maps to vanilla net.minecraft.world.item.EmptyMapItem
//Use turns it into a filled map at the player's current position
public sealed class EmptyMapItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
    {
        var map = MapItem.Create(level, (int)player.Pos.X, (int)player.Pos.Z, 0, true, false);
        if (map.IsEmpty()) return InteractionResult.Pass;
        if (player.GameMode == NacreCraft.Game.World.Level.GameType.Creative.Id)
        {
            player.Inventory.Add(map);
            return InteractionResult.SuccessServer;
        }
        stack.Shrink(1);
        if (stack.IsEmpty()) player.SetItemInHand(hand, map);
        else player.Inventory.Add(map);
        return InteractionResult.SuccessServer;
    }
}
