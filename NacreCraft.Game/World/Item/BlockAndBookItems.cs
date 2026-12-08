using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Items;

//DoubleHighBlockItem a block item occupying two vertical cells, maps to vanilla net.minecraft.world.item.DoubleHighBlockItem
//The upper half placement is handled by the block's placement context, which is not ported; the item keeps the block binding
public sealed class DoubleHighBlockItem(string name, NacreCraft.Registry.Block placedBlock) : BlockItem(name, placedBlock);

//StandingAndWallBlockItem a block item with a wall variant, maps to vanilla net.minecraft.world.item.StandingAndWallBlockItem
public sealed class StandingAndWallBlockItem(string name, NacreCraft.Registry.Block standingBlock,
    NacreCraft.Registry.Block wallBlock) : BlockItem(name, standingBlock)
{
    public NacreCraft.Registry.Block WallVariant => wallBlock;
}

//SignItem a sign block item, maps to vanilla net.minecraft.world.item.SignItem
//Sign text editing waits for SignBlockEntity/SignText
public sealed class SignItem(string name, NacreCraft.Registry.Block signBlock) : BlockItem(name, signBlock);

//HangingSignItem a hanging sign block item, maps to vanilla net.minecraft.world.item.HangingSignItem
public sealed class HangingSignItem(string name, NacreCraft.Registry.Block ceilingBlock,
    NacreCraft.Registry.Block wallBlock) : BlockItem(name, ceilingBlock)
{
    public NacreCraft.Registry.Block WallVariant => wallBlock;
}

//ScaffoldingBlockItem a scaffolding block item, maps to vanilla net.minecraft.world.item.ScaffoldingBlockItem
//The distance/placement side logic belongs to the block
public sealed class ScaffoldingBlockItem(string name, NacreCraft.Registry.Block placedBlock) : BlockItem(name, placedBlock);

//PlaceOnWaterBlockItem a block item placed directly on water, maps to vanilla net.minecraft.world.item.PlaceOnWaterBlockItem
public sealed class PlaceOnWaterBlockItem(string name, NacreCraft.Registry.Block placedBlock) : BlockItem(name, placedBlock);

//WritableBookItem a book and quill, maps to vanilla net.minecraft.world.item.WritableBookItem
//openItemGui is not ported, so Use only consumes the action server-side
public sealed class WritableBookItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
        => InteractionResult.SuccessServer;
}

//WrittenBookItem a written book, maps to vanilla net.minecraft.world.item.WrittenBookItem
public sealed class WrittenBookItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
        => InteractionResult.SuccessServer;
}

//KnowledgeBookItem a knowledge book, maps to vanilla net.minecraft.world.item.KnowledgeBookItem
//Recipe unlocking is not ported, so Use succeeds without granting recipes
public sealed class KnowledgeBookItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
        => InteractionResult.Consume;
}
