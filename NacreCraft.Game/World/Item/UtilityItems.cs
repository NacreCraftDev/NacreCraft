using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level.Block.Entity;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Items;

//BoneMealItem bone meal, maps to vanilla net.minecraft.world.item.BoneMealItem
//BonemealableBlock is an empty contract, so UseOn currently passes
public sealed class BoneMealItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack) => InteractionResult.Pass;
}

//BrushItem a brush, maps to vanilla net.minecraft.world.item.BrushItem
//Brushing a BrushableBlock needs the block entity/brushable state, so only the timed use is ported
public sealed class BrushItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
        => InteractionResult.Consume;

    public int GetUseDuration(ItemStack stack, LivingEntity user) => 200;

    public ItemUseAnimation GetUseAnimation(ItemStack stack) => ItemUseAnimation.Brush;
}

//DyeItem a dye, maps to vanilla net.minecraft.world.item.DyeItem
//Sign recoloring is ported through SignApplicator; sheep/collar dyeing waits for mobs
public sealed class DyeItem(string name, DyeColor color) : Item, SignApplicator
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public DyeColor DyeColor => color;

    public bool TryApplyToSign(ServerLevel level, SignBlockEntity sign, bool isFrontText, ItemStack stack, Player player)
    {
        if (ReferenceEquals(sign.GetText(isFrontText).Color, color)) return false;
        sign.UpdateText(text => text.SetColor(color), isFrontText);
        stack.Shrink(1);
        return true;
    }
}

//HoneycombItem a honeycomb, maps to vanilla net.minecraft.world.item.HoneycombItem
//Waxing copper blocks needs the waxable block table, so UseOn passes
public sealed class HoneycombItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack) => InteractionResult.Pass;
}

//DebugStickItem a debug stick, maps to vanilla net.minecraft.world.item.DebugStickItem
//The property cycling UI is not ported; UseOn passes
public sealed class DebugStickItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack) => InteractionResult.Pass;
}

//LeadItem a lead, maps to vanilla net.minecraft.world.item.LeadItem
//LeashFenceKnotEntity is not ported, so binding to a fence returns Pass
public sealed class LeadItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack) => InteractionResult.Pass;

    public static InteractionResult BindPlayerMobs(Player player, ServerLevel level, BlockPos pos)
        => InteractionResult.Pass;
}

//BundleItem a bundle, maps to vanilla net.minecraft.world.item.BundleItem
//Contents live in the BUNDLE_CONTENTS component; insertion/removal menus are not ported
public sealed class BundleItem(string name) : Item
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public static BundleContents GetContents(ItemStack stack)
        => stack.Get<object>(DataComponents.BUNDLE_CONTENTS) as BundleContents ?? BundleContents.Empty;

    public static bool IsEmpty(ItemStack stack) => GetContents(stack).IsEmpty;
}
