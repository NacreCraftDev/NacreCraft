using NacreCraft.Game.World.Items;

namespace NacreCraft.Game.World.Crafting;

//ShapedRecipe shaped crafting recipe, maps to vanilla ShapedRecipe
//Matching is fully delegated to the pattern, the output is a fixed result stack
public sealed class ShapedRecipe : CraftingRecipe
{
    //SerializerId recipe serializer id, the type field in JSON
    public const string SerializerId = "crafting_shaped";

    private readonly ShapedRecipePattern _pattern;
    private readonly ItemStack _result;

    public ShapedRecipe(ShapedRecipePattern pattern, ItemStack result,
        string group, string category, bool showNotification)
        : base(group, category, showNotification)
    {
        _pattern = pattern;
        _result = result;
    }

    //Pattern the pattern
    public ShapedRecipePattern Pattern => _pattern;

    //Result result stack template
    public ItemStack Result => _result;

    public override string Type => SerializerId;

    //Placement grid layout derived from the pattern, empty slots stay unfilled, maps to vanilla createPlacementInfo
    public override PlacementInfo Placement
    {
        get
        {
            var optionals = new List<NacreCraft.Codec.Optional<Ingredient>>(_pattern.Ingredients.Count);
            foreach (var ingredient in _pattern.Ingredients)
                optionals.Add(ingredient is null
                    ? NacreCraft.Codec.Optional<Ingredient>.Empty()
                    : NacreCraft.Codec.Optional<Ingredient>.Of(ingredient));
            return PlacementInfo.CreateFromOptionals(optionals);
        }
    }

    public override bool Matches(CraftingInput input) => _pattern.Matches(input);

    //Assemble produces the result as a copy of the result stack, so callers cannot mutate the recipe
    public override ItemStack Assemble(CraftingInput input) => _result.Copy();
}
