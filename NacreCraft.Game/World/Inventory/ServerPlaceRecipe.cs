using NacreCraft.Game.World.Crafting;
using NacreCraft.Game.World.Items;

namespace NacreCraft.Game.World.Inventory;

//ServerPlaceRecipe fills a crafting grid from a recipe and the player's inventory, maps to vanilla net.minecraft.recipebook.ServerPlaceRecipe
//The simplified placement uses one ingredient index per grid cell instead of the full PlacementInfo ingredient deduplication
public sealed class ServerPlaceRecipe
{
    private readonly RecipeBookMenu _menu;
    private readonly PlayerInventory _inventory;
    private readonly bool _useMaxItems;
    private readonly int _gridWidth;
    private readonly int _gridHeight;
    private readonly List<Slot> _inputGridSlots;
    private readonly List<Slot> _slotsToClear;

    private ServerPlaceRecipe(RecipeBookMenu menu, PlayerInventory inventory, bool useMaxItems, int gridWidth,
        int gridHeight, List<Slot> inputGridSlots, List<Slot> slotsToClear)
    {
        _menu = menu;
        _inventory = inventory;
        _useMaxItems = useMaxItems;
        _gridWidth = gridWidth;
        _gridHeight = gridHeight;
        _inputGridSlots = inputGridSlots;
        _slotsToClear = slotsToClear;
    }

    public static RecipeBookMenu.PostPlaceAction PlaceRecipe(RecipeBookMenu menu, int gridWidth, int gridHeight,
        List<Slot> inputGridSlots, List<Slot> slotsToClear, PlayerInventory inventory, RecipeHolder recipe,
        bool useMaxItems, bool allowDroppingItemsToClear)
    {
        var placer = new ServerPlaceRecipe(menu, inventory, useMaxItems, gridWidth, gridHeight, inputGridSlots,
            slotsToClear);
        if (!allowDroppingItemsToClear && !placer.TestClearGrid())
            return RecipeBookMenu.PostPlaceAction.Nothing;
        return placer.TryPlaceRecipe(recipe);
    }

    private RecipeBookMenu.PostPlaceAction TryPlaceRecipe(RecipeHolder recipe)
    {
        var (recipeWidth, recipeHeight, slotsToIngredient, ingredients) = Describe(recipe);
        if (slotsToIngredient.Count == 0 || ingredients.Count == 0)
        {
            ClearGrid();
            return RecipeBookMenu.PostPlaceAction.PlaceGhostRecipe;
        }
        var requiredByIngredient = new Dictionary<int, Ingredient>();
        foreach (var index in slotsToIngredient)
            if (index >= 0 && index < ingredients.Count) requiredByIngredient[index] = ingredients[index];
        var maxCrafts = int.MaxValue;
        foreach (var ingredient in requiredByIngredient.Values)
        {
            var needed = slotsToIngredient.Count(index => ReferenceEquals(ingredients[index], ingredient));
            var available = 0;
            for (var slot = 0; slot < _inventory.Size; slot++)
            {
                var stack = _inventory.GetItem(slot);
                if (!stack.IsEmpty() && ingredient.Matches(stack)) available += stack.GetCount();
            }
            if (available == 0)
            {
                ClearGrid();
                return RecipeBookMenu.PostPlaceAction.PlaceGhostRecipe;
            }
            maxCrafts = Math.Min(maxCrafts, available / needed);
        }
        var amountToCraft = _useMaxItems ? maxCrafts : 1;
        if (amountToCraft <= 0)
        {
            ClearGrid();
            return RecipeBookMenu.PostPlaceAction.PlaceGhostRecipe;
        }
        ClearGrid();
        PlaceRecipeHelper.PlaceRecipe(_gridWidth, _gridHeight, recipeWidth, recipeHeight, slotsToIngredient,
            new IngredientIndexOutput((ingredientIndex, gridIndex, _, _) =>
            {
                if (ingredientIndex < 0 || ingredientIndex >= ingredients.Count) return;
                if (gridIndex < 0 || gridIndex >= _inputGridSlots.Count) return;
                var ingredient = ingredients[ingredientIndex];
                var remaining = amountToCraft;
                var target = _inputGridSlots[gridIndex];
                for (var slot = 0; slot < _inventory.Size && remaining > 0; slot++)
                {
                    var stack = _inventory.GetItem(slot);
                    if (stack.IsEmpty() || !ingredient.Matches(stack)) continue;
                    var room = target.GetItem().IsEmpty()
                        ? stack.GetMaxStackSize()
                        : target.GetItem().GetMaxStackSize() - target.GetItem().GetCount();
                    if (room <= 0) break;
                    var take = Math.Min(Math.Min(room, remaining), stack.GetCount());
                    if (take <= 0) continue;
                    var taken = _inventory.RemoveItem(slot, take);
                    if (taken.IsEmpty()) continue;
                    if (target.GetItem().IsEmpty()) target.Set(taken);
                    else
                    {
                        var existing = target.GetItem().Copy();
                        existing.Grow(taken.GetCount());
                        target.Set(existing);
                    }
                    remaining -= taken.GetCount();
                }
            }));
        _inventory.SetChanged();
        return RecipeBookMenu.PostPlaceAction.Nothing;
    }

    private bool TestClearGrid()
    {
        var freeSlots = 0;
        for (var slot = 0; slot < PlayerInventory.TotalSize; slot++)
            if (_inventory.GetItem(slot).IsEmpty()) freeSlots++;
        var needSlots = 0;
        foreach (var slot in _inputGridSlots)
            if (!slot.GetItem().IsEmpty()) needSlots++;
        return freeSlots >= needSlots;
    }

    private void ClearGrid()
    {
        foreach (var slot in _slotsToClear)
        {
            var stack = slot.GetItem();
            if (!stack.IsEmpty())
            {
                var copy = stack.Copy();
                _inventory.PlaceItemBackInInventory(copy, _ => true);
            }
            slot.Set(ItemStack.Empty);
        }
        _inventory.SetChanged();
    }

    private static (int Width, int Height, List<int> Slots, List<Ingredient> Ingredients) Describe(RecipeHolder recipe)
    {
        if (recipe.Value is ShapedRecipe shaped)
        {
            var pattern = shaped.Pattern;
            var slots = new List<int>();
            var ingredients = new List<Ingredient>();
            for (var i = 0; i < pattern.Width * pattern.Height; i++)
            {
                var ingredient = pattern.Ingredients[i];
                if (ingredient is null)
                {
                    slots.Add(-1);
                    continue;
                }
                slots.Add(ingredients.Count);
                ingredients.Add(ingredient);
            }
            return (pattern.Width, pattern.Height, slots, ingredients);
        }
        if (recipe.Value is ShapelessRecipe shapeless)
        {
            var slots = Enumerable.Range(0, shapeless.Ingredients.Count).ToList();
            return (shapeless.Ingredients.Count, 1, slots, shapeless.Ingredients.ToList());
        }
        if (recipe.Value is NormalCraftingRecipe normal)
        {
            var placement = normal.Placement;
            var ingredients = placement.Ingredients.ToList();
            var slots = placement.SlotsToIngredientIndex.ToList();
            return (placement.SlotsToIngredientIndex.Count, 1, slots, ingredients);
        }
        if (recipe.Value is SingleItemRecipe single)
            return (1, 1, new List<int> { 0 }, new List<Ingredient> { single.Ingredient });
        if (recipe.Value is SmithingRecipe smithing)
        {
            var ingredients = new List<Ingredient> { smithing.BaseIngredient };
            var slots = new List<int> { 0 };
            if (smithing.TemplateIngredient.IsPresent)
            {
                slots.Add(ingredients.Count);
                ingredients.Add(smithing.TemplateIngredient.Get());
            }
            if (smithing.AdditionIngredient.IsPresent)
            {
                slots.Add(ingredients.Count);
                ingredients.Add(smithing.AdditionIngredient.Get());
            }
            return (ingredients.Count, 1, slots, ingredients);
        }
        return (0, 0, new List<int>(), new List<Ingredient>());
    }

    private sealed class IngredientIndexOutput(Action<int, int, int, int> action)
        : PlaceRecipeHelper.Output<int>
    {
        public void AddItemToSlot(int entry, int gridIndex, int gridXPos, int gridYPos)
            => action(entry, gridIndex, gridXPos, gridYPos);
    }
}
