namespace NacreCraft.Game.Data.Recipes;

//RecipeCategory recipe book category and recipe folder name, maps to vanilla net.minecraft.data.recipes.RecipeCategory
public enum RecipeCategory
{
    BuildingBlocks,
    Decorations,
    Redstone,
    Transportation,
    Tools,
    Combat,
    Food,
    Brewing,
    Misc,
}

public static class RecipeCategoryExtensions
{
    public static string GetFolderName(this RecipeCategory category) => category switch
    {
        RecipeCategory.BuildingBlocks => "building_blocks",
        RecipeCategory.Decorations => "decorations",
        RecipeCategory.Redstone => "redstone",
        RecipeCategory.Transportation => "transportation",
        RecipeCategory.Tools => "tools",
        RecipeCategory.Combat => "combat",
        RecipeCategory.Food => "food",
        RecipeCategory.Brewing => "brewing",
        _ => "misc",
    };
}
