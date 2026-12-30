using NacreCraft.Codec;
using NacreCraft.Game.World.Items;
using NacreCraft.Network;

namespace NacreCraft.Game.World.Items.Component;

//ItemContainerContents item container contents, at most 256 slots with empty gaps preserved
//Maps to vanilla net.minecraft.world.item.component.ItemContainerContents
public sealed class ItemContainerContents : IEquatable<ItemContainerContents>
{
    //Slots slot limit, maps to vanilla SLOTS
    public const int Slots = 256;

    //Empty empty container, maps to vanilla EMPTY
    public static readonly ItemContainerContents Empty = new(Array.Empty<ItemStackTemplate>());

    private readonly IReadOnlyList<ItemStackTemplate?> _slots;
    private readonly ItemStackTemplate[] _nonEmptyItems;

    //SlotTag persisted slot entry: slot index plus non-empty item template, maps to vanilla Slot
    private sealed record SlotTag(int Slot, ItemStackTemplate Item)
    {
        public static readonly Codec<SlotTag> Codec = RecordCodecBuilder.Of2(
            NacreCraft.Util.ExtraCodecs.IntRange(0, Slots - 1).FieldOf("slot")
                .ForGetter((SlotTag value) => value.Slot),
            ItemStackTemplate.PersistentCodec.FieldOf("item")
                .ForGetter((SlotTag value) => value.Item),
            (slot, item) => new SlotTag(slot, item));
    }

    //Codec persistence codec, a list of non-empty slot entries, maps to vanilla CODEC
    public static readonly Codec<ItemContainerContents> Codec = SlotTag.Codec.ListOf().ComapFlatMap(
        slots => slots.Count > Slots
            ? DataResult<ItemContainerContents>.Error(() => $"container contents exceed {Slots} entries")
            : DataResult<ItemContainerContents>.Success(FromSlots(slots.Select(entry => (entry.Slot, entry.Item)))),
        contents => contents.AsSlots().ToList());

    //StreamCodec network codec, writes optional templates per slot, maps to vanilla STREAM_CODEC
    public static readonly StreamCodec<RegistryFriendlyByteBuf, ItemContainerContents> StreamCodec =
        new ItemContainerContentsStreamCodec();

    //Constructor accepts the compact non-empty template list, maps to building contents without gaps
    public ItemContainerContents(IReadOnlyList<ItemStackTemplate> items)
        : this(BuildSlots(items, items.Count), true)
    {
    }

    private ItemContainerContents(IReadOnlyList<ItemStackTemplate?> slots, bool raw)
    {
        if (slots.Count > Slots)
            throw new ArgumentException($"container contents exceed {Slots} entries");
        _slots = slots;
        var nonEmpty = new List<ItemStackTemplate>(slots.Count);
        foreach (var slot in slots)
            if (slot is not null)
                nonEmpty.Add(slot);
        _nonEmptyItems = nonEmpty.ToArray();
    }

    private static IReadOnlyList<ItemStackTemplate?> BuildSlots(IReadOnlyList<ItemStackTemplate> items, int size)
    {
        var slots = new ItemStackTemplate?[size];
        for (var i = 0; i < size; i++) slots[i] = items[i];
        return slots;
    }

    //Slots the optional template per slot, empty slots stay null, maps to vanilla items
    public IReadOnlyList<ItemStackTemplate?> SlotContents => _slots;

    //Items compact non-empty item list kept for existing callers
    public IReadOnlyList<ItemStackTemplate> Items => _nonEmptyItems;

    //FromSlots builds contents from explicit slot entries, only slots up to the highest index are stored
    public static ItemContainerContents FromSlots(IEnumerable<(int Slot, ItemStackTemplate Item)> entries)
    {
        var list = new List<(int Slot, ItemStackTemplate Item)>();
        var highest = -1;
        foreach (var entry in entries)
        {
            if (entry.Slot < 0 || entry.Slot >= Slots)
                throw new ArgumentOutOfRangeException(nameof(entries), $"slot {entry.Slot} is outside 0..{Slots - 1}");
            list.Add(entry);
            if (entry.Slot > highest) highest = entry.Slot;
        }
        if (highest < 0) return new ItemContainerContents(Array.Empty<ItemStackTemplate>());
        var slots = new ItemStackTemplate?[highest + 1];
        foreach (var entry in list) slots[entry.Slot] = entry.Item;
        return new ItemContainerContents(slots, true);
    }

    //FromItems builds slot contents matching vanilla fromItems, keeping gaps up to the last non-empty stack
    public static ItemContainerContents FromItems(IReadOnlyList<ItemStack> itemStacks)
    {
        if (itemStacks.Count > Slots)
            throw new ArgumentException($"container contents exceed {Slots} entries");
        var lastNonEmpty = -1;
        for (var i = itemStacks.Count - 1; i >= 0; i--)
            if (!itemStacks[i].IsEmpty())
            {
                lastNonEmpty = i;
                break;
            }
        if (lastNonEmpty < 0) return new ItemContainerContents(Array.Empty<ItemStackTemplate>());
        var slots = new ItemStackTemplate?[lastNonEmpty + 1];
        for (var i = 0; i <= lastNonEmpty; i++)
            if (!itemStacks[i].IsEmpty())
                slots[i] = ItemStackTemplateExtensions.FromNonEmptyStack(itemStacks[i]);
        return new ItemContainerContents(slots, true);
    }

    //AllItemsCopyStream materializes every slot including empty stacks, maps to vanilla allItemsCopyStream
    public IEnumerable<ItemStack> AllItemsCopyStream()
    {
        foreach (var slot in _slots)
            yield return slot?.Create() ?? ItemStack.Empty;
    }

    //NonEmptyItems materializes each non-empty slot, maps to vanilla nonEmptyItemCopyStream
    public IEnumerable<ItemStack> NonEmptyItems() => _nonEmptyItems.Select(template => template.Create());

    private IEnumerable<SlotTag> AsSlots()
    {
        for (var i = 0; i < _slots.Count; i++)
            if (_slots[i] is { } item)
                yield return new SlotTag(i, item);
    }

    public bool Equals(ItemContainerContents? other)
        => other is not null && _slots.SequenceEqual(other._slots);

    public override bool Equals(object? obj) => Equals(obj as ItemContainerContents);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var slot in _slots) hash.Add(slot);
        return hash.ToHashCode();
    }

    public override string ToString() => $"ItemContainerContents[{_slots.Count} slots, {_nonEmptyItems.Length} items]";
}

//ItemContainerContentsStreamCodec writes a list of optional templates, maps to vanilla STREAM_CODEC
internal sealed class ItemContainerContentsStreamCodec : StreamCodec<RegistryFriendlyByteBuf, ItemContainerContents>
{
    public ItemContainerContents Decode(RegistryFriendlyByteBuf buf)
    {
        var size = buf.ReadVarInt();
        if (size < 0 || size > ItemContainerContents.Slots)
            throw new InvalidOperationException($"container contents exceed {ItemContainerContents.Slots} entries");
        var slots = new List<ItemStackTemplate?>(Math.Min(size, ByteBufCodecs.MaxInitialCollectionSize));
        for (var i = 0; i < size; i++)
        {
            if (buf.ReadBoolean()) slots.Add(ItemStackTemplate.StreamCodec.Decode(buf));
            else slots.Add(null);
        }
        var entries = new List<(int, ItemStackTemplate)>();
        for (var i = 0; i < slots.Count; i++)
            if (slots[i] is { } item)
                entries.Add((i, item));
        return ItemContainerContents.FromSlots(entries);
    }

    public void Encode(RegistryFriendlyByteBuf buf, ItemContainerContents value)
    {
        buf.WriteVarInt(value.SlotContents.Count);
        foreach (var slot in value.SlotContents)
        {
            buf.WriteBoolean(slot is not null);
            if (slot is not null) ItemStackTemplate.StreamCodec.Encode(buf, slot);
        }
    }
}
