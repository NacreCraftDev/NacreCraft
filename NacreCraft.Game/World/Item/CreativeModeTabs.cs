using NacreCraft.Registry;
using RegistryCreativeModeTab = NacreCraft.Registry.CreativeModeTab;
using CreativeTabType = NacreCraft.Game.World.Items.CreativeModeTab.Type;

namespace NacreCraft.Game.World.Items;

//CreativeModeTabs the built-in creative inventory tabs, maps to vanilla net.minecraft.world.item.CreativeModeTabs
//Identifiers, metadata records and the real CreativeModeTab models are all kept; Tabs holds the model instances registered in BuiltInRegistries.CREATIVE_MODE_TAB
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

    //All metadata records kept for existing callers; Tabs/AllTabs below carry the full models with item lists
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

    //Tabs the real built-in creative tabs registered into BuiltInRegistries.CREATIVE_MODE_TAB in vanilla declaration order
    public static readonly IReadOnlyList<CreativeModeTab> Tabs = BuildTabs();

    //AllTabs alias of Tabs
    public static IReadOnlyList<CreativeModeTab> AllTabs => Tabs;

    private static readonly Dictionary<Identifier, CreativeModeTab> TabsById =
        Tabs.ToDictionary(tab => tab.Id);

    private static bool _bootstrapped;

    private static Identifier Create(string path) => Identifier.WithDefaultNamespace(path);

    //Bootstrap forces static initialization and builds the item contents of every tab
    //Must run after Items.Bootstrap populates the item registry and before the registries freeze
    public static void Bootstrap()
    {
        if (_bootstrapped) return;
        _bootstrapped = true;
        RebuildContents(hasPermissions: true);
    }

    //RebuildContents rebuilds every tab's display item lists, the search tab is built after the others so it can collect them
    public static void RebuildContents(bool hasPermissions = true)
    {
        var parameters = new CreativeModeTab.ItemDisplayParameters(hasPermissions);
        foreach (var tab in Tabs)
            if (tab.TabType != CreativeTabType.Search) tab.BuildContents(parameters);
        foreach (var tab in Tabs)
            if (tab.TabType == CreativeTabType.Search) tab.BuildContents(parameters);
    }

    //GetTab returns the real tab model by its registry id, null when unknown
    public static CreativeModeTab? GetTab(Identifier id)
        => TabsById.GetValueOrDefault(id);

    //GetTab by default-namespace path
    public static CreativeModeTab? GetTab(string path)
        => GetTab(Identifier.WithDefaultNamespace(path));

    //GetTabOrThrow returns the real tab model by its registry id
    public static CreativeModeTab GetTabOrThrow(Identifier id)
        => GetTab(id) ?? throw new InvalidOperationException($"Unknown creative tab: {id}");

    //TryGetTab vanilla-style lookup returning whether the tab exists
    public static bool TryGetTab(Identifier id, out CreativeModeTab? tab)
    {
        tab = GetTab(id);
        return tab is not null;
    }

    //DefaultTab the building blocks tab, maps to vanilla CreativeModeTabs.getDefaultTab
    public static CreativeModeTab DefaultTab => GetTabOrThrow(BuildingBlocks);

    //GetDisplayItems returns the display item list of the tab with the given id
    public static IReadOnlyList<ItemStack> GetDisplayItems(Identifier tabId)
        => GetTabOrThrow(tabId).DisplayItems;

    //GetDisplayItems by default-namespace path
    public static IReadOnlyList<ItemStack> GetDisplayItems(string tabPath)
        => GetDisplayItems(Identifier.WithDefaultNamespace(tabPath));

    //GetSearchTabDisplayItems returns the search tab contribution of the tab with the given id
    public static IReadOnlyList<ItemStack> GetSearchTabDisplayItems(Identifier tabId)
        => GetTabOrThrow(tabId).SearchTabDisplayItems;

    //GetSearchItems returns the items shown in the search tab
    public static IReadOnlyList<ItemStack> GetSearchItems()
        => GetTabOrThrow(Search).DisplayItems;

    private static IReadOnlyList<CreativeModeTab> BuildTabs()
    {
        var tabs = new List<CreativeModeTab>(14)
        {
            CreateCategoryTab(BuildingBlocks, "itemGroup.buildingBlocks", CreativeModeTab.Row.Top, 0,
                "bricks", CreativeModeTabsData.BuildingBlocks),
            CreateCategoryTab(ColoredBlocks, "itemGroup.coloredBlocks", CreativeModeTab.Row.Top, 1,
                "cyan_wool", CreativeModeTabsData.ColoredBlocks),
            CreateCategoryTab(NaturalBlocks, "itemGroup.natural", CreativeModeTab.Row.Top, 2,
                "grass_block", CreativeModeTabsData.NaturalBlocks),
            CreateCategoryTab(FunctionalBlocks, "itemGroup.functional", CreativeModeTab.Row.Top, 3,
                "oak_sign", CreativeModeTabsData.FunctionalBlocks),
            CreateCategoryTab(RedstoneBlocks, "itemGroup.redstone", CreativeModeTab.Row.Top, 4,
                "redstone", CreativeModeTabsData.RedstoneBlocks),
            CreativeModeTab.CreateBuilder(CreativeModeTab.Row.Top, 5, Hotbar)
                .Title("itemGroup.hotbar")
                .Icon("bookshelf")
                .AlignedRight()
                .WithType(CreativeTabType.Hotbar)
                .Build(),
            CreativeModeTab.CreateBuilder(CreativeModeTab.Row.Top, 6, Search)
                .Title("itemGroup.search")
                .Icon("compass")
                .DisplayItems((_, output) =>
                {
                    foreach (var tab in Tabs)
                    {
                        if (tab.TabType == CreativeTabType.Search) continue;
                        output.AcceptAll(tab.SearchTabDisplayItems);
                    }
                })
                .BackgroundTexture(CreativeModeTab.CreateTextureLocation("item_search"))
                .AlignedRight()
                .WithType(CreativeTabType.Search)
                .Build(),
            CreateCategoryTab(ToolsAndUtilities, "itemGroup.tools", CreativeModeTab.Row.Bottom, 0,
                "diamond_pickaxe", CreativeModeTabsData.ToolsAndUtilities),
            CreateCategoryTab(Combat, "itemGroup.combat", CreativeModeTab.Row.Bottom, 1,
                "netherite_sword", CreativeModeTabsData.Combat),
            CreateCategoryTab(FoodAndDrinks, "itemGroup.food", CreativeModeTab.Row.Bottom, 2,
                "golden_apple", CreativeModeTabsData.FoodAndDrinks),
            CreateCategoryTab(Ingredients, "itemGroup.ingredients", CreativeModeTab.Row.Bottom, 3,
                "iron_ingot", CreativeModeTabsData.Ingredients),
            CreateCategoryTab(SpawnEggs, "itemGroup.spawnEggs", CreativeModeTab.Row.Bottom, 4,
                "creeper_spawn_egg", CreativeModeTabsData.SpawnEggs),
            CreateCategoryTab(OpBlocks, "itemGroup.op", CreativeModeTab.Row.Bottom, 5,
                "command_block", CreativeModeTabsData.OpBlocks, operatorTab: true),
            CreativeModeTab.CreateBuilder(CreativeModeTab.Row.Bottom, 6, Inventory)
                .Title("itemGroup.inventory")
                .Icon("chest")
                .BackgroundTexture(CreativeModeTab.CreateTextureLocation("inventory"))
                .HideTitle()
                .AlignedRight()
                .WithType(CreativeTabType.Inventory)
                .NoScrollBar()
                .Build(),
        };

        foreach (var tab in tabs)
        {
            var holder = Registry<RegistryCreativeModeTab>.RegisterForHolder(
                BuiltInRegistries.CREATIVE_MODE_TAB, tab.Id, tab);
            tab.BuiltInRegistryHolder = holder;
        }
        return tabs;
    }

    private static CreativeModeTab CreateCategoryTab(Identifier id, string translationKey,
        CreativeModeTab.Row row, int column, string iconId, string[] itemIds, bool operatorTab = false)
    {
        var builder = CreativeModeTab.CreateBuilder(row, column, id)
            .Title(translationKey)
            .Icon(iconId)
            .DisplayItems((parameters, output) =>
            {
                if (operatorTab && !parameters.HasPermissions) return;
                CreativeModeTab.AcceptItemIds(output, itemIds);
            });
        if (operatorTab) builder.OperatorTab();
        return builder.Build();
    }

    //Tab one creative tab identity and display metadata, maps to vanilla CreativeModeTab
    public sealed record Tab(Identifier Id, string TranslationKey, bool HasSearchBar, bool IsOperatorTab)
    {
        //Model the real CreativeModeTab instance with item lists
        public CreativeModeTab Model => CreativeModeTabs.GetTabOrThrow(Id);
    }
}
