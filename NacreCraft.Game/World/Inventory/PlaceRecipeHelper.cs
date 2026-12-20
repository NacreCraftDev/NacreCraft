using NacreCraft.Game.World.Crafting;

namespace NacreCraft.Game.World.Inventory;

//PlaceRecipeHelper lays out a recipe into a crafting grid centered when smaller, maps to vanilla net.minecraft.recipebook.PlaceRecipeHelper
public static class PlaceRecipeHelper
{
    public interface Output<T>
    {
        void AddItemToSlot(T entry, int gridIndex, int gridXPos, int gridYPos);
    }

    public static void PlaceRecipe<T>(int gridWidth, int gridHeight, NacreCraft.Game.World.Crafting.Recipe<CraftingInput> recipe,
        IReadOnlyList<T> entries, Output<T> output)
    {
        if (recipe is ShapedRecipe shaped)
        {
            PlaceRecipe(gridWidth, gridHeight, shaped.Pattern.Width, shaped.Pattern.Height, entries, output);
            return;
        }
        PlaceRecipe(gridWidth, gridHeight, gridWidth, gridHeight, entries, output);
    }

    public static void PlaceRecipe<T>(int gridWidth, int gridHeight, int recipeWidth, int recipeHeight,
        IReadOnlyList<T> entries, Output<T> output)
    {
        var entryIndex = 0;
        var gridIndex = 0;
        for (var gridYPos = 0; gridYPos < gridHeight; gridYPos++)
        {
            var shouldCenterRecipe = recipeHeight < gridHeight / 2.0f;
            var startPosCenterRecipe = (int)Math.Floor(gridHeight / 2.0f - recipeHeight / 2.0f);
            if (shouldCenterRecipe && startPosCenterRecipe > gridYPos)
            {
                gridIndex += gridWidth;
                gridYPos++;
            }
            for (var gridXPos = 0; gridXPos < gridWidth; gridXPos++)
            {
                if (entryIndex >= entries.Count) return;
                var centerX = recipeWidth < gridWidth / 2.0f;
                var startX = (int)Math.Floor(gridWidth / 2.0f - recipeWidth / 2.0f);
                var totalRecipeWidthInGrid = recipeWidth;
                var addIngredientToSlot = gridXPos < recipeWidth;
                if (centerX)
                {
                    totalRecipeWidthInGrid = startX + recipeWidth;
                    addIngredientToSlot = startX <= gridXPos && gridXPos < startX + recipeWidth;
                }
                if (addIngredientToSlot)
                {
                    output.AddItemToSlot(entries[entryIndex++], gridIndex, gridXPos, gridYPos);
                }
                else if (totalRecipeWidthInGrid == gridXPos)
                {
                    gridIndex += gridWidth - gridXPos;
                    break;
                }
                gridIndex++;
            }
        }
    }
}
