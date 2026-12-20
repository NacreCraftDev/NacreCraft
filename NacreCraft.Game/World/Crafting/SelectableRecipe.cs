using NacreCraft.Codec;
using NacreCraft.Game.World.Crafting.Display;
using NacreCraft.Game.World.Items;
using NacreCraft.Network;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Crafting;

//SelectableRecipe a recipe entry the client may choose from, maps to vanilla net.minecraft.world.item.crafting.SelectableRecipe
//OptionDisplay is the slot display shown in the list; Recipe is present for the server copy and omitted on the wire
public sealed record SelectableRecipe(SlotDisplay OptionDisplay, Optional<RecipeHolder> Recipe)
{
    //NoRecipeCodec wire codec that only carries the option display, maps to vanilla SelectableRecipe.noRecipeCodec
    public static readonly StreamCodec<RegistryFriendlyByteBuf, SelectableRecipe> NoRecipeCodec =
        new SelectableRecipeCodec();

    //NoRecipe a display-only entry
    public static SelectableRecipe NoRecipe(SlotDisplay optionDisplay)
        => new(optionDisplay, Optional<RecipeHolder>.Empty());

    //SingleInputSet recipes selectable from one input item, maps to vanilla SingleInputSet
    public sealed record SingleInputSet(IReadOnlyList<SingleInputEntry> Entries)
    {
        public static readonly SingleInputSet Empty = new(Array.Empty<SingleInputEntry>());

        public static readonly StreamCodec<RegistryFriendlyByteBuf, SingleInputSet> NoRecipeCodec =
            new SingleInputSetCodec();

        public bool AcceptsInput(ItemStack input)
        {
            foreach (var entry in Entries)
                if (entry.Input.Matches(input)) return true;
            return false;
        }

        //SelectByInput keeps the entries whose ingredient matches, maps to vanilla selectByInput
        public SingleInputSet SelectByInput(ItemStack input)
        {
            var matches = new List<SingleInputEntry>();
            foreach (var entry in Entries)
                if (entry.Input.Matches(input)) matches.Add(entry);
            return new SingleInputSet(matches);
        }

        public bool IsEmpty => Entries.Count == 0;

        public int Size => Entries.Count;
    }

    //SingleInputEntry one selectable entry, maps to vanilla SingleInputEntry
    public sealed record SingleInputEntry(Ingredient Input, SelectableRecipe Recipe);
}

//SelectableRecipeCodec encodes ingredient and option display, dropping the server-only recipe holder, maps to vanilla noRecipeCodec
internal sealed class SelectableRecipeCodec : StreamCodec<RegistryFriendlyByteBuf, SelectableRecipe>
{
    public SelectableRecipe Decode(RegistryFriendlyByteBuf buf)
    {
        var display = SlotDisplay.StreamCodec.Decode(buf);
        return new SelectableRecipe(display, Optional<RecipeHolder>.Empty());
    }

    public void Encode(RegistryFriendlyByteBuf buf, SelectableRecipe value)
        => SlotDisplay.StreamCodec.Encode(buf, value.OptionDisplay);
}

//SingleInputEntryCodec encodes ingredient plus selectable recipe option display
internal sealed class SingleInputEntryCodec : StreamCodec<RegistryFriendlyByteBuf, SelectableRecipe.SingleInputEntry>
{
    public SelectableRecipe.SingleInputEntry Decode(RegistryFriendlyByteBuf buf)
        => new(Ingredient.StreamCodec.Decode(buf), SelectableRecipe.NoRecipeCodec.Decode(buf));

    public void Encode(RegistryFriendlyByteBuf buf, SelectableRecipe.SingleInputEntry value)
    {
        Ingredient.StreamCodec.Encode(buf, value.Input);
        SelectableRecipe.NoRecipeCodec.Encode(buf, value.Recipe);
    }
}

//SingleInputSetCodec list codec for selectable entries, maps to vanilla SingleInputSet.noRecipeCodec
internal sealed class SingleInputSetCodec : StreamCodec<RegistryFriendlyByteBuf, SelectableRecipe.SingleInputSet>
{
    private static readonly SingleInputEntryCodec EntryCodec = new();

    public SelectableRecipe.SingleInputSet Decode(RegistryFriendlyByteBuf buf)
    {
        var count = buf.ReadVarInt();
        if (count < 0) throw new InvalidOperationException($"Invalid selectable recipe list size {count}");
        var entries = new List<SelectableRecipe.SingleInputEntry>(Math.Min(count, 65536));
        for (var i = 0; i < count; i++) entries.Add(EntryCodec.Decode(buf));
        return new SelectableRecipe.SingleInputSet(entries);
    }

    public void Encode(RegistryFriendlyByteBuf buf, SelectableRecipe.SingleInputSet value)
    {
        buf.WriteVarInt(value.Entries.Count);
        foreach (var entry in value.Entries) EntryCodec.Encode(buf, entry);
    }
}
