using NacreCraft.Game.World.Crafting;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Recipes;

//RecipeBuilder common contract of recipe builders, maps to vanilla net.minecraft.data.recipes.RecipeBuilder
public interface RecipeBuilder
{
    RecipeBuilder UnlockedBy(string name, object? criterion);

    RecipeBuilder Group(string? group);

    Identifier DefaultId();

    void Save(RecipeOutput output, Identifier location);

    void Save(RecipeOutput output) => Save(output, DefaultId());

    void Save(RecipeOutput output, string id) => Save(output, Identifier.Parse(id));
}

public static class RecipeBuilderExtensions
{
    //Save overloads let callers use the default result id or a string id on concrete builders
    public static void Save(this RecipeBuilder builder, RecipeOutput output)
        => builder.Save(output, builder.DefaultId());

    public static void Save(this RecipeBuilder builder, RecipeOutput output, string id)
        => builder.Save(output, Identifier.Parse(id));
}

public static class RecipeBuilderHelpers
{
    //DefaultId uses the result item's registry name, maps to RecipeBuilder.getDefaultRecipeId
    public static Identifier DefaultId(ItemLike result) => result.AsItem().Id;

    public static Identifier DefaultId(ItemStackTemplate result)
        => result.Item.UnwrapKey()?.Identifier ?? Identifier.WithDefaultNamespace("recipe");

    public static ItemStackTemplate Template(ItemLike result, int count)
        => new(result.AsItem().BuiltInRegistryHolder, count, DataComponentPatch.Empty);
}
