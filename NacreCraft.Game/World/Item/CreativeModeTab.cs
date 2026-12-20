using NacreCraft.Game.World.Items.Component;
using NacreCraft.Registry;
using RegistryCreativeModeTab = NacreCraft.Registry.CreativeModeTab;
using ChatComponent = NacreCraft.Network.Chat.Component;

namespace NacreCraft.Game.World.Items;

//CreativeModeTab creative inventory tab, maps to vanilla net.minecraft.world.item.CreativeModeTab
//Holds identity, display metadata, icon and the generated item lists for the tab proper and the search tab
//Implements the Registry-layer CreativeModeTab marker interface so instances can live in BuiltInRegistries.CREATIVE_MODE_TAB
public sealed class CreativeModeTab : RegistryCreativeModeTab
{
    //DefaultBackground background texture used when a tab does not specify one
    public static readonly Identifier DefaultBackground = CreateTextureLocation("items");

    public enum Row
    {
        Top,
        Bottom,
    }

    public enum Type
    {
        Category,
        Inventory,
        Hotbar,
        Search,
    }

    //TabVisibility where an accepted stack appears, maps to vanilla CreativeModeTab.TabVisibility
    public enum TabVisibility
    {
        ParentAndSearchTabs,
        ParentTabOnly,
        SearchTabOnly,
    }

    //Output sink handed to a display items generator, maps to vanilla CreativeModeTab.Output
    public interface Output
    {
        void Accept(ItemStack stack, TabVisibility visibility);

        void Accept(ItemStack stack) => Accept(stack, TabVisibility.ParentAndSearchTabs);

        void Accept(Item item, TabVisibility visibility)
            => Accept(new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty), visibility);

        void Accept(Item item) => Accept(item, TabVisibility.ParentAndSearchTabs);

        void AcceptAll(IEnumerable<ItemStack> stacks, TabVisibility visibility)
        {
            foreach (var stack in stacks) Accept(stack, visibility);
        }

        void AcceptAll(IEnumerable<ItemStack> stacks) => AcceptAll(stacks, TabVisibility.ParentAndSearchTabs);
    }

    //DisplayItemsGenerator fills the tab, maps to vanilla CreativeModeTab.DisplayItemsGenerator
    public delegate void DisplayItemsGenerator(ItemDisplayParameters parameters, Output output);

    //ItemDisplayParameters parameters passed to the generator, maps to vanilla CreativeModeTab.ItemDisplayParameters
    public sealed record ItemDisplayParameters(bool HasPermissions)
    {
        public static readonly ItemDisplayParameters Default = new(true);
    }

    private readonly Func<ItemStack> _iconGenerator;
    private readonly DisplayItemsGenerator _displayItemsGenerator;
    private ItemStack? _iconItemStack;
    private IReadOnlyList<ItemStack> _displayItems = Array.Empty<ItemStack>();
    private IReadOnlyList<ItemStack> _searchTabDisplayItems = Array.Empty<ItemStack>();
    private bool _contentsBuilt;

    private CreativeModeTab(Builder builder)
    {
        Id = builder.TabId;
        TranslationKey = builder.TabTranslationKey;
        DisplayName = builder.TabDisplayName;
        RowPosition = builder.TabRow;
        Column = builder.TabColumn;
        TabType = builder.TabType;
        BackgroundTexture = builder.TabBackgroundTexture;
        CanScroll = builder.TabCanScroll;
        ShowTitle = builder.TabShowTitle;
        AlignedRight = builder.TabAlignedRight;
        IsOperatorTab = builder.TabIsOperatorTab;
        _iconGenerator = builder.TabIconGenerator;
        _displayItemsGenerator = builder.TabDisplayItemsGenerator;
    }

    //Id registry name of this tab
    public Identifier Id { get; }

    //TranslationKey translation key of the display name
    public string TranslationKey { get; }

    //DisplayName component shown as the tab title
    public ChatComponent DisplayName { get; }

    //Row/Column tab placement in the creative inventory grid
    public Row RowPosition { get; }
    public int Column { get; }

    //TabType tab kind deciding how the client lays out the tab contents
    public Type TabType { get; }

    //HasSearchBar whether the tab shows the search bar
    public bool HasSearchBar => TabType == Type.Search;

    //IsOperatorTab whether the tab content requires operator permissions
    public bool IsOperatorTab { get; }

    public Identifier BackgroundTexture { get; }
    public bool CanScroll { get; }
    public bool ShowTitle { get; }
    public bool AlignedRight { get; }

    //BuiltInRegistryHolder holder bound when the tab is registered into BuiltInRegistries.CREATIVE_MODE_TAB
    public Reference<RegistryCreativeModeTab>? BuiltInRegistryHolder { get; internal set; }

    //DisplayItems items displayed in this tab in generation order
    public IReadOnlyList<ItemStack> DisplayItems
    {
        get
        {
            EnsureBuilt();
            return _displayItems;
        }
    }

    //SearchTabDisplayItems items contributed to the search tab in generation order
    public IReadOnlyList<ItemStack> SearchTabDisplayItems
    {
        get
        {
            EnsureBuilt();
            return _searchTabDisplayItems;
        }
    }

    //GetIconItem returns the tab icon stack
    public ItemStack GetIconItem()
    {
        if (_iconItemStack is null) _iconItemStack = _iconGenerator();
        return _iconItemStack;
    }

    //Icon the tab icon stack, same value as GetIconItem
    public ItemStack Icon => GetIconItem();

    //HasAnyItems whether the tab currently holds display items
    public bool HasAnyItems => _displayItems.Count > 0;

    //ShouldDisplay whether the tab is shown in the creative screen, empty category tabs are hidden
    public bool ShouldDisplay => TabType != Type.Category || HasAnyItems;

    //BuildContents runs the display items generator with the given parameters, replacing the previous contents
    public void BuildContents(ItemDisplayParameters parameters)
    {
        var builder = new ItemDisplayBuilder(this);
        _displayItemsGenerator(parameters, builder);
        _displayItems = builder.TabContents;
        _searchTabDisplayItems = builder.SearchTabContents;
        _contentsBuilt = true;
    }

    //Contains whether the item appears in the search tab contents
    public bool Contains(ItemStack stack)
    {
        EnsureBuilt();
        foreach (var item in _searchTabDisplayItems)
            if (ReferenceEquals(item.GetItem(), stack.GetItem())) return true;
        return false;
    }

    private void EnsureBuilt()
    {
        if (_contentsBuilt) return;
        BuildContents(ItemDisplayParameters.Default);
    }

    //CreateTextureLocation builds the vanilla creative inventory texture path for the given texture name
    public static Identifier CreateTextureLocation(string name)
        => Identifier.WithDefaultNamespace("textures/gui/container/creative_inventory/tab_" + name + ".png");

    //Builder fluent builder for CreativeModeTab, maps to vanilla CreativeModeTab.Builder
    public static Builder CreateBuilder(Row row, int column) => new(row, column);

    //Builder creates a builder at the given row and column
    public static Builder CreateBuilder(Row row, int column, Identifier id) => new(row, column, id);

    //AcceptItemId resolves an item id in the default namespace and accepts it into the output; missing items are skipped
    public static void AcceptItemId(Output output, string itemId, TabVisibility visibility = TabVisibility.ParentAndSearchTabs)
    {
        if (ResolveItem(itemId) is { } stack) output.Accept(stack, visibility);
    }

    //AcceptItemIds accepts a sequence of item ids in order, filtering against the server item registry
    public static void AcceptItemIds(Output output, IEnumerable<string> itemIds,
        TabVisibility visibility = TabVisibility.ParentAndSearchTabs)
    {
        foreach (var itemId in itemIds) AcceptItemId(output, itemId, visibility);
    }

    //ResolveItem resolves an item id in the default namespace into a single-item stack; null when the item is not registered
    public static ItemStack? ResolveItem(string itemId)
    {
        var id = Identifier.TryParse(itemId) ?? Identifier.WithDefaultNamespace(itemId);
        if (!BuiltInRegistries.ITEM.ContainsKey(id)) return null;
        var item = BuiltInRegistries.ITEM.GetValue(id);
        if (item is null || ReferenceEquals(item, Items.AIR)) return null;
        return new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
    }

    public sealed class Builder
    {
        private readonly Row _row;
        private readonly int _column;
        private Identifier _id = Identifier.WithDefaultNamespace("building_blocks");
        private string _translationKey = string.Empty;
        private ChatComponent _displayName = ChatComponent.Empty();
        private Func<ItemStack> _iconGenerator = () => ItemStack.Empty;
        private DisplayItemsGenerator _displayItemsGenerator = EmptyDisplayItemsGenerator;
        private Identifier _backgroundTexture = DefaultBackground;
        private bool _canScroll = true;
        private bool _showTitle = true;
        private bool _alignedRight;
        private Type _tabType = Type.Category;
        private bool _operatorTab;

        public Builder(Row row, int column)
        {
            _row = row;
            _column = column;
        }

        public Builder(Row row, int column, Identifier id) : this(row, column) => _id = id;

        internal Identifier TabId => _id;
        internal string TabTranslationKey => _translationKey;
        internal ChatComponent TabDisplayName => _displayName;
        internal Row TabRow => _row;
        internal int TabColumn => _column;
        internal Type TabType => _tabType;
        internal Identifier TabBackgroundTexture => _backgroundTexture;
        internal bool TabCanScroll => _canScroll;
        internal bool TabShowTitle => _showTitle;
        internal bool TabAlignedRight => _alignedRight;
        internal bool TabIsOperatorTab => _operatorTab;
        internal Func<ItemStack> TabIconGenerator => _iconGenerator;
        internal DisplayItemsGenerator TabDisplayItemsGenerator => _displayItemsGenerator;

        //Id sets the tab registry id
        public Builder Id(Identifier id)
        {
            _id = id;
            return this;
        }

        //Id sets the tab registry id from a default-namespace path
        public Builder Id(string path)
        {
            _id = Identifier.WithDefaultNamespace(path);
            return this;
        }

        //Title sets the translation key and display name of the tab
        public Builder Title(string translationKey)
        {
            _translationKey = translationKey;
            _displayName = ChatComponent.Translatable(translationKey);
            return this;
        }

        //Title sets the display name directly
        public Builder Title(ChatComponent displayName)
        {
            _displayName = displayName;
            return this;
        }

        //Icon supplies the icon stack generator
        public Builder Icon(Func<ItemStack> iconGenerator)
        {
            _iconGenerator = iconGenerator;
            return this;
        }

        //Icon uses an item as the tab icon
        public Builder Icon(Item item)
        {
            _iconGenerator = () => new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
            return this;
        }

        //Icon resolves an item id in the default namespace as the tab icon; throws when it is not registered
        public Builder Icon(string itemId)
        {
            _iconGenerator = () => ResolveItem(itemId)
                ?? throw new InvalidOperationException($"Creative tab icon item is not registered: {itemId}");
            return this;
        }

        //DisplayItems installs the display items generator
        public Builder DisplayItems(DisplayItemsGenerator displayItemsGenerator)
        {
            _displayItemsGenerator = displayItemsGenerator;
            return this;
        }

        //DisplayItems installs a generator that accepts the given item ids in order
        public Builder DisplayItems(IEnumerable<string> itemIds)
        {
            var ids = itemIds.ToArray();
            _displayItemsGenerator = (_, output) => AcceptItemIds(output, ids);
            return this;
        }

        public Builder AlignedRight()
        {
            _alignedRight = true;
            return this;
        }

        public Builder HideTitle()
        {
            _showTitle = false;
            return this;
        }

        public Builder NoScrollBar()
        {
            _canScroll = false;
            return this;
        }

        //WithType sets the tab kind
        public Builder WithType(Type type)
        {
            _tabType = type;
            return this;
        }

        public Builder BackgroundTexture(Identifier backgroundTexture)
        {
            _backgroundTexture = backgroundTexture;
            return this;
        }

        public Builder OperatorTab(bool isOperatorTab = true)
        {
            _operatorTab = isOperatorTab;
            return this;
        }

        public CreativeModeTab Build()
        {
            if ((_tabType == Type.Hotbar || _tabType == Type.Inventory)
                && _displayItemsGenerator != EmptyDisplayItemsGenerator)
                throw new InvalidOperationException("Special tabs can't have display items");
            return new CreativeModeTab(this);
        }

        private static readonly DisplayItemsGenerator EmptyDisplayItemsGenerator = (_, _) => { };
    }

    private sealed class ItemDisplayBuilder : Output
    {
        private readonly HashSet<string> _tabKeys = new(StringComparer.Ordinal);
        private readonly HashSet<string> _searchKeys = new(StringComparer.Ordinal);
        public readonly List<ItemStack> TabContents = new();
        public readonly List<ItemStack> SearchTabContents = new();

        public ItemDisplayBuilder(CreativeModeTab tab)
        {
        }

        public void Accept(ItemStack stack, TabVisibility visibility)
        {
            if (stack.IsEmpty()) return;
            if (stack.GetCount() != 1)
                throw new InvalidOperationException("Stack size must be exactly 1");
            var key = StackKey(stack);
            switch (visibility)
            {
                case TabVisibility.ParentAndSearchTabs:
                    if (_tabKeys.Add(key)) TabContents.Add(stack);
                    if (_searchKeys.Add(key)) SearchTabContents.Add(stack);
                    break;
                case TabVisibility.ParentTabOnly:
                    if (_tabKeys.Add(key)) TabContents.Add(stack);
                    break;
                case TabVisibility.SearchTabOnly:
                    if (_searchKeys.Add(key)) SearchTabContents.Add(stack);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(visibility), visibility, null);
            }
        }

        private static string StackKey(ItemStack stack) => stack.GetItem().Id.ToString();
    }
}
