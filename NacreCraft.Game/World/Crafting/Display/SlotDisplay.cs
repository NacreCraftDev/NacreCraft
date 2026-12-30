using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Network;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Crafting.Display;

//SlotDisplayType slot display type descriptor, maps to vanilla net.minecraft.world.item.crafting.display.SlotDisplay.Type
//Each built-in display kind owns a registry id and the payload codec used inside the SlotDisplay dispatch stream
public sealed class SlotDisplayType : NacreCraft.Registry.SlotDisplayType<object>
{
    private readonly Action<RegistryFriendlyByteBuf, SlotDisplay> _encode;
    private readonly Func<RegistryFriendlyByteBuf, SlotDisplay> _decode;

    public SlotDisplayType(Identifier id, Action<RegistryFriendlyByteBuf, SlotDisplay> encode,
        Func<RegistryFriendlyByteBuf, SlotDisplay> decode)
    {
        Id = id;
        _encode = encode;
        _decode = decode;
    }

    public Identifier Id { get; }

    public void Encode(RegistryFriendlyByteBuf buf, SlotDisplay display) => _encode(buf, display);

    public SlotDisplay Decode(RegistryFriendlyByteBuf buf) => _decode(buf);

    public override string ToString() => Id.ToString();
}

//SlotDisplay what an ingredient or result looks like in the recipe book, maps to vanilla SlotDisplay
public abstract class SlotDisplay
{
    public static readonly StreamCodec<RegistryFriendlyByteBuf, SlotDisplay> StreamCodec = new SlotDisplayStreamCodec();

    public abstract SlotDisplayType Type { get; }

    //ResolveForStacks lists the concrete stacks this display can show
    public virtual IEnumerable<ItemStack> ResolveForStacks() => Array.Empty<ItemStack>();

    //ResolveForFirstStack first concrete stack or empty
    public ItemStack ResolveForFirstStack()
    {
        foreach (var stack in ResolveForStacks()) return stack;
        return ItemStack.Empty;
    }

    //Empty displays nothing
    public sealed class Empty : SlotDisplay
    {
        public static readonly Empty Instance = new();

        public static readonly SlotDisplayType DisplayType = new(
            Identifier.WithDefaultNamespace("empty"),
            (_, _) => { },
            _ => Instance);

        private Empty()
        {
        }

        public override SlotDisplayType Type => DisplayType;

        public override string ToString() => "<empty>";
    }

    //AnyFuel represents any furnace fuel
    public sealed class AnyFuel : SlotDisplay
    {
        public static readonly AnyFuel Instance = new();

        public static readonly SlotDisplayType DisplayType = new(
            Identifier.WithDefaultNamespace("any_fuel"),
            (_, _) => { },
            _ => Instance);

        private AnyFuel()
        {
        }

        public override SlotDisplayType Type => DisplayType;

        public override string ToString() => "<any fuel>";
    }

    //WithAnyPotion substitutes every potion into the wrapped display
    public sealed class WithAnyPotion : SlotDisplay
    {
        public static readonly SlotDisplayType DisplayType = new(
            Identifier.WithDefaultNamespace("with_any_potion"),
            (buf, display) => StreamCodec.Encode(buf, ((WithAnyPotion)display).Display),
            buf => new WithAnyPotion(StreamCodec.Decode(buf)));

        public WithAnyPotion(SlotDisplay display) => Display = display;

        public SlotDisplay Display { get; }

        public override SlotDisplayType Type => DisplayType;

        public override IEnumerable<ItemStack> ResolveForStacks() => Display.ResolveForStacks();
    }

    //OnlyWithComponent keeps only stacks carrying the given component
    public sealed class OnlyWithComponent : SlotDisplay
    {
        public static readonly SlotDisplayType DisplayType = new(
            Identifier.WithDefaultNamespace("only_with_component"),
            (buf, display) =>
            {
                var only = (OnlyWithComponent)display;
                StreamCodec.Encode(buf, only.Source);
                buf.WriteVarInt(BuiltInRegistries.DATA_COMPONENT_TYPE.GetIdOrThrow(only.Component));
            },
            buf =>
            {
                var source = StreamCodec.Decode(buf);
                var component = (DataComponentType<object>)BuiltInRegistries.DATA_COMPONENT_TYPE.ByIdOrThrow(buf.ReadVarInt());
                return new OnlyWithComponent(source, component);
            });

        public OnlyWithComponent(SlotDisplay source, DataComponentType<object> component)
        {
            Source = source;
            Component = component;
        }

        public SlotDisplay Source { get; }
        public DataComponentType<object> Component { get; }

        public override SlotDisplayType Type => DisplayType;

        public override IEnumerable<ItemStack> ResolveForStacks()
            => Source.ResolveForStacks().Where(stack => stack.Has(Component));
    }

    //ItemSlotDisplay shows a single item with its default components
    public sealed class ItemSlotDisplay : SlotDisplay
    {
        public static readonly SlotDisplayType DisplayType = new(
            Identifier.WithDefaultNamespace("item"),
            (buf, display) => ItemCodecs.StreamCodec.Encode(buf, ((ItemSlotDisplay)display).Item),
            buf => new ItemSlotDisplay(ItemCodecs.StreamCodec.Decode(buf)));

        public ItemSlotDisplay(Holder<Item> item) => Item = item;

        public ItemSlotDisplay(Item item) : this(item.BuiltInRegistryHolder)
        {
        }

        public Holder<Item> Item { get; }

        public override SlotDisplayType Type => DisplayType;

        public override IEnumerable<ItemStack> ResolveForStacks()
            => new[] { new ItemStack(Item, 1, DataComponentPatch.Empty) };
    }

    //ItemStackSlotDisplay shows a full stack template including components
    public sealed class ItemStackSlotDisplay : SlotDisplay
    {
        public static readonly SlotDisplayType DisplayType = new(
            Identifier.WithDefaultNamespace("item_stack"),
            (buf, display) => ItemStackTemplate.StreamCodec.Encode(buf, ((ItemStackSlotDisplay)display).Stack),
            buf => new ItemStackSlotDisplay(ItemStackTemplate.StreamCodec.Decode(buf)));

        public ItemStackSlotDisplay(ItemStackTemplate stack) => Stack = stack;

        public ItemStackSlotDisplay(ItemStack stack) : this(ItemStackTemplateExtensions.FromNonEmptyStack(stack))
        {
        }

        public ItemStackTemplate Stack { get; }

        public override SlotDisplayType Type => DisplayType;

        public override IEnumerable<ItemStack> ResolveForStacks()
            => new[] { Stack.Create() };
    }

    //TagSlotDisplay shows every item in an item tag
    public sealed class TagSlotDisplay : SlotDisplay
    {
        public static readonly SlotDisplayType DisplayType = new(
            Identifier.WithDefaultNamespace("tag"),
            (buf, display) => buf.WriteIdentifier(((TagSlotDisplay)display).Tag.Location),
            buf => new TagSlotDisplay(TagKey<Item>.Create(Registries.ITEM, buf.ReadIdentifier())));

        public TagSlotDisplay(TagKey<Item> tag) => Tag = tag;

        public TagKey<Item> Tag { get; }

        public override SlotDisplayType Type => DisplayType;

        public override IEnumerable<ItemStack> ResolveForStacks()
        {
            var set = BuiltInRegistries.ITEM.Get(Tag);
            if (set is null || !set.IsBound) return Array.Empty<ItemStack>();
            var stacks = new List<ItemStack>(set.Size);
            foreach (var holder in set)
            {
                if (!holder.IsBound()) continue;
                stacks.Add(new ItemStack(holder, 1, DataComponentPatch.Empty));
            }
            return stacks;
        }
    }

    //DyedSlotDemo combines a dye display and a target display
    public sealed class DyedSlotDemo : SlotDisplay
    {
        public static readonly SlotDisplayType DisplayType = new(
            Identifier.WithDefaultNamespace("dyed"),
            (buf, display) =>
            {
                var dyed = (DyedSlotDemo)display;
                StreamCodec.Encode(buf, dyed.Dye);
                StreamCodec.Encode(buf, dyed.Target);
            },
            buf =>
            {
                var dye = StreamCodec.Decode(buf);
                var target = StreamCodec.Decode(buf);
                return new DyedSlotDemo(dye, target);
            });

        public DyedSlotDemo(SlotDisplay dye, SlotDisplay target)
        {
            Dye = dye;
            Target = target;
        }

        public SlotDisplay Dye { get; }
        public SlotDisplay Target { get; }

        public override SlotDisplayType Type => DisplayType;

        public override IEnumerable<ItemStack> ResolveForStacks() => Target.ResolveForStacks();
    }

    //SmithingTrimDemoSlotDisplay shows a base item with a trim material and pattern applied
    public sealed class SmithingTrimDemoSlotDisplay : SlotDisplay
    {
        private static readonly StreamCodec<RegistryFriendlyByteBuf, Holder<TrimPattern>> PatternCodec =
            ByteBufCodecs.Holder(Registries.TRIM_PATTERN);

        public static readonly SlotDisplayType DisplayType = new(
            Identifier.WithDefaultNamespace("smithing_trim"),
            (buf, display) =>
            {
                var trim = (SmithingTrimDemoSlotDisplay)display;
                StreamCodec.Encode(buf, trim.Base);
                StreamCodec.Encode(buf, trim.Material);
                PatternCodec.Encode(buf, trim.Pattern);
            },
            buf =>
            {
                var @base = StreamCodec.Decode(buf);
                var material = StreamCodec.Decode(buf);
                var pattern = PatternCodec.Decode(buf);
                return new SmithingTrimDemoSlotDisplay(@base, material, pattern);
            });

        public SmithingTrimDemoSlotDisplay(SlotDisplay @base, SlotDisplay material, Holder<TrimPattern> pattern)
        {
            Base = @base;
            Material = material;
            Pattern = pattern;
        }

        public SlotDisplay Base { get; }
        public SlotDisplay Material { get; }
        public Holder<TrimPattern> Pattern { get; }

        public override SlotDisplayType Type => DisplayType;

        public override IEnumerable<ItemStack> ResolveForStacks() => Base.ResolveForStacks();
    }

    //WithRemainder pairs an input display with the container item it leaves behind
    public sealed class WithRemainder : SlotDisplay
    {
        public static readonly SlotDisplayType DisplayType = new(
            Identifier.WithDefaultNamespace("with_remainder"),
            (buf, display) =>
            {
                var remainder = (WithRemainder)display;
                StreamCodec.Encode(buf, remainder.Input);
                StreamCodec.Encode(buf, remainder.Remainder);
            },
            buf =>
            {
                var input = StreamCodec.Decode(buf);
                var remainder = StreamCodec.Decode(buf);
                return new WithRemainder(input, remainder);
            });

        public WithRemainder(SlotDisplay input, SlotDisplay remainder)
        {
            Input = input;
            Remainder = remainder;
        }

        public SlotDisplay Input { get; }
        public SlotDisplay Remainder { get; }

        public override SlotDisplayType Type => DisplayType;

        public override IEnumerable<ItemStack> ResolveForStacks() => Input.ResolveForStacks();
    }

    //Composite shows the combined contents of several displays
    public sealed class Composite : SlotDisplay
    {
        public static readonly SlotDisplayType DisplayType = new(
            Identifier.WithDefaultNamespace("composite"),
            (buf, display) =>
            {
                var list = ((Composite)display).Contents;
                buf.WriteVarInt(list.Count);
                foreach (var child in list) StreamCodec.Encode(buf, child);
            },
            buf =>
            {
                var count = buf.ReadVarInt();
                if (count < 0) throw new InvalidOperationException($"Invalid slot display list size {count}");
                var list = new List<SlotDisplay>(Math.Min(count, 65536));
                for (var i = 0; i < count; i++) list.Add(StreamCodec.Decode(buf));
                return new Composite(list);
            });

        public Composite(IReadOnlyList<SlotDisplay> contents) => Contents = contents;

        public IReadOnlyList<SlotDisplay> Contents { get; }

        public override SlotDisplayType Type => DisplayType;

        public override IEnumerable<ItemStack> ResolveForStacks()
        {
            var result = new List<ItemStack>();
            foreach (var child in Contents) result.AddRange(child.ResolveForStacks());
            return result;
        }
    }

    //ItemDisplayResult convenience for wrapping a recipe result stack
    public static SlotDisplay OfStack(ItemStack stack)
        => stack.IsEmpty() ? Empty.Instance : new ItemStackSlotDisplay(ItemStackTemplateExtensions.FromNonEmptyStack(stack));

    //OfIngredient ingredient display matching vanilla Ingredient.display
    public static SlotDisplay OfIngredient(Ingredient ingredient)
    {
        if (ingredient.IsEmpty) return Empty.Instance;
        if (ingredient.Values.UnwrapKey() is { } tag) return new TagSlotDisplay(tag);
        var children = new List<SlotDisplay>(ingredient.Values.Size);
        for (var i = 0; i < ingredient.Values.Size; i++)
        {
            var holder = ingredient.Values.Get(i);
            var itemDisplay = new ItemSlotDisplay(holder);
            if (holder.Value.CraftingRemainder is { } remainder)
                children.Add(new WithRemainder(itemDisplay, OfStack(new ItemStack(remainder.BuiltInRegistryHolder, 1, DataComponentPatch.Empty))));
            else
                children.Add(itemDisplay);
        }
        return new Composite(children);
    }

    //OfOptionalIngredient optional ingredient display, empty displays Empty
    public static SlotDisplay OfOptionalIngredient(NacreCraft.Codec.Optional<Ingredient> ingredient)
        => ingredient.IsPresent ? OfIngredient(ingredient.Get()) : Empty.Instance;
}

//SlotDisplayStreamCodec dispatches on the slot display type registry id, maps to vanilla SlotDisplay.STREAM_CODEC
internal sealed class SlotDisplayStreamCodec : StreamCodec<RegistryFriendlyByteBuf, SlotDisplay>
{
    public SlotDisplay Decode(RegistryFriendlyByteBuf buf)
    {
        var typeId = buf.ReadVarInt();
        var type = buf.Lookup(Registries.SLOT_DISPLAY).ByIdOrThrow(typeId);
        if (type is not SlotDisplayType displayType)
            throw new InvalidOperationException($"Unknown slot display type id {typeId}");
        return displayType.Decode(buf);
    }

    public void Encode(RegistryFriendlyByteBuf buf, SlotDisplay value)
    {
        var registry = buf.Lookup(Registries.SLOT_DISPLAY);
        buf.WriteVarInt(registry.GetIdOrThrow(value.Type));
        value.Type.Encode(buf, value);
    }
}

//SlotDisplays registration of the built-in slot display types in vanilla order, maps to vanilla SlotDisplays
public static class SlotDisplays
{
    private static bool _registered;

    public static void Bootstrap()
    {
        if (_registered) return;
        _registered = true;
        //Registration order matches vanilla SlotDisplays.bootstrap so registry ids line up
        Register(SlotDisplay.Empty.DisplayType);
        Register(SlotDisplay.AnyFuel.DisplayType);
        Register(SlotDisplay.WithAnyPotion.DisplayType);
        Register(SlotDisplay.OnlyWithComponent.DisplayType);
        Register(SlotDisplay.ItemSlotDisplay.DisplayType);
        Register(SlotDisplay.ItemStackSlotDisplay.DisplayType);
        Register(SlotDisplay.TagSlotDisplay.DisplayType);
        Register(SlotDisplay.DyedSlotDemo.DisplayType);
        Register(SlotDisplay.SmithingTrimDemoSlotDisplay.DisplayType);
        Register(SlotDisplay.WithRemainder.DisplayType);
        Register(SlotDisplay.Composite.DisplayType);
    }

    private static void Register(SlotDisplayType type)
    {
        if (BuiltInRegistries.SLOT_DISPLAY.ContainsKey(type.Id)) return;
        Registry<NacreCraft.Registry.SlotDisplayType<object>>.Register(BuiltInRegistries.SLOT_DISPLAY, type.Id, type);
    }
}
