using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Network.Chat;
using NacreCraft.Network.Protocol.Login;
using NacreCraft.Registry;
using NacreCraft.Storage;
using ChatComponent = NacreCraft.Network.Chat.Component;

namespace NacreCraft.Game.World.Items;

//ShieldItem a shield, maps to vanilla net.minecraft.world.item.ShieldItem
//Using the shield raises the blocking pose; LivingEntity damage applies the block check while a ServerPlayer holds the use
public sealed class ShieldItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public override int GetDefaultMaxStackSize() => 1;

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
        => InteractionResult.Consume;

    public int GetUseDuration(ItemStack stack, LivingEntity user) => 72000;

    public ItemUseAnimation GetUseAnimation(ItemStack stack) => ItemUseAnimation.Block;

    public ItemStack FinishUsing(ServerLevel level, Player player, ItemStack stack) => stack;

    public ChatComponent GetName(ItemStack stack)
    {
        if (stack.Get<object>(DataComponents.BASE_COLOR) is DyeColor baseColor)
            return ChatComponent.Translatable(DescriptionId + "." + baseColor.Name);
        if (stack.Get<object>(DataComponents.CUSTOM_NAME) is ChatComponent custom) return custom;
        return ChatComponent.Translatable(DescriptionId);
    }
}

//NameTagItem a name tag, maps to vanilla net.minecraft.world.item.NameTagItem
//Reads the CUSTOM_NAME component and stores it on the target entity
public sealed class NameTagItem(string name) : Item
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public InteractionResult InteractLivingEntity(ItemStack stack, Player player, LivingEntity target)
    {
        if (stack.Get<object>(DataComponents.CUSTOM_NAME) is not ChatComponent nameComponent)
            return InteractionResult.Pass;
        if (!target.IsAlive()) return InteractionResult.Pass;
        target.SetCustomName(nameComponent.GetString());
        target.CustomNameVisible = true;
        if (!player.HasInfiniteMaterials()) stack.Shrink(1);
        return InteractionResult.SuccessServer;
    }
}

//SpyglassItem a spyglass, maps to vanilla net.minecraft.world.item.SpyglassItem
public sealed class SpyglassItem(string name) : Item, IItemBehaviour
{
    public const int UseDuration = 1200;
    public const float ZoomFovModifier = 0.1f;

    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public override int GetDefaultMaxStackSize() => 1;

    //Use starts the zoom action; the client-side zoom and sounds are not ported
    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
        => InteractionResult.Consume;

    public int GetUseDuration(ItemStack stack, LivingEntity user) => UseDuration;
}

//ShearsItem shears, maps to vanilla net.minecraft.world.item.ShearsItem
public sealed class ShearsItem(string name) : Item, IItemBehaviour
{
    private DataComponentMap? _components;
    public override Identifier Id => Identifier.WithDefaultNamespace(name);
    public override int GetDefaultMaxStackSize() => 1;
    public override DataComponentMap Components
        => _components ??= DataComponentMap.Builder().Set<object>(DataComponents.MAX_DAMAGE, 238).Build();

    //CreateToolProperties the cobweb/plant mining rules, maps to vanilla createToolProperties
    public static Tool CreateToolProperties() => new(Array.Empty<Tool.Rule>(), 1f, 1, true);

    //UseOn trims a growing plant head to its max-age state and damages the shears, maps to vanilla ShearsItem.useOn
    public InteractionResult UseOn(ServerLevel level, Player player, NacreCraft.Primitives.BlockPos pos,
        NacreCraft.Primitives.Direction face, InteractionHand hand, ItemStack stack)
    {
        if (level.GetBlockState(pos) is not { } state
            || state.Owner is not GrowingPlantHeadBlock plant
            || plant.IsMaxAge(state)) return InteractionResult.Pass;
        level.PlaySound(SoundEvents.GrowingPlantCrop, SoundSource.Blocks, pos, 1f, 1f);
        var next = plant.GetMaxAgeState(state);
        level.SetBlock(pos, next, NacreCraft.Storage.Updates.BlockUpdateFlags.All);
        level.GameEvent(player, GameEvent.BlockChange, pos);
        ItemUtils.HurtAndBreak(stack, 1, player);
        return InteractionResult.SuccessServer;
    }
}

//InstrumentItem a goat horn, maps to vanilla net.minecraft.world.item.InstrumentItem
public sealed class InstrumentItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public override int GetDefaultMaxStackSize() => 1;

    //Create builds a stack carrying the instrument component, maps to vanilla create
    public static ItemStack Create(Item item, Holder<NacreCraft.Registry.Instrument> instrument)
    {
        var stack = new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
        stack.Set(DataComponents.INSTRUMENT, new InstrumentComponent(instrument));
        return stack;
    }

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
        => GetInstrument(stack).IsPresent ? InteractionResult.Consume : InteractionResult.Fail;

    public int GetUseDuration(ItemStack stack, LivingEntity user)
    {
        var instrument = GetInstrument(stack);
        return instrument.IsPresent && instrument.Get().Value is Instruments.Definition definition
            ? (int)(definition.Duration * 20f)
            : 0;
    }

    public ItemUseAnimation GetUseAnimation(ItemStack stack) => ItemUseAnimation.TootHorn;

    private static NacreCraft.Codec.Optional<Holder<NacreCraft.Registry.Instrument>> GetInstrument(ItemStack stack)
        => stack.Get<object>(DataComponents.INSTRUMENT) is InstrumentComponent component
            ? NacreCraft.Codec.Optional<Holder<NacreCraft.Registry.Instrument>>.Of(component.Instrument)
            : NacreCraft.Codec.Optional<Holder<NacreCraft.Registry.Instrument>>.Empty();
}
