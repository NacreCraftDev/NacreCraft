using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Crafting;

//IRecipe non-generic recipe surface shared by every recipe kind, maps to the common methods of vanilla Recipe<?>
//Recipe book categories, placement and display generation all work through this base without knowing the input type
public interface IRecipe
{
    //Type serializer id, the type field in JSON
    string Type { get; }

    //RecipeType registry element resolved from the serializer id
    NacreCraft.Registry.RecipeType<object>? RecipeType => RecipeTypes.ResolveSerializerId(Type);

    //IsSpecial whether the recipe cannot be placed from the recipe book and never shows a toast
    bool IsSpecial => false;

    //ShowNotification whether to show a toast on the first craft
    bool ShowNotification => true;

    //Group recipe group, the client recipe book merges by it
    string Group => string.Empty;

    //RecipeBookCategory recipe book tab category, maps to vanilla recipeBookCategory
    RecipeBookCategory RecipeBookCategory => RecipeBookCategories.CraftingMisc;

    //Placement how the recipe is laid out into a crafting grid, maps to vanilla placementInfo
    PlacementInfo Placement => PlacementInfo.NotPlaceable;
}

//Recipe recipe interface, maps to vanilla net.minecraft.world.item.crafting.Recipe
public interface Recipe<TInput> : IRecipe where TInput : RecipeInput
{
    //Type recipe type, the type field in JSON
    string Type { get; }

    //Matches whether the input hits this recipe
    bool Matches(TInput input);

    //Assemble produces the result and returns a new item stack
    ItemStack Assemble(TInput input);
}

//RecipeHolder a recipe with its registry id, maps to vanilla RecipeHolder
//Value is widened to IRecipe so cooking and stonecutting recipes can live in the same recipe table as crafting recipes
public sealed record RecipeHolder(Identifier Id, IRecipe Value);

//CraftingRecipe crafting recipe base class, maps to vanilla CraftingRecipe
//Carries the fields shared beyond key/pattern/result, subclasses only care about matching and output
public abstract class CraftingRecipe : Recipe<CraftingInput>
{
    protected CraftingRecipe(string group, string category, bool showNotification)
    {
        Group = group;
        Category = category;
        ShowNotification = showNotification;
    }

    //Group recipe group, the client recipe book merges by it
    public string Group { get; }

    //Category recipe book category, matches the values of vanilla CraftingBookCategory
    public string Category { get; }

    //ShowNotification whether to show a toast on the first craft
    public bool ShowNotification { get; }

    //IsSpecial custom recipes cannot be placed from the recipe book
    public virtual bool IsSpecial => false;

    //RecipeBookCategory recipe book tab derived from the crafting category
    public virtual RecipeBookCategory RecipeBookCategory => RecipeBookCategories.ForCrafting(Category);

    //Placement defaults to not placeable, normal crafting recipes override it
    public virtual PlacementInfo Placement => PlacementInfo.NotPlaceable;

    public abstract string Type { get; }

    public abstract bool Matches(CraftingInput input);

    public abstract ItemStack Assemble(CraftingInput input);

    //Matches with level context for recipes that inspect saved data, maps to vanilla matches(CraftingInput, Level)
    public virtual bool Matches(CraftingInput input, ServerLevel? level) => Matches(input);

    //Assemble with level context, maps to vanilla assemble(CraftingInput, HolderLookup.Provider)
    public virtual ItemStack Assemble(CraftingInput input, ServerLevel? level) => Assemble(input);
}
