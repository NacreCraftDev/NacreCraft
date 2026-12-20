using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Decoration;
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
//Binds mobs within 7 blocks that are leashed to the player onto a fence knot
public sealed class LeadItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack)
    {
        var result = BindPlayerMobs(player, level, pos);
        if (result.ConsumesAction && !player.HasInfiniteMaterials()) stack.Shrink(1);
        return result;
    }

    //InteractWithEntity attaches or detaches a leash to the interacting player, maps to Entity.interact leash logic
    public static InteractionResult InteractWithEntity(Player player, ItemStack held, LivingEntity entity)
    {
        if (entity is not Leashable leashable) return InteractionResult.Pass;
        if (ReferenceEquals(leashable.GetLeashHolder(), player))
        {
            if (player.HasInfiniteMaterials()) leashable.RemoveLeash();
            else leashable.DropLeash();
            entity.PlaySound(SoundEvents.LeadUntied, 1f, 1f);
            return InteractionResult.SuccessServer.WithoutItem();
        }
        if (held.GetItem().Id != Identifier.WithDefaultNamespace("lead")) return InteractionResult.Pass;
        if (leashable.GetLeashHolder() is Player) return InteractionResult.Pass;
        if (!leashable.CanHaveALeashAttachedTo(player)) return InteractionResult.Pass;
        if (leashable.IsLeashed()) leashable.DropLeash();
        leashable.SetLeashedTo(player, true);
        entity.PlaySound(SoundEvents.LeadTied, 1f, 1f);
        if (!player.HasInfiniteMaterials()) held.Shrink(1);
        return InteractionResult.SuccessServer;
    }

    public static InteractionResult BindPlayerMobs(Player player, ServerLevel level, BlockPos pos)
    {
        var box = new AABB(pos.X - 16, pos.Y - 16, pos.Z - 16, pos.X + 16, pos.Y + 16, pos.Z + 16);
        var mobs = level.GetEntitiesOfClass<LivingEntity>(box,
            entity => entity is Leashable leashable && ReferenceEquals(leashable.GetLeashHolder(), player));
        if (mobs.Count == 0) return InteractionResult.Pass;
        var existing = LeashFenceKnotEntity.GetKnot(level, pos);
        var knot = existing ?? LeashFenceKnotEntity.CreateKnot(level, pos);
        var anyLeashed = false;
        foreach (var entity in mobs)
        {
            if (entity is not Leashable leashable || !leashable.CanHaveALeashAttachedTo(knot)) continue;
            leashable.SetLeashedTo(knot, true);
            leashable.WhenLeashedTo(knot);
            anyLeashed = true;
        }
        if (anyLeashed)
        {
            knot.PlayPlacementSound();
            return InteractionResult.SuccessServer;
        }
        if (existing is null) knot.Discard();
        return InteractionResult.Pass;
    }
}

//BundleItem a bundle, maps to vanilla net.minecraft.world.item.BundleItem
//Contents live in the BUNDLE_CONTENTS component; using it drops stored entries over time
public sealed class BundleItem(string name) : Item, IItemBehaviour
{
    public const int UseDuration = 200;
    private const int TicksAfterFirstThrow = 10;
    private const int TicksBetweenThrows = 2;

    private static readonly SoundEvent RemoveOneSound = new(Identifier.WithDefaultNamespace("item.bundle.remove_one"));
    private static readonly SoundEvent InsertSound = new(Identifier.WithDefaultNamespace("item.bundle.insert"));
    private static readonly SoundEvent InsertFailSound = new(Identifier.WithDefaultNamespace("item.bundle.insert_fail"));
    private static readonly SoundEvent DropContentsSound = new(Identifier.WithDefaultNamespace("item.bundle.drop_contents"));

    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public static BundleContents GetContents(ItemStack stack)
        => stack.Get<object>(DataComponents.BUNDLE_CONTENTS) as BundleContents ?? BundleContents.Empty;

    public static bool IsEmpty(ItemStack stack) => GetContents(stack).IsEmpty;

    public static void ToggleSelectedItem(ItemStack stack, int selectedItem)
    {
        if (stack.Get<object>(DataComponents.BUNDLE_CONTENTS) is not BundleContents contents) return;
        var mutableBundle = new BundleContents.Mutable(contents);
        mutableBundle.ToggleSelectedItem(selectedItem);
        stack.Set<object>(DataComponents.BUNDLE_CONTENTS, mutableBundle.ToImmutable());
    }

    public static int GetSelectedItemIndex(ItemStack stack) => GetContents(stack).GetSelectedItemIndex();

    public static ItemStackTemplate? GetSelectedItem(ItemStack stack) => GetContents(stack).GetSelectedItem();

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
        => InteractionResult.Success;

    public int GetUseDuration(ItemStack stack, LivingEntity user) => UseDuration;

    public ItemUseAnimation GetUseAnimation(ItemStack stack) => ItemUseAnimation.Bundle;

    public void OnUseTick(ServerLevel level, LivingEntity user, ItemStack stack, int remainingTicks)
    {
        if (user is not Player player) return;
        var first = remainingTicks == UseDuration;
        if (first || remainingTicks < UseDuration - TicksAfterFirstThrow && remainingTicks % TicksBetweenThrows == 0)
            DropContent(level, player, stack);
    }

    private static void DropContent(ServerLevel level, Player player, ItemStack stack)
    {
        if (stack.Get<object>(DataComponents.BUNDLE_CONTENTS) is not BundleContents contents || contents.IsEmpty)
            return;
        var mutable = new BundleContents.Mutable(contents);
        var removed = mutable.RemoveOne();
        if (removed is null) return;
        stack.Set<object>(DataComponents.BUNDLE_CONTENTS, mutable.ToImmutable());
        if (player is ServerPlayer serverPlayer)
        {
            serverPlayer.Drop(removed, randomly: true, thrownFromHand: false);
            serverPlayer.AwardStat(NacreCraft.Game.Stats.Stats.ItemUsed.Get(stack.GetItem()));
        }
        PlaySound(level, player, DropContentsSound, 0.8f);
    }

    public static void PlayInsertSound(ServerLevel level, Player player)
        => PlaySound(level, player, InsertSound, 0.8f);

    public static void PlayInsertFailSound(ServerLevel level, Player player)
        => PlaySound(level, player, InsertFailSound, 1f);

    public static void PlayRemoveOneSound(ServerLevel level, Player player)
        => PlaySound(level, player, RemoveOneSound, 0.8f);

    private static void PlaySound(ServerLevel level, Player player, SoundEvent sound, float volume)
        => level.PlaySound(sound, SoundSource.Players, player.BlockPosition(), volume,
            0.8f + level.Random.NextFloat() * 0.4f);
}
