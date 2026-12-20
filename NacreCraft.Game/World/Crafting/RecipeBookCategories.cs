using NacreCraft.Game.World.Inventory;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Crafting;

//RecipeBookCategories built-in recipe book category instances, maps to vanilla net.minecraft.world.item.crafting.RecipeBookCategories
//The categories are registered lazily on first access in vanilla declaration order; the mapping helpers route recipes to their tabs
public static class RecipeBookCategories
{
    public static readonly RecipeBookCategory CraftingBuildingBlocks = Register("crafting_building_blocks");
    public static readonly RecipeBookCategory CraftingRedstone = Register("crafting_redstone");
    public static readonly RecipeBookCategory CraftingEquipment = Register("crafting_equipment");
    public static readonly RecipeBookCategory CraftingMisc = Register("crafting_misc");
    public static readonly RecipeBookCategory FurnaceFood = Register("furnace_food");
    public static readonly RecipeBookCategory FurnaceBlocks = Register("furnace_blocks");
    public static readonly RecipeBookCategory FurnaceMisc = Register("furnace_misc");
    public static readonly RecipeBookCategory BlastFurnaceBlocks = Register("blast_furnace_blocks");
    public static readonly RecipeBookCategory BlastFurnaceMisc = Register("blast_furnace_misc");
    public static readonly RecipeBookCategory SmokerFood = Register("smoker_food");
    public static readonly RecipeBookCategory Stonecutter = Register("stonecutter");
    public static readonly RecipeBookCategory Smithing = Register("smithing");
    public static readonly RecipeBookCategory Campfire = Register("campfire");

    private static readonly IReadOnlyList<RecipeBookCategory> AllCategories = new[]
    {
        CraftingBuildingBlocks, CraftingRedstone, CraftingEquipment, CraftingMisc,
        FurnaceFood, FurnaceBlocks, FurnaceMisc,
        BlastFurnaceBlocks, BlastFurnaceMisc,
        SmokerFood, Stonecutter, Smithing, Campfire,
    };

    //All all built-in recipe book categories in registry declaration order
    public static IReadOnlyList<RecipeBookCategory> All => AllCategories;

    //Bootstrap forces the static initialization, maps to vanilla bootstrap
    public static RecipeBookCategory Bootstrap() => Campfire;

    //ById looks up a category by its registry name
    public static RecipeBookCategory? ById(Identifier id)
        => BuiltInRegistries.RECIPE_BOOK_CATEGORY.GetValue(id);

    //GetId returns the registry name of a category, null when it is not registered
    public static Identifier? GetId(RecipeBookCategory category)
        => BuiltInRegistries.RECIPE_BOOK_CATEGORY.GetKey(category);

    //ForCrafting maps a crafting recipe's book category to its recipe book tab
    public static RecipeBookCategory ForCrafting(string categoryName)
        => CraftingBookCategory.ByName(categoryName) switch
        {
            var category when ReferenceEquals(category, CraftingBookCategory.Building) => CraftingBuildingBlocks,
            var category when ReferenceEquals(category, CraftingBookCategory.Redstone) => CraftingRedstone,
            var category when ReferenceEquals(category, CraftingBookCategory.Equipment) => CraftingEquipment,
            _ => CraftingMisc,
        };

    //ForCrafting typed overload
    public static RecipeBookCategory ForCrafting(CraftingBookCategory category)
        => ReferenceEquals(category, CraftingBookCategory.Building) ? CraftingBuildingBlocks
            : ReferenceEquals(category, CraftingBookCategory.Redstone) ? CraftingRedstone
            : ReferenceEquals(category, CraftingBookCategory.Equipment) ? CraftingEquipment
            : CraftingMisc;

    //ForCooking maps a cooking serializer id and cooking book category to its recipe book tab
    public static RecipeBookCategory ForCooking(string serializerId, string categoryName)
    {
        var category = CookingBookCategory.ByName(categoryName) ?? CookingBookCategory.Misc;
        var type = RecipeTypes.ResolveSerializerId(serializerId);
        if (ReferenceEquals(type, RecipeTypes.Smelting))
            return ReferenceEquals(category, CookingBookCategory.Food) ? FurnaceFood
                : ReferenceEquals(category, CookingBookCategory.Blocks) ? FurnaceBlocks
                : FurnaceMisc;
        if (ReferenceEquals(type, RecipeTypes.Blasting))
            return ReferenceEquals(category, CookingBookCategory.Blocks) ? BlastFurnaceBlocks
                : BlastFurnaceMisc;
        if (ReferenceEquals(type, RecipeTypes.Smoking))
            return SmokerFood;
        return Campfire;
    }

    //GetCategories returns the categories shown by a recipe book type in vanilla tab order
    public static IReadOnlyList<RecipeBookCategory> GetCategories(RecipeBookType bookType) => bookType switch
    {
        RecipeBookType.Crafting => new[] { CraftingEquipment, CraftingBuildingBlocks, CraftingMisc, CraftingRedstone },
        RecipeBookType.Furnace => new[] { FurnaceFood, FurnaceBlocks, FurnaceMisc },
        RecipeBookType.BlastFurnace => new[] { BlastFurnaceBlocks, BlastFurnaceMisc },
        RecipeBookType.Smoker => new[] { SmokerFood },
        _ => Array.Empty<RecipeBookCategory>(),
    };

    private static RecipeBookCategory Register(string id)
    {
        var category = new Category(Identifier.WithDefaultNamespace(id));
        var holder = Registry<RecipeBookCategory>.RegisterForHolder(BuiltInRegistries.RECIPE_BOOK_CATEGORY,
            category.Id, category);
        category.BuiltInRegistryHolder = holder;
        return category;
    }

    //Category plain category instance, maps to vanilla new RecipeBookCategory()
    private sealed class Category : RecipeBookCategory, ExtendedRecipeBookCategory
    {
        public Category(Identifier id) => Id = id;

        public Identifier Id { get; }

        public Reference<RecipeBookCategory>? BuiltInRegistryHolder { get; set; }

        public override string ToString() => Id.ToString();
    }
}
