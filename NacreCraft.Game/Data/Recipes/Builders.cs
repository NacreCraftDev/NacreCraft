using NacreCraft.Game.World.Crafting;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Recipes;

//ShapedRecipeBuilder builds a shaped crafting recipe, maps to vanilla ShapedRecipeBuilder
public sealed class ShapedRecipeBuilder : RecipeBuilder
{
    private readonly RecipeCategory _category;
    private readonly ItemStackTemplate _result;
    private readonly List<string> _pattern = new();
    private readonly Dictionary<char, Ingredient> _definitions = new();
    private readonly RecipeUnlockAdvancementBuilder _unlock = new();
    private string? _group;
    private bool _showNotification = true;

    private ShapedRecipeBuilder(RecipeCategory category, ItemStackTemplate result)
    {
        _category = category;
        _result = result;
    }

    public static ShapedRecipeBuilder Shaped(HolderLookupProvider? items, RecipeCategory category, ItemLike result, int count = 1)
        => new(category, RecipeBuilderHelpers.Template(result, count));

    public ShapedRecipeBuilder Define(char symbol, Ingredient ingredient)
    {
        _definitions[symbol] = ingredient;
        return this;
    }

    public ShapedRecipeBuilder Define(char symbol, ItemLike item) => Define(symbol, Ingredient.Of(item.AsItem()));

    public ShapedRecipeBuilder Pattern(string row)
    {
        _pattern.Add(row);
        return this;
    }

    public ShapedRecipeBuilder UnlockedBy(string name, object? criterion)
    {
        _unlock.UnlockedBy(name, criterion);
        return this;
    }

    public ShapedRecipeBuilder Group(string? group)
    {
        _group = group;
        return this;
    }

    public ShapedRecipeBuilder ShowNotification(bool showNotification)
    {
        _showNotification = showNotification;
        return this;
    }

    RecipeBuilder RecipeBuilder.UnlockedBy(string name, object? criterion) => UnlockedBy(name, criterion);

    RecipeBuilder RecipeBuilder.Group(string? group) => Group(group);

    public Identifier DefaultId() => RecipeBuilderHelpers.DefaultId(_result);

    public void Save(RecipeOutput output, Identifier location)
        => output.Accept(location, this, _unlock.Criteria.Count > 0 ? _unlock.Build(output, location, _category) : null);

    public IReadOnlyList<string> PatternRows => _pattern;

    public IReadOnlyDictionary<char, Ingredient> Definitions => _definitions;

    public RecipeCategory Category => _category;

    public ItemStackTemplate Result => _result;

    public override string ToString() => $"ShapedRecipe[{string.Join("/", _pattern)}]";
}

//ShapelessRecipeBuilder builds a shapeless crafting recipe, maps to vanilla ShapelessRecipeBuilder
public sealed class ShapelessRecipeBuilder : RecipeBuilder
{
    private readonly RecipeCategory _category;
    private readonly ItemStackTemplate _result;
    private readonly List<Ingredient> _ingredients = new();
    private readonly RecipeUnlockAdvancementBuilder _unlock = new();
    private string? _group;

    private ShapelessRecipeBuilder(RecipeCategory category, ItemStackTemplate result)
    {
        _category = category;
        _result = result;
    }

    public static ShapelessRecipeBuilder Shapeless(HolderLookupProvider? items, RecipeCategory category, ItemLike result, int count = 1)
        => new(category, RecipeBuilderHelpers.Template(result, count));

    public static ShapelessRecipeBuilder Shapeless(HolderLookupProvider? items, RecipeCategory category, ItemStackTemplate result)
        => new(category, result);

    public ShapelessRecipeBuilder Requires(Ingredient ingredient, int count = 1)
    {
        for (var i = 0; i < count; i++) _ingredients.Add(ingredient);
        return this;
    }

    public ShapelessRecipeBuilder Requires(ItemLike item, int count = 1)
        => Requires(Ingredient.Of(item.AsItem()), count);

    public ShapelessRecipeBuilder UnlockedBy(string name, object? criterion)
    {
        _unlock.UnlockedBy(name, criterion);
        return this;
    }

    public ShapelessRecipeBuilder Group(string? group)
    {
        _group = group;
        return this;
    }

    RecipeBuilder RecipeBuilder.UnlockedBy(string name, object? criterion) => UnlockedBy(name, criterion);

    RecipeBuilder RecipeBuilder.Group(string? group) => Group(group);

    public Identifier DefaultId() => RecipeBuilderHelpers.DefaultId(_result);

    public void Save(RecipeOutput output, Identifier location)
        => output.Accept(location, this, _unlock.Criteria.Count > 0 ? _unlock.Build(output, location, _category) : null);

    public IReadOnlyList<Ingredient> Ingredients => _ingredients;

    public override string ToString() => $"ShapelessRecipe[{string.Join(",", _ingredients)}]";
}

//SingleItemRecipeBuilder builds a stonecutter recipe, maps to vanilla SingleItemRecipeBuilder
public sealed class SingleItemRecipeBuilder : RecipeBuilder
{
    private readonly RecipeCategory _category;
    private readonly Ingredient _ingredient;
    private readonly ItemStackTemplate _result;
    private readonly RecipeUnlockAdvancementBuilder _unlock = new();
    private string? _group;

    public SingleItemRecipeBuilder(RecipeCategory category, Ingredient ingredient, ItemLike result, int count)
    {
        _category = category;
        _ingredient = ingredient;
        _result = RecipeBuilderHelpers.Template(result, count);
    }

    public static SingleItemRecipeBuilder Stonecutting(Ingredient ingredient, RecipeCategory category, ItemLike result, int count)
        => new(category, ingredient, result, count);

    public SingleItemRecipeBuilder UnlockedBy(string name, object? criterion)
    {
        _unlock.UnlockedBy(name, criterion);
        return this;
    }

    public SingleItemRecipeBuilder Group(string? group)
    {
        _group = group;
        return this;
    }

    RecipeBuilder RecipeBuilder.UnlockedBy(string name, object? criterion) => UnlockedBy(name, criterion);

    RecipeBuilder RecipeBuilder.Group(string? group) => Group(group);

    public Identifier DefaultId() => RecipeBuilderHelpers.DefaultId(_result);

    public void Save(RecipeOutput output, Identifier location)
        => output.Accept(location, this, _unlock.Criteria.Count > 0 ? _unlock.Build(output, location, _category) : null);

    public Ingredient Ingredient => _ingredient;

    public ItemStackTemplate Result => _result;
}

//SimpleCookingRecipeBuilder builds smelting/blasting/smoking/campfire recipes, maps to vanilla SimpleCookingRecipeBuilder
public sealed class SimpleCookingRecipeBuilder : RecipeBuilder
{
    private readonly Ingredient _ingredient;
    private readonly RecipeCategory _category;
    private readonly CookingBookCategory _cookingCategory;
    private readonly ItemStackTemplate _result;
    private readonly float _experience;
    private readonly int _cookingTime;
    private readonly string _recipeType;
    private readonly RecipeUnlockAdvancementBuilder _unlock = new();
    private string? _group;

    private SimpleCookingRecipeBuilder(Ingredient ingredient, RecipeCategory category, CookingBookCategory cookingCategory,
        ItemLike result, float experience, int cookingTime, string recipeType)
    {
        _ingredient = ingredient;
        _category = category;
        _cookingCategory = cookingCategory;
        _result = RecipeBuilderHelpers.Template(result, 1);
        _experience = experience;
        _cookingTime = cookingTime;
        _recipeType = recipeType;
    }

    public static SimpleCookingRecipeBuilder Smelting(Ingredient ingredient, RecipeCategory category, CookingBookCategory cookingCategory,
        ItemLike result, float experience, int cookingTime)
        => new(ingredient, category, cookingCategory, result, experience, cookingTime, "smelting");

    public static SimpleCookingRecipeBuilder Blasting(Ingredient ingredient, RecipeCategory category, CookingBookCategory cookingCategory,
        ItemLike result, float experience, int cookingTime)
        => new(ingredient, category, cookingCategory, result, experience, cookingTime, "blasting");

    public static SimpleCookingRecipeBuilder Smoking(Ingredient ingredient, RecipeCategory category, ItemLike result,
        float experience, int cookingTime)
        => new(ingredient, category, CookingBookCategory.Food, result, experience, cookingTime, "smoking");

    public static SimpleCookingRecipeBuilder CampfireCooking(Ingredient ingredient, RecipeCategory category, ItemLike result,
        float experience, int cookingTime)
        => new(ingredient, category, CookingBookCategory.Food, result, experience, cookingTime, "campfire_cooking");

    public SimpleCookingRecipeBuilder UnlockedBy(string name, object? criterion)
    {
        _unlock.UnlockedBy(name, criterion);
        return this;
    }

    public SimpleCookingRecipeBuilder Group(string? group)
    {
        _group = group;
        return this;
    }

    RecipeBuilder RecipeBuilder.UnlockedBy(string name, object? criterion) => UnlockedBy(name, criterion);

    RecipeBuilder RecipeBuilder.Group(string? group) => Group(group);

    public Identifier DefaultId() => RecipeBuilderHelpers.DefaultId(_result);

    public void Save(RecipeOutput output, Identifier location)
        => output.Accept(location, this, _unlock.Criteria.Count > 0 ? _unlock.Build(output, location, _category) : null);

    public string RecipeType => _recipeType;
}

//SmithingTransformRecipeBuilder builds a smithing transform recipe, maps to vanilla SmithingTransformRecipeBuilder
public sealed class SmithingTransformRecipeBuilder : RecipeBuilder
{
    private readonly Ingredient _template;
    private readonly Ingredient _base;
    private readonly Ingredient _addition;
    private readonly RecipeCategory _category;
    private readonly ItemStackTemplate _result;
    private readonly RecipeUnlockAdvancementBuilder _unlock = new();

    public SmithingTransformRecipeBuilder(Ingredient template, Ingredient @base, Ingredient addition,
        RecipeCategory category, ItemStackTemplate result)
    {
        _template = template;
        _base = @base;
        _addition = addition;
        _category = category;
        _result = result;
    }

    public static SmithingTransformRecipeBuilder Smithing(Ingredient template, Ingredient @base, Ingredient addition,
        RecipeCategory category, ItemLike result)
        => new(template, @base, addition, category, RecipeBuilderHelpers.Template(result, 1));

    public SmithingTransformRecipeBuilder Unlocks(string name, object? criterion)
    {
        _unlock.UnlockedBy(name, criterion);
        return this;
    }

    public SmithingTransformRecipeBuilder UnlockedBy(string name, object? criterion) => Unlocks(name, criterion);

    public SmithingTransformRecipeBuilder Group(string? group) => this;

    RecipeBuilder RecipeBuilder.UnlockedBy(string name, object? criterion) => Unlocks(name, criterion);

    RecipeBuilder RecipeBuilder.Group(string? group) => this;

    public Identifier DefaultId() => RecipeBuilderHelpers.DefaultId(_result);

    public void Save(RecipeOutput output, Identifier location)
        => output.Accept(location, this, _unlock.Criteria.Count > 0 ? _unlock.Build(output, location, _category) : null);

    public void Save(RecipeOutput output, string id) => Save(output, Identifier.Parse(id));
}

//SmithingTrimRecipeBuilder builds a smithing trim recipe, maps to vanilla SmithingTrimRecipeBuilder
public sealed class SmithingTrimRecipeBuilder : RecipeBuilder
{
    private readonly RecipeCategory _category;
    private readonly Ingredient _template;
    private readonly Ingredient _base;
    private readonly Ingredient _addition;
    private readonly object _pattern;
    private readonly RecipeUnlockAdvancementBuilder _unlock = new();

    public SmithingTrimRecipeBuilder(RecipeCategory category, Ingredient template, Ingredient @base, Ingredient addition, object pattern)
    {
        _category = category;
        _template = template;
        _base = @base;
        _addition = addition;
        _pattern = pattern;
    }

    public static SmithingTrimRecipeBuilder SmithingTrim(Ingredient template, Ingredient @base, Ingredient addition,
        object pattern, RecipeCategory category)
        => new(category, template, @base, addition, pattern);

    public SmithingTrimRecipeBuilder Unlocks(string name, object? criterion)
    {
        _unlock.UnlockedBy(name, criterion);
        return this;
    }

    public SmithingTrimRecipeBuilder UnlockedBy(string name, object? criterion) => Unlocks(name, criterion);

    public SmithingTrimRecipeBuilder Group(string? group) => this;

    RecipeBuilder RecipeBuilder.UnlockedBy(string name, object? criterion) => Unlocks(name, criterion);

    RecipeBuilder RecipeBuilder.Group(string? group) => this;

    public Identifier DefaultId() => Identifier.WithDefaultNamespace("smithing_trim");

    public void Save(RecipeOutput output, Identifier location)
        => output.Accept(location, this, _unlock.Criteria.Count > 0 ? _unlock.Build(output, location, _category) : null);
}

//SpecialRecipeBuilder registers a special crafting recipe, maps to vanilla SpecialRecipeBuilder
public sealed class SpecialRecipeBuilder : RecipeBuilder
{
    private readonly Func<object> _factory;
    private readonly RecipeUnlockAdvancementBuilder _unlock = new();
    private string? _group;

    public SpecialRecipeBuilder(Func<object> factory) => _factory = factory;

    public static SpecialRecipeBuilder Special(Func<object> factory) => new(factory);

    public SpecialRecipeBuilder UnlockedBy(string name, object? criterion)
    {
        _unlock.UnlockedBy(name, criterion);
        return this;
    }

    public SpecialRecipeBuilder Group(string? group)
    {
        _group = group;
        return this;
    }

    RecipeBuilder RecipeBuilder.UnlockedBy(string name, object? criterion) => UnlockedBy(name, criterion);

    RecipeBuilder RecipeBuilder.Group(string? group) => Group(group);

    public Identifier DefaultId() => Identifier.WithDefaultNamespace("special");

    public void Save(RecipeOutput output, Identifier location)
        => output.Accept(location, _factory(), _unlock.Criteria.Count > 0 ? _unlock.Build(output, location, RecipeCategory.Misc) : null);

    public void Save(RecipeOutput output, string name) => Save(output, Identifier.Parse(name));
}

//TransmuteRecipeBuilder builds a transmute crafting recipe, maps to vanilla TransmuteRecipeBuilder
public sealed class TransmuteRecipeBuilder : RecipeBuilder
{
    private readonly RecipeCategory _category;
    private readonly Ingredient _input;
    private readonly Ingredient _material;
    private readonly ItemStackTemplate _result;
    private readonly RecipeUnlockAdvancementBuilder _unlock = new();
    private string? _group;

    public TransmuteRecipeBuilder(RecipeCategory category, Ingredient input, Ingredient material, ItemStackTemplate result)
    {
        _category = category;
        _input = input;
        _material = material;
        _result = result;
    }

    public static TransmuteRecipeBuilder Transmute(RecipeCategory category, Ingredient input, Ingredient material, ItemLike result)
        => new(category, input, material, RecipeBuilderHelpers.Template(result, 1));

    public TransmuteRecipeBuilder AddMaterialCountToOutput() => this;

    public TransmuteRecipeBuilder UnlockedBy(string name, object? criterion)
    {
        _unlock.UnlockedBy(name, criterion);
        return this;
    }

    public TransmuteRecipeBuilder Group(string? group)
    {
        _group = group;
        return this;
    }

    RecipeBuilder RecipeBuilder.UnlockedBy(string name, object? criterion) => UnlockedBy(name, criterion);

    RecipeBuilder RecipeBuilder.Group(string? group) => Group(group);

    public Identifier DefaultId() => RecipeBuilderHelpers.DefaultId(_result);

    public void Save(RecipeOutput output, Identifier location)
        => output.Accept(location, new TransmuteRecipe(_group ?? "", _category.GetFolderName(), true, _input, _material,
            TransmuteRecipe.DefaultMaterialCount, _result.Create(), false),
            _unlock.Criteria.Count > 0 ? _unlock.Build(output, location, _category) : null);
}

//CustomCraftingRecipeBuilder builds a custom crafting recipe through a factory, maps to vanilla CustomCraftingRecipeBuilder
public sealed class CustomCraftingRecipeBuilder : RecipeBuilder
{
    private readonly RecipeCategory _category;
    private readonly Func<object> _factory;
    private readonly RecipeUnlockAdvancementBuilder _unlock = new();
    private string? _group;

    public CustomCraftingRecipeBuilder(RecipeCategory category, Func<object> factory)
    {
        _category = category;
        _factory = factory;
    }

    public static CustomCraftingRecipeBuilder CustomCrafting(RecipeCategory category, Func<object> factory)
        => new(category, factory);

    public CustomCraftingRecipeBuilder UnlockedBy(string name, object? criterion)
    {
        _unlock.UnlockedBy(name, criterion);
        return this;
    }

    public CustomCraftingRecipeBuilder Group(string? group)
    {
        _group = group;
        return this;
    }

    RecipeBuilder RecipeBuilder.UnlockedBy(string name, object? criterion) => UnlockedBy(name, criterion);

    RecipeBuilder RecipeBuilder.Group(string? group) => Group(group);

    public Identifier DefaultId() => Identifier.WithDefaultNamespace("custom_crafting");

    public void Save(RecipeOutput output, Identifier location)
        => output.Accept(location, _factory(), _unlock.Criteria.Count > 0 ? _unlock.Build(output, location, _category) : null);

    public void Save(RecipeOutput output, string name) => Save(output, Identifier.Parse(name));
}
