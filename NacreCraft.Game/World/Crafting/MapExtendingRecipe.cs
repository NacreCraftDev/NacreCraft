using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Maps;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Crafting;

//MapExtendingRecipe map extending recipe, maps to vanilla net.minecraft.world.item.crafting.MapExtendingRecipe
//A filled map surrounded by eight materials produces a map of the next scale
public sealed class MapExtendingRecipe : CustomRecipe
{
    public const string SerializerId = "crafting_special_mapextending";

    public MapExtendingRecipe(Ingredient map, Ingredient material, ItemStack result)
    {
        Map = map;
        Material = material;
        Result = result;
        var ingredients = new Ingredient?[9];
        for (var i = 0; i < ingredients.Length; i++) ingredients[i] = material;
        ingredients[4] = map;
        Pattern = new ShapedRecipePattern(3, 3, ingredients);
    }

    public Ingredient Map { get; }
    public Ingredient Material { get; }
    public ItemStack Result { get; }
    public ShapedRecipePattern Pattern { get; }

    public override string Type => SerializerId;

    public override bool Matches(CraftingInput input)
    {
        if (!Pattern.Matches(input)) return false;
        var map = FindMap(input);
        return !map.IsEmpty() && map.GetItem() is MapItem && MapItem.GetMapIdValue(map) is not null;
    }

    //Matches with level also validates the map is unlocked and still scalable, maps to vanilla matches
    public override bool Matches(CraftingInput input, ServerLevel? level)
    {
        if (!Matches(input)) return false;
        if (level is null) return true;
        var data = MapItem.GetSavedData(FindMap(input), level);
        return data is not null && !data.IsExplorationMap() && data.Scale < MapItemSavedData.MaxScale;
    }

    public override ItemStack Assemble(CraftingInput input)
    {
        var map = FindMap(input);
        if (map.IsEmpty() || map.GetItem() is not MapItem) return Result.Copy();
        var crafted = map.CopyWithCount(1);
        crafted.Set<object>(DataComponents.MAP_POST_PROCESSING, MapPostProcessing.Scale);
        return crafted;
    }

    private ItemStack FindMap(CraftingInput input)
    {
        if (input.Width == 3 && input.Height == 3 && Map.Matches(input.GetItem(4))) return input.GetItem(4);
        for (var i = 0; i < input.Size; i++)
        {
            var stack = input.GetItem(i);
            if (!stack.IsEmpty() && Map.Matches(stack)) return stack;
        }
        return ItemStack.Empty;
    }
}
