using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items;

//CreativeModeTabs the built-in creative inventory tabs, maps to vanilla net.minecraft.world.item.CreativeModeTabs
//The vanilla item lists are client build data; NC keeps the tab identities and display metadata until the item group registry lands
public static class CreativeModeTabs
{
    public static readonly Identifier BuildingBlocks = Create("building_blocks");
    public static readonly Identifier ColoredBlocks = Create("colored_blocks");
    public static readonly Identifier NaturalBlocks = Create("natural_blocks");
    public static readonly Identifier FunctionalBlocks = Create("functional_blocks");
    public static readonly Identifier RedstoneBlocks = Create("redstone_blocks");
    public static readonly Identifier ToolsAndUtilities = Create("tools_and_utilities");
    public static readonly Identifier Combat = Create("combat");
    public static readonly Identifier FoodAndDrinks = Create("food_and_drinks");
    public static readonly Identifier Ingredients = Create("ingredients");
    public static readonly Identifier SpawnEggs = Create("spawn_eggs");
    public static readonly Identifier OpBlocks = Create("op_blocks");
    public static readonly Identifier Inventory = Create("inventory");
    public static readonly Identifier Search = Create("search");
    public static readonly Identifier Hotbar = Create("hotbar");

    public static readonly IReadOnlyList<Tab> All = new[]
    {
        new Tab(BuildingBlocks, "itemGroup.buildingBlocks", false, false),
        new Tab(ColoredBlocks, "itemGroup.coloredBlocks", false, false),
        new Tab(NaturalBlocks, "itemGroup.natural", false, false),
        new Tab(FunctionalBlocks, "itemGroup.functional", false, false),
        new Tab(RedstoneBlocks, "itemGroup.redstone", false, false),
        new Tab(ToolsAndUtilities, "itemGroup.tools", false, false),
        new Tab(Combat, "itemGroup.combat", false, false),
        new Tab(FoodAndDrinks, "itemGroup.food", false, false),
        new Tab(Ingredients, "itemGroup.ingredients", false, false),
        new Tab(SpawnEggs, "itemGroup.spawnEggs", false, false),
        new Tab(OpBlocks, "itemGroup.op", false, true),
        new Tab(Inventory, "itemGroup.inventory", false, false),
        new Tab(Search, "itemGroup.search", true, false),
        new Tab(Hotbar, "itemGroup.hotbar", false, false),
    };

    private static Identifier Create(string path) => Identifier.WithDefaultNamespace(path);

    //Tab one creative tab identity and display metadata, maps to vanilla CreativeModeTab
    public sealed record Tab(Identifier Id, string TranslationKey, bool HasSearchBar, bool IsOperatorTab);
}
