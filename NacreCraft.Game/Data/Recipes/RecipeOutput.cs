using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Recipes;

//RecipeOutput sink for generated recipes and their unlock advancements, maps to vanilla net.minecraft.data.recipes.RecipeOutput
public interface RecipeOutput
{
    void Accept(Identifier id, object recipe, object? advancement = null);

    void IncludeRootAdvancement();
}
