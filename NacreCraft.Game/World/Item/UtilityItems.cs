using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Advancements.Triggers;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Decoration;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Particle;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Level.Block.Entity;
using NacreCraft.Registry.State;
using NacreCraft.Network.Chat;
using ChatComponent = NacreCraft.Network.Chat.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;

namespace NacreCraft.Game.World.Items;

//BoneMealItem bone meal, maps to vanilla net.minecraft.world.item.BoneMealItem
//UseOn grows the clicked bonemealable block or fertilizes water plants behind a sturdy face
public sealed class BoneMealItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack)
    {
        if (level.GetBlockState(pos) is not { } state) return InteractionResult.Pass;
        if (state.Owner is BonemealableBlock bonemeal
            && bonemeal.IsValidBonemealTarget(level, pos, state))
        {
            if (bonemeal.IsBonemealSuccess(level, level.Random, pos, state))
                bonemeal.PerformBonemeal(level, level.Random, pos, state);
            if (!player.HasInfiniteMaterials()) stack.Shrink(1);
            if (player is ServerPlayer serverPlayer)
                CriteriaTriggers.ItemUsedOnBlock.Trigger(serverPlayer, pos, stack);
            level.LevelEvent(1505, pos, 15);
            return InteractionResult.SuccessServer;
        }
        var relative = pos.Offset(face);
        if (state.Owner is BlockBehaviour behaviour
            && behaviour.IsFaceSturdy(level, pos, state, face)
            && GrowWaterPlant(level, relative, face))
        {
            if (!player.HasInfiniteMaterials()) stack.Shrink(1);
            if (player is ServerPlayer serverPlayer)
                CriteriaTriggers.ItemUsedOnBlock.Trigger(serverPlayer, relative, stack);
            level.LevelEvent(1505, relative, 15);
            return InteractionResult.SuccessServer;
        }
        return InteractionResult.Pass;
    }

    //GrowWaterPlant spreads seagrass through a water source, maps to the vanilla water plant growth branch
    public static bool GrowWaterPlant(ServerLevel level, BlockPos pos, Direction? clickedFace)
    {
        if (level.GetBlockState(pos) is not { } state
            || !ReferenceEquals(state.Owner, Blocks.WATER)
            || !level.GetFluidState(pos).IsSource) return false;
        if (!Blocks.TryGetBlock("seagrass", out var seagrass)) return false;
        var random = level.Random;
        for (var i = 0; i < 128; i++)
        {
            var testPos = pos;
            var valid = true;
            for (var j = 0; j < i / 16; j++)
            {
                testPos = testPos.Offset(random.NextInt(3) - 1,
                    (random.NextInt(3) - 1) * random.NextInt(3) / 2, random.NextInt(3) - 1);
                if (level.GetBlockState(testPos) is { } occupied
                    && !ReferenceEquals(occupied.Owner, Blocks.WATER) && !occupied.IsAir)
                {
                    valid = false;
                    break;
                }
            }
            if (!valid) continue;
            var targetState = level.GetBlockState(testPos);
            if (targetState is not { } cell || !ReferenceEquals(cell.Owner, Blocks.WATER)
                || !level.GetFluidState(testPos).IsSource) continue;
            var plantState = seagrass.DefaultBlockState;
            if (plantState.Owner is BlockBehaviour plantBehaviour
                && !plantBehaviour.CanSurvive(level, testPos, plantState)) continue;
            level.SetBlock(testPos, plantState, BlockUpdateFlags.All);
        }
        return true;
    }
}

//BrushItem a brush, maps to vanilla net.minecraft.world.item.BrushItem
//Right-clicking while aiming at a block starts a 200-tick use action; every fifth animation tick brushes the targeted block entity
public sealed class BrushItem(string name) : Item, IItemBehaviour
{
    public const int AnimationDuration = 10;
    private const int UseDuration = 200;

    private DataComponentMap? _components;

    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public override int GetDefaultMaxStackSize() => 1;

    public override DataComponentMap Components
        => _components ??= DataComponentMap.Builder().Set<object>(DataComponents.MAX_DAMAGE, 64).Build();

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
        => InteractionResult.Pass;

    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack)
    {
        if (CalculateHitResult(level, player) is null) return InteractionResult.Pass;
        if (player is not ServerPlayer serverPlayer) return InteractionResult.Pass;
        serverPlayer.StartUsingItem(hand);
        return InteractionResult.Consume;
    }

    public int GetUseDuration(ItemStack stack, LivingEntity user) => UseDuration;

    public ItemUseAnimation GetUseAnimation(ItemStack stack) => ItemUseAnimation.Brush;

    public void OnUseTick(ServerLevel level, LivingEntity user, ItemStack stack, int remainingTicks)
    {
        if (remainingTicks < 0 || user is not Player player) return;
        if (CalculateHitResult(level, player) is not { } blockHit)
        {
            if (player is ServerPlayer serverPlayer) serverPlayer.StopUsingItem();
            return;
        }
        var elapsedTicks = GetUseDuration(stack, user) - remainingTicks + 1;
        if (elapsedTicks % AnimationDuration != 5) return;
        var pos = blockHit.BlockPos;
        if (level.GetBlockState(pos) is not { } state) return;
        var brushSound = state.Owner is BrushableBlock brushable
            ? brushable.GetBrushSound()
            : SoundEvents.BrushGeneric;
        level.PlaySound(brushSound, SoundSource.Blocks, pos, 1.0f, 1.0f);
        var particleCount = level.Random.NextInt(7, 12);
        level.SendParticles(new BlockParticleOption(ParticleTypes.Block, state), blockHit.Location,
            Vec3.Zero, 0.1f, particleCount);
        if (level.GetBlockEntity<BrushableBlockEntity>(pos) is { } entity
            && entity.Brush(level.GameTime, level, user, blockHit.Direction, stack))
        {
            ItemUtils.HurtAndBreak(stack, 1, player);
        }
    }

    //CalculateHitResult raycasts the player's view for the block interaction range, maps to vanilla calculateHitResult
    private static BlockHitResult? CalculateHitResult(ServerLevel level, Player player)
    {
        var from = player.GetEyePosition();
        var reach = player.GetAttributeValue(EntityAttributes.BlockInteractionRange);
        var view = player.GetViewVector(1f);
        return ServerBlockRaycast.Clip(level, from, from.Add(view.Multiply(reach)));
    }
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
//UseOn waxes a copper block through its waxed counterpart and preserves matching block state properties
public sealed class HoneycombItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack)
    {
        if (level.GetBlockState(pos) is not { } state) return InteractionResult.Pass;
        var path = state.Owner.Id.Path;
        if (path.StartsWith("waxed_", StringComparison.Ordinal)
            || !Blocks.TryGetBlock("waxed_" + path, out var waxedBlock)) return InteractionResult.Pass;
        if (state.Owner is not WeatheringCopper
            && path is not ("copper_block" or "cut_copper" or "chiseled_copper" or "copper_grate"
                or "copper_bulb" or "copper_door" or "copper_trapdoor" or "copper_bars" or "copper_chain"
                or "copper_lantern" or "copper_chest" or "copper_golem_statue" or "lightning_rod"))
            return InteractionResult.Pass;
        var waxedState = AxeItem.CopyMatchingProperties(state, waxedBlock.DefaultBlockState);
        if (player is ServerPlayer serverPlayer)
            CriteriaTriggers.ItemUsedOnBlock.Trigger(serverPlayer, pos, stack);
        stack.Shrink(1);
        level.SetBlock(pos, waxedState, BlockUpdateFlags.All);
        level.GameEvent(player, GameEvent.BlockChange, pos);
        level.LevelEvent(3003, pos, 0);
        return InteractionResult.SuccessServer;
    }
}

//DebugStickItem a debug stick, maps to vanilla net.minecraft.world.item.DebugStickItem
//UseOn cycles the selected block-state property for game masters, updating DEBUG_STICK_STATE and showing overlay messages
public sealed class DebugStickItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);
    public override int GetDefaultMaxStackSize() => 1;

    public InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack)
    {
        if (player is not ServerPlayer serverPlayer
            || !serverPlayer.HasPermissions((int)PermissionLevel.Gamemasters)) return InteractionResult.Fail;
        if (level.GetBlockState(pos) is not { } state) return InteractionResult.Pass;
        if (state.Owner is not BlockBehaviour behaviour) return InteractionResult.Fail;
        var properties = behaviour.StateDefinition.Properties;
        if (properties.Count == 0)
        {
            serverPlayer.SendOverlayMessage(ChatComponent.Translatable("debugstick.empty",
                ChatComponent.Literal(state.Owner.Id.ToString())));
            return InteractionResult.Fail;
        }
        var holder = BuiltInRegistries.BLOCK.WrapAsHolder(state.Owner);
        var debugState = stack.Get<object>(DataComponents.DEBUG_STICK_STATE) as DebugStickState
                         ?? DebugStickState.Empty;
        var propertyName = debugState.GetPropertyName(holder);
        var property = propertyName is not null
            ? properties.FirstOrDefault(p => p.Name == propertyName)
            : null;
        property ??= properties.First();
        if (player.IsSecondaryUseActive())
        {
            var selected = SelectProperty(properties, property, true);
            stack.Set(DataComponents.DEBUG_STICK_STATE, debugState.With(holder, selected));
            serverPlayer.SendOverlayMessage(ChatComponent.Translatable("debugstick.select", selected.Name,
                FormatProperty(state, selected)));
            return InteractionResult.SuccessServer;
        }
        var current = state.GetValues().FirstOrDefault(v => v.Property.Name == property.Name)?.Value;
        if (current is null) return InteractionResult.Fail;
        var next = GetRelative(property.PossibleValuesAsObjects, current, false);
        if (next is null) return InteractionResult.Fail;
        var newState = state.SetValue(property, next);
        if (player is ServerPlayer sp2)
            CriteriaTriggers.ItemUsedOnBlock.Trigger(sp2, pos, stack);
        level.SetBlock(pos, newState, BlockUpdateFlags.All);
        level.GameEvent(player, GameEvent.BlockChange, pos);
        stack.Set(DataComponents.DEBUG_STICK_STATE, debugState.With(holder, property));
        serverPlayer.SendOverlayMessage(ChatComponent.Translatable("debugstick.update", property.Name,
            property.GetNameForValue(next)));
        return InteractionResult.SuccessServer;
    }

    private static PropertyBase SelectProperty(IReadOnlyCollection<PropertyBase> properties,
        PropertyBase current, bool backward)
    {
        var list = properties.ToList();
        var index = list.FindIndex(p => p.Name == current.Name);
        if (index < 0) index = 0;
        return list[(index + (backward ? -1 + list.Count : 1)) % list.Count];
    }

    private static object? GetRelative(IReadOnlyList<object> values, object current, bool backward)
    {
        if (values.Count == 0) return null;
        var index = -1;
        for (var i = 0; i < values.Count; i++)
            if (Equals(values[i], current)) { index = i; break; }
        if (index < 0) index = 0;
        return values[(index + (backward ? -1 + values.Count : 1)) % values.Count];
    }

    private static string FormatProperty(BlockState state, PropertyBase property)
    {
        var value = state.GetValues().FirstOrDefault(v => v.Property.Name == property.Name)?.Value;
        return value is null ? string.Empty : property.GetNameForValue(value);
    }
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
    public override int GetDefaultMaxStackSize() => 1;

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
