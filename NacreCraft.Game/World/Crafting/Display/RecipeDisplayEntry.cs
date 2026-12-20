using NacreCraft.Codec;
using NacreCraft.Game.World.Items;
using NacreCraft.Network;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Crafting.Display;

//RecipeDisplayId display order id, maps to vanilla net.minecraft.world.item.crafting.display.RecipeDisplayId
//The server assigns one id per display entry in recipe load order; PlaceRecipe and SeenRecipe packets carry this ordinal
public readonly record struct RecipeDisplayId(int Index)
{
    public static readonly StreamCodec<FriendlyByteBuf, RecipeDisplayId> StreamCodec =
        new RecipeDisplayIdStreamCodec();

    public override string ToString() => Index.ToString();
}

//RecipeDisplayIdStreamCodec bare VarInt codec, maps to vanilla RecipeDisplayId.STREAM_CODEC
internal sealed class RecipeDisplayIdStreamCodec : StreamCodec<FriendlyByteBuf, RecipeDisplayId>
{
    public RecipeDisplayId Decode(FriendlyByteBuf buf) => new(buf.ReadVarInt());

    public void Encode(FriendlyByteBuf buf, RecipeDisplayId value) => buf.WriteVarInt(value.Index);
}

//RecipeDisplayEntry one recipe book display entry, maps to vanilla net.minecraft.world.item.crafting.display.RecipeDisplayEntry
//Carries the display, optional group id, book category and optional crafting requirements
public sealed record RecipeDisplayEntry(
    RecipeDisplayId Id,
    RecipeDisplay Display,
    int? Group,
    RecipeBookCategory Category,
    Optional<IReadOnlyList<Ingredient>> CraftingRequirements)
{
    public static readonly StreamCodec<RegistryFriendlyByteBuf, RecipeDisplayEntry> StreamCodec =
        new RecipeDisplayEntryStreamCodec();

    //ResultItems concrete stacks shown as the result of this display
    public IReadOnlyList<ItemStack> ResultItems() => Display.ResultStacks();

    //HasCraftingRequirements whether the entry carries placement ingredients
    public bool HasCraftingRequirements => CraftingRequirements.IsPresent && CraftingRequirements.Get().Count > 0;

    //CraftingRequirementList convenience view of the optional ingredient list
    public IReadOnlyList<Ingredient>? CraftingRequirementList
        => CraftingRequirements.IsPresent ? CraftingRequirements.Get() : null;
}

//RecipeDisplayEntryStreamCodec network form matching vanilla RecipeDisplayEntry.STREAM_CODEC
internal sealed class RecipeDisplayEntryStreamCodec : StreamCodec<RegistryFriendlyByteBuf, RecipeDisplayEntry>
{
    private static readonly StreamCodec<RegistryFriendlyByteBuf, RecipeBookCategory> CategoryCodec =
        ByteBufCodecs.RegistryValue<RecipeBookCategory>(Registries.RECIPE_BOOK_CATEGORY);

    public RecipeDisplayEntry Decode(RegistryFriendlyByteBuf buf)
    {
        var id = new RecipeDisplayId(buf.ReadVarInt());
        var display = RecipeDisplay.StreamCodec.Decode(buf);
        int? group = buf.ReadBoolean() ? buf.ReadVarInt() : null;
        var category = CategoryCodec.Decode(buf);
        Optional<IReadOnlyList<Ingredient>> requirements;
        if (buf.ReadBoolean())
        {
            var count = buf.ReadVarInt();
            if (count < 0) throw new InvalidOperationException($"Invalid crafting requirement count {count}");
            var list = new List<Ingredient>(Math.Min(count, 65536));
            for (var i = 0; i < count; i++) list.Add(Ingredient.StreamCodec.Decode(buf));
            requirements = Optional<IReadOnlyList<Ingredient>>.Of(list);
        }
        else
        {
            requirements = Optional<IReadOnlyList<Ingredient>>.Empty();
        }
        return new RecipeDisplayEntry(id, display, group, category, requirements);
    }

    public void Encode(RegistryFriendlyByteBuf buf, RecipeDisplayEntry value)
    {
        buf.WriteVarInt(value.Id.Index);
        RecipeDisplay.StreamCodec.Encode(buf, value.Display);
        buf.WriteBoolean(value.Group.HasValue);
        if (value.Group is { } group) buf.WriteVarInt(group);
        CategoryCodec.Encode(buf, value.Category);
        buf.WriteBoolean(value.CraftingRequirements.IsPresent);
        if (value.CraftingRequirements.IsPresent)
        {
            var list = value.CraftingRequirements.Get();
            buf.WriteVarInt(list.Count);
            foreach (var ingredient in list) Ingredient.StreamCodec.Encode(buf, ingredient);
        }
    }
}
