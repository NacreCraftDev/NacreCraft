using System.IO;
using System.Text.Json.Nodes;
using NacreCraft.Codec;
using NacreCraft.Game.World.Crafting.Display;
using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Resources;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Crafting;

//RecipeManager recipe manager, maps to vanilla RecipeManager
//Reads the datapack recipe directory into in-memory tables and serves crafting, cooking, stonecutter, recipe book display and property set queries
public sealed class RecipeManager : RecipeAccess
{
    //Active the currently active recipe manager, set when the server wires up, menus read it to compute crafting results
    public static RecipeManager? Active { get; set; }

    //RecipeFolder recipe data directory, maps to vanilla FileToIdConverter.registry(Registries.RECIPE)
    private const string RecipeFolder = "recipe";

    private readonly Dictionary<Identifier, RecipeHolder> _byId = new();
    private readonly List<RecipeHolder> _all = new();
    //Recipes indexed by the real RecipeType registry element, replacing the old raw serializer string buckets
    private readonly Dictionary<RecipeType<object>, List<RecipeHolder>> _byType = new();
    //Holds only crafting recipes, the grid rescans on every change, cooking and stonecutting are kept out
    private readonly List<CraftingRecipe> _crafting = new();
    //Stonecutter recipes are queried by input item; there are fewer than crafting recipes and they are also scanned linearly
    private readonly List<StonecutterRecipe> _stonecutting = new();
    //Cooking recipes bucketed by RecipeType (Smelting/Blasting/Smoking/CampfireCooking)
    private readonly Dictionary<RecipeType<object>, List<AbstractCookingRecipe>> _cooking = new();
    //Recipe property sets used by smithing and furnace menus, maps to vanilla finalizeRecipeLoading
    private readonly Dictionary<Identifier, RecipePropertySet> _propertySets = new();
    //Selectable stonecutter recipes sent to the client, maps to vanilla stonecutterRecipes
    private SelectableRecipe.SingleInputSet _stonecutterRecipeSet = SelectableRecipe.SingleInputSet.Empty;
    //Every recipe display indexed by display id, maps to vanilla allDisplays
    private List<ServerDisplayInfo> _allDisplays = new();
    //Displays grouped by their parent recipe id, maps to vanilla recipeToDisplay
    private Dictionary<Identifier, List<ServerDisplayInfo>> _recipeToDisplay = new();
    //Recipes grouped by recipe book category
    private Dictionary<RecipeBookCategory, List<RecipeHolder>> _byCategory = new();

    //Count number of loaded recipes
    public int Count => _byId.Count;

    //StonecutterRecipeCount number of loaded stonecutter recipes
    public int StonecutterRecipeCount => _stonecutting.Count;

    //CookingRecipeCount number of loaded cooking recipes (all four variants combined)
    public int CookingRecipeCount
    {
        get
        {
            var total = 0;
            foreach (var list in _cooking.Values) total += list.Count;
            return total;
        }
    }

    //DisplayCount number of recipe display entries
    public int DisplayCount => _allDisplays.Count;

    //AllDisplays all display entries in display id order
    public IReadOnlyList<ServerDisplayInfo> AllDisplays => _allDisplays;

    //PropertySets all built property sets keyed by their registry identifier
    public IReadOnlyDictionary<Identifier, RecipePropertySet> PropertySets => _propertySets;

    //GetRecipes all loaded recipes in load order
    public IReadOnlyList<RecipeHolder> GetRecipes() => _all;

    //Load scans the recipe directory of all datapacks; a single file failure only logs an error and does not stop the rest
    public LoadResult Load(ResourceManager resourceManager)
    {
        _byId.Clear();
        _all.Clear();
        _byType.Clear();
        _crafting.Clear();
        _stonecutting.Clear();
        _cooking.Clear();
        _propertySets.Clear();
        _stonecutterRecipeSet = SelectableRecipe.SingleInputSet.Empty;
        _allDisplays = new List<ServerDisplayInfo>();
        _recipeToDisplay = new Dictionary<Identifier, List<ServerDisplayInfo>>();
        _byCategory = new Dictionary<RecipeBookCategory, List<RecipeHolder>>();
        var errors = new List<string>();
        var prefix = RecipeFolder + "/";
        foreach (var ns in resourceManager.GetNamespaces(PackType.ServerData))
            foreach (var resource in resourceManager.ListResources(PackType.ServerData, ns, RecipeFolder))
            {
                var path = resource.Location.Path;
                if (!path.StartsWith(prefix, StringComparison.Ordinal)) continue;
                var recipePath = path[prefix.Length..];
                if (!recipePath.EndsWith(".json", StringComparison.Ordinal)) continue;
                recipePath = recipePath[..^5];
                if (recipePath.Length == 0) continue;
                var id = Identifier.FromNamespaceAndPath(resource.Location.Namespace, recipePath);
                if (!TryLoadOne(resource, id, out var error)) errors.Add(error!);
            }
        FinalizeLoading();
        return new LoadResult(_byId.Count, errors);
    }

    //GetCraftingResult computes the output from the crafting grid, returns an empty stack when nothing hits
    public ItemStack GetCraftingResult(CraftingInput input, ServerLevel? level = null)
    {
        if (input.IsEmpty) return ItemStack.Empty;
        foreach (var recipe in _crafting)
            if (recipe.Matches(input, level))
                return recipe.Assemble(input, level);
        return ItemStack.Empty;
    }

    //GetStonecutterRecipes returns all stonecutter recipes usable for the input, maps to vanilla stonecutterRecipes().selectByInput
    //The client selection list shows them in the returned order, which is the datapack load order
    public IReadOnlyList<StonecutterRecipe> GetStonecutterRecipes(ItemStack input)
    {
        if (input.IsEmpty()) return Array.Empty<StonecutterRecipe>();
        var stock = new SingleRecipeInput(input);
        var matches = new List<StonecutterRecipe>();
        foreach (var recipe in _stonecutting)
            if (recipe.Matches(stock)) matches.Add(recipe);
        return matches;
    }

    //GetStonecutterSelectableRecipes returns the selectable entries for the input, maps to SelectableRecipe.SingleInputSet.selectByInput
    public SelectableRecipe.SingleInputSet GetStonecutterSelectableRecipes(ItemStack input)
        => input.IsEmpty() ? SelectableRecipe.SingleInputSet.Empty : _stonecutterRecipeSet.SelectByInput(input);

    //FindCraftingRecipe returns the first crafting recipe matching the grid, maps to vanilla RecipeManager.getRecipeFor
    //The last-hit cache in RecipeCache wraps this lookup
    public RecipeHolder? FindCraftingRecipe(CraftingInput input, ServerLevel? level = null)
    {
        if (input.IsEmpty) return null;
        foreach (var holder in _byId.Values)
            if (holder.Value is CraftingRecipe recipe && recipe.Matches(input, level))
                return holder;
        return null;
    }

    //FindRecipeFor looks up the first recipe of a type matching the input
    public RecipeHolder? FindRecipeFor(RecipeType<object> type, RecipeInput input)
    {
        if (input.IsEmpty) return null;
        if (!_byType.TryGetValue(type, out var recipes)) return null;
        foreach (var holder in recipes)
            if (Matches(holder.Value, input)) return holder;
        return null;
    }

    //FindRecipeFor looks up a recipe by serializer id or recipe type id
    public RecipeHolder? FindRecipeFor(string type, RecipeInput input)
    {
        var recipeType = RecipeTypes.ResolveSerializerId(type) ?? RecipeTypes.Get(type);
        if (recipeType is not null) return FindRecipeFor(recipeType, input);
        if (input.IsEmpty) return null;
        foreach (var holder in _all)
            if (holder.Value.Type == type && Matches(holder.Value, input)) return holder;
        return null;
    }

    //GetRecipeFor vanilla-named alias of FindRecipeFor by recipe type
    public RecipeHolder? GetRecipeFor(RecipeType<object> type, RecipeInput input) => FindRecipeFor(type, input);

    //GetRecipeFor by serializer id or recipe type id
    public RecipeHolder? GetRecipeFor(string type, RecipeInput input) => FindRecipeFor(type, input);

    //GetRecipe returns a recipe by id
    public RecipeHolder? GetRecipe(Identifier id)
        => _byId.TryGetValue(id, out var holder) ? holder : null;

    //ByKey vanilla-named alias of GetRecipe
    public RecipeHolder? ByKey(Identifier id) => GetRecipe(id);

    //GetRecipesByType returns all recipes of the given recipe type
    public IReadOnlyList<RecipeHolder> GetRecipesByType(RecipeType<object> type)
        => _byType.TryGetValue(type, out var list) ? list : Array.Empty<RecipeHolder>();

    //GetRecipesByType by serializer id or recipe type id
    public IReadOnlyList<RecipeHolder> GetRecipesByType(string type)
    {
        var resolved = RecipeTypes.ResolveSerializerId(type) ?? RecipeTypes.Get(type);
        if (resolved is not null && _byType.TryGetValue(resolved, out var list))
            return list;
        var fallback = new List<RecipeHolder>();
        foreach (var holder in _all)
            if (holder.Value.Type == type) fallback.Add(holder);
        return fallback;
    }

    //GetRecipesByCategory returns all recipes in a recipe book category
    public IReadOnlyList<RecipeHolder> GetRecipesByCategory(RecipeBookCategory category)
        => _byCategory.TryGetValue(category, out var list) ? list : Array.Empty<RecipeHolder>();

    //GetRecipesByCategory filtered by recipe type
    public IReadOnlyList<RecipeHolder> GetRecipesByCategory(RecipeBookCategory category, RecipeType<object> type)
    {
        if (!_byCategory.TryGetValue(category, out var list)) return Array.Empty<RecipeHolder>();
        var matches = new List<RecipeHolder>();
        foreach (var holder in list)
            if (ReferenceEquals(holder.Value.RecipeType, type)) matches.Add(holder);
        return matches;
    }

    //GetCookingRecipe looks up a recipe by cooking type path or serializer id and input item
    public AbstractCookingRecipe? GetCookingRecipe(string type, ItemStack input)
        => GetCookingRecipe(RecipeTypes.ResolveSerializerId(type) ?? RecipeTypes.Get(type), input);

    //GetCookingRecipe typed overload
    public AbstractCookingRecipe? GetCookingRecipe(RecipeType<object>? type, ItemStack input)
    {
        if (input.IsEmpty() || type is null) return null;
        if (!_cooking.TryGetValue(type, out var list)) return null;
        var stock = new SingleRecipeInput(input);
        foreach (var recipe in list)
            if (recipe.Matches(stock)) return recipe;
        return null;
    }

    //GetRecipeFromDisplay resolves a PlaceRecipe/SeenRecipe display ordinal to its display entry and parent recipe
    public ServerDisplayInfo? GetRecipeFromDisplay(int displayId)
        => (uint)displayId < (uint)_allDisplays.Count ? _allDisplays[displayId] : null;

    //GetRecipeFromDisplay typed overload
    public ServerDisplayInfo? GetRecipeFromDisplay(RecipeDisplayId id) => GetRecipeFromDisplay(id.Index);

    //GetRecipeForDisplay resolves a display ordinal to its parent recipe holder, null when out of range
    public RecipeHolder? GetRecipeForDisplay(int displayId) => GetRecipeFromDisplay(displayId)?.Parent;

    //ResolvePlaceRecipe resolves ServerboundPlaceRecipePacket.Recipe to its parent recipe holder
    public RecipeHolder? ResolvePlaceRecipe(int displayOrdinal) => GetRecipeForDisplay(displayOrdinal);

    //ResolveSeenRecipe resolves ServerboundRecipeBookSeenRecipePacket.Recipe to its parent recipe holder
    public RecipeHolder? ResolveSeenRecipe(int displayOrdinal) => GetRecipeForDisplay(displayOrdinal);

    //ListDisplaysForRecipe invokes the callback for every display entry of a recipe, maps to vanilla listDisplaysForRecipe
    public void ListDisplaysForRecipe(Identifier recipeId, Action<RecipeDisplayEntry> output)
    {
        if (!_recipeToDisplay.TryGetValue(recipeId, out var list)) return;
        foreach (var info in list) output(info.Display);
    }

    //GetDisplaysForRecipe returns all display entries of a recipe
    public IReadOnlyList<RecipeDisplayEntry> GetDisplaysForRecipe(Identifier recipeId)
    {
        if (!_recipeToDisplay.TryGetValue(recipeId, out var list)) return Array.Empty<RecipeDisplayEntry>();
        var result = new List<RecipeDisplayEntry>(list.Count);
        foreach (var info in list) result.Add(info.Display);
        return result;
    }

    //RecipeAccess.PropertySet returns the property set under the key or the empty set
    public RecipePropertySet PropertySet(Identifier key)
        => _propertySets.TryGetValue(key, out var set) ? set : RecipePropertySet.Empty;

    //GetPropertySet alias of PropertySet
    public RecipePropertySet GetPropertySet(Identifier key) => PropertySet(key);

    //RecipeAccess.StonecutterRecipes returns the selectable stonecutter recipe set
    public SelectableRecipe.SingleInputSet StonecutterRecipes() => _stonecutterRecipeSet;

    //GetSynchronizedStonecutterRecipes alias of StonecutterRecipes, maps to vanilla getSynchronizedStonecutterRecipes
    public SelectableRecipe.SingleInputSet GetSynchronizedStonecutterRecipes() => _stonecutterRecipeSet;

    //GetSynchronizedItemProperties returns the property sets map, maps to vanilla getSynchronizedItemProperties
    public IReadOnlyDictionary<Identifier, RecipePropertySet> GetSynchronizedItemProperties() => _propertySets;

    //GetPropertySetData converts the property sets to wire records with item registry ids
    public List<NacreCraft.Game.Network.Protocol.Game.RecipePropertySetData> GetPropertySetData()
    {
        var result = new List<NacreCraft.Game.Network.Protocol.Game.RecipePropertySetData>(_propertySets.Count);
        foreach (var (key, set) in _propertySets)
        {
            var itemIds = new List<int>();
            foreach (var holder in set.Items)
                itemIds.Add(BuiltInRegistries.ITEM.GetId(holder.Value));
            result.Add(new NacreCraft.Game.Network.Protocol.Game.RecipePropertySetData(key, itemIds));
        }
        return result;
    }

    //CreateUpdateRecipesPacket builds the clientbound recipe update packet from the synced property sets and stonecutter list
    public NacreCraft.Game.Network.Protocol.Game.ClientboundUpdateRecipesPacket CreateUpdateRecipesPacket()
        => new(GetPropertySetData(), _stonecutterRecipeSet);

    //Matches checks a recipe against any recipe input kind
    public static bool Matches(IRecipe recipe, RecipeInput input) => recipe switch
    {
        CraftingRecipe crafting when input is CraftingInput craftingInput => crafting.Matches(craftingInput),
        SingleItemRecipe single when input is SingleRecipeInput singleInput => single.Matches(singleInput),
        SmithingRecipe smithing when input is SmithingRecipeInput smithingInput => smithing.Matches(smithingInput),
        _ => false,
    };

    //TryLoadOne reads a single recipe file and dispatches parsing by type, only writes to the in-memory table on success
    //Maps to the dispatch-by-RecipeSerializer table in vanilla, unknown types only log an error
    private bool TryLoadOne(Resource resource, Identifier id, out string? error)
    {
        error = null;
        try
        {
            using var stream = resource.Open();
            var json = JsonOps.Parse(stream);
            if (!json.Result().IsPresent)
            {
                error = $"{id}: JSON parse failed {Describe(json)}";
                return false;
            }
            var node = json.GetOrThrow();
            var type = RecipeCodec.ReadType(JsonOps.Instance, node);
            if (!type.Result().IsPresent)
            {
                error = $"{id}: {Describe(type)}";
                return false;
            }
            switch (type.GetOrThrow())
            {
                case ShapedRecipe.SerializerId:
                case ShapelessRecipe.SerializerId:
                    return TryLoadCrafting(node, id, out error);
                case StonecutterRecipe.SerializerId:
                    return TryLoadStonecutter(node, id, out error);
                case SmeltingRecipe.SerializerId:
                case BlastingRecipe.SerializerId:
                case SmokingRecipe.SerializerId:
                case CampfireCookingRecipe.SerializerId:
                    return TryLoadCooking(node, id, type.GetOrThrow(), out error);
                default:
                    error = $"{id}: unsupported recipe type {type.GetOrThrow()}";
                    return false;
            }
        }
        catch (Exception e)
        {
            error = $"{id}: {e.Message}";
            return false;
        }
    }

    //TryLoadCrafting reads a crafting recipe
    private bool TryLoadCrafting(JsonNode? node, Identifier id, out string? error)
    {
        var parsed = RecipeCodec.Instance.Parse(JsonOps.Instance, node);
        if (!parsed.Result().IsPresent)
        {
            error = $"{id}: {Describe(parsed)}";
            return false;
        }
        error = null;
        AddRecipe(id, parsed.GetOrThrow());
        return true;
    }

    //TryLoadStonecutter reads a stonecutter recipe
    private bool TryLoadStonecutter(JsonNode? node, Identifier id, out string? error)
    {
        var parsed = StonecutterRecipeCodec.Instance.Parse(JsonOps.Instance, node);
        if (!parsed.Result().IsPresent)
        {
            error = $"{id}: {Describe(parsed)}";
            return false;
        }
        error = null;
        AddRecipe(id, parsed.GetOrThrow());
        return true;
    }

    //TryLoadCooking reads a cooking recipe and files it under its real recipe type
    private bool TryLoadCooking(JsonNode? node, Identifier id, string type, out string? error)
    {
        var parsed = CookingRecipeCodec.Instance.Parse(JsonOps.Instance, node, type);
        if (!parsed.Result().IsPresent)
        {
            error = $"{id}: {Describe(parsed)}";
            return false;
        }
        error = null;
        AddRecipe(id, parsed.GetOrThrow());
        return true;
    }

    //AddRecipe inserts a parsed recipe into every index
    private void AddRecipe(Identifier id, IRecipe recipe)
    {
        var holder = new RecipeHolder(id, recipe);
        _byId[id] = holder;
        _all.Add(holder);
        if (recipe is CraftingRecipe crafting) _crafting.Add(crafting);
        if (recipe is StonecutterRecipe stonecutter) _stonecutting.Add(stonecutter);
        if (recipe is AbstractCookingRecipe cooking)
        {
            var cookingType = RecipeTypes.ResolveSerializerId(cooking.Type);
            if (cookingType is not null)
            {
                if (!_cooking.TryGetValue(cookingType, out var bucket))
                    _cooking[cookingType] = bucket = new List<AbstractCookingRecipe>();
                bucket.Add(cooking);
            }
        }
        if (recipe.RecipeType is { } recipeType)
        {
            if (!_byType.TryGetValue(recipeType, out var list))
                _byType[recipeType] = list = new List<RecipeHolder>();
            list.Add(holder);
        }
    }

    //FinalizeLoading builds property sets, stonecutter selection, recipe book categories and display entries
    //Maps to vanilla RecipeManager.finalizeRecipeLoading
    private void FinalizeLoading()
    {
        var smithingBase = new List<Ingredient>();
        var smithingTemplate = new List<Ingredient>();
        var smithingAddition = new List<Ingredient>();
        var furnaceInput = new List<Ingredient>();
        var blastFurnaceInput = new List<Ingredient>();
        var smokerInput = new List<Ingredient>();
        var campfireInput = new List<Ingredient>();

        var categoryLists = new Dictionary<RecipeBookCategory, List<RecipeHolder>>();
        var groupIds = new Dictionary<string, int>(StringComparer.Ordinal);
        var displays = new List<ServerDisplayInfo>();
        var recipeToDisplays = new Dictionary<Identifier, List<ServerDisplayInfo>>();

        foreach (var holder in _all)
        {
            var recipe = holder.Value;
            if (recipe is SmithingRecipe smithing)
            {
                smithingBase.Add(smithing.BaseIngredient);
                if (smithing.TemplateIngredient.IsPresent) smithingTemplate.Add(smithing.TemplateIngredient.Get());
                if (smithing.AdditionIngredient.IsPresent) smithingAddition.Add(smithing.AdditionIngredient.Get());
            }
            if (recipe is AbstractCookingRecipe cooking)
            {
                if (recipe is SmeltingRecipe) furnaceInput.Add(cooking.Ingredient);
                else if (recipe is BlastingRecipe) blastFurnaceInput.Add(cooking.Ingredient);
                else if (recipe is SmokingRecipe) smokerInput.Add(cooking.Ingredient);
                else if (recipe is CampfireCookingRecipe) campfireInput.Add(cooking.Ingredient);
            }

            var category = recipe.RecipeBookCategory;
            if (!categoryLists.TryGetValue(category, out var categoryRecipes))
                categoryLists[category] = categoryRecipes = new List<RecipeHolder>();
            categoryRecipes.Add(holder);

            int? groupId = null;
            if (!string.IsNullOrEmpty(recipe.Group))
            {
                if (!groupIds.TryGetValue(recipe.Group, out var id))
                    groupIds[recipe.Group] = id = groupIds.Count;
                groupId = id;
            }

            Optional<IReadOnlyList<Ingredient>> requirements = recipe.IsSpecial || recipe.Placement.IsImpossibleToPlace
                ? Optional<IReadOnlyList<Ingredient>>.Empty()
                : Optional<IReadOnlyList<Ingredient>>.Of(recipe.Placement.Ingredients);

            foreach (var display in CreateDisplays(recipe))
            {
                var displayId = new RecipeDisplayId(displays.Count);
                var entry = new RecipeDisplayEntry(displayId, display, groupId, category, requirements);
                var info = new ServerDisplayInfo(entry, holder);
                displays.Add(info);
                if (!recipeToDisplays.TryGetValue(holder.Id, out var list))
                    recipeToDisplays[holder.Id] = list = new List<ServerDisplayInfo>();
                list.Add(info);
            }
        }

        _propertySets[RecipePropertySet.SmithingBase] = RecipePropertySet.Create(smithingBase);
        _propertySets[RecipePropertySet.SmithingTemplate] = RecipePropertySet.Create(smithingTemplate);
        _propertySets[RecipePropertySet.SmithingAddition] = RecipePropertySet.Create(smithingAddition);
        _propertySets[RecipePropertySet.FurnaceInput] = RecipePropertySet.Create(furnaceInput);
        _propertySets[RecipePropertySet.BlastFurnaceInput] = RecipePropertySet.Create(blastFurnaceInput);
        _propertySets[RecipePropertySet.SmokerInput] = RecipePropertySet.Create(smokerInput);
        _propertySets[RecipePropertySet.CampfireInput] = RecipePropertySet.Create(campfireInput);

        var stonecutterEntries = new List<SelectableRecipe.SingleInputEntry>();
        foreach (var holder in _all)
        {
            if (holder.Value is not StonecutterRecipe stonecutter) continue;
            var display = SlotDisplay.OfStack(stonecutter.Result);
            stonecutterEntries.Add(new SelectableRecipe.SingleInputEntry(stonecutter.Ingredient,
                new SelectableRecipe(display, Optional<RecipeHolder>.Of(holder))));
        }
        _stonecutterRecipeSet = new SelectableRecipe.SingleInputSet(stonecutterEntries);
        _byCategory = categoryLists;
        _allDisplays = displays;
        _recipeToDisplay = recipeToDisplays;
    }

    //CreateDisplays builds the recipe book displays of a recipe, maps to vanilla Recipe.display
    private static IEnumerable<RecipeDisplay> CreateDisplays(IRecipe recipe)
    {
        switch (recipe)
        {
            case ShapedRecipe shaped:
            {
                var pattern = shaped.Pattern;
                var ingredients = new List<SlotDisplay>(pattern.Width * pattern.Height);
                foreach (var ingredient in pattern.Ingredients)
                    ingredients.Add(ingredient is null ? SlotDisplay.Empty.Instance : SlotDisplay.OfIngredient(ingredient));
                yield return new ShapedCraftingRecipeDisplay(pattern.Width, pattern.Height, ingredients,
                    SlotDisplay.OfStack(shaped.Result), Station("crafting_table"));
                yield break;
            }
            case ShapelessRecipe shapeless:
            {
                var ingredients = new List<SlotDisplay>(shapeless.Ingredients.Count);
                foreach (var ingredient in shapeless.Ingredients)
                    ingredients.Add(SlotDisplay.OfIngredient(ingredient));
                yield return new ShapelessCraftingRecipeDisplay(ingredients,
                    SlotDisplay.OfStack(shapeless.Result), Station("crafting_table"));
                yield break;
            }
            case AbstractCookingRecipe cooking:
            {
                var stationId = cooking switch
                {
                    SmeltingRecipe => "furnace",
                    BlastingRecipe => "blast_furnace",
                    SmokingRecipe => "smoker",
                    _ => "campfire",
                };
                yield return new FurnaceRecipeDisplay(SlotDisplay.OfIngredient(cooking.Ingredient),
                    SlotDisplay.AnyFuel.Instance, SlotDisplay.OfStack(cooking.Result), Station(stationId),
                    cooking.CookingTime, cooking.Experience);
                yield break;
            }
            case StonecutterRecipe stonecutter:
                yield return new StonecutterRecipeDisplay(SlotDisplay.OfIngredient(stonecutter.Ingredient),
                    SlotDisplay.OfStack(stonecutter.Result), Station("stonecutter"));
                yield break;
            case SmithingTransformRecipe transform:
                yield return new SmithingRecipeDisplay(
                    SlotDisplay.OfOptionalIngredient(transform.Template),
                    SlotDisplay.OfIngredient(transform.Base),
                    SlotDisplay.OfOptionalIngredient(transform.Addition),
                    SlotDisplay.OfStack(transform.Result),
                    Station("smithing_table"));
                yield break;
            case SmithingTrimRecipe trim:
            {
                var template = SlotDisplay.OfIngredient(trim.Template);
                var @base = SlotDisplay.OfIngredient(trim.Base);
                var addition = SlotDisplay.OfIngredient(trim.Addition);
                yield return new SmithingRecipeDisplay(template, @base, addition,
                    new SlotDisplay.SmithingTrimDemoSlotDisplay(@base, addition, trim.Pattern),
                    Station("smithing_table"));
                yield break;
            }
        }
    }

    //Station builds an item slot display for a crafting station item id
    private static SlotDisplay Station(string itemId)
    {
        var id = Identifier.WithDefaultNamespace(itemId);
        if (!BuiltInRegistries.ITEM.ContainsKey(id))
            throw new InvalidOperationException($"Recipe station item is not registered: {itemId}");
        var item = BuiltInRegistries.ITEM.GetValue(id)
            ?? throw new InvalidOperationException($"Recipe station item is not registered: {itemId}");
        return new SlotDisplay.ItemSlotDisplay(item.BuiltInRegistryHolder);
    }

    //Describe returns the codec failure message
    private static string Describe<T>(DataResult<T> result)
    {
        var message = "unknown error";
        result.ResultOrPartial(m => message = m);
        return message;
    }

    //ServerDisplayInfo one display entry paired with its parent recipe holder, maps to vanilla RecipeManager.ServerDisplayInfo
    public sealed record ServerDisplayInfo(RecipeDisplayEntry Display, RecipeHolder Parent);
}
