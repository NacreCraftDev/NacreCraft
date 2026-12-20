using NacreCraft.Game.Advancements.Triggers;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Crafting.Display;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Nbt;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Crafting;

//ServerRecipeBook per-player recipe book state, maps to vanilla net.minecraft.stats.ServerRecipeBook
//Stores unlocked recipe ids, highlight flags, seen display entries and the open/filtering settings of each book type
public sealed class ServerRecipeBook
{
    //RecipeBookTag NBT compound name used by the player save, maps to vanilla RECIPE_BOOK_TAG
    public const string RecipeBookTag = "recipeBook";

    private const string KnownListTag = "recipes";
    private const string HighlightListTag = "toBeDisplayed";

    private readonly RecipeBookSettings _bookSettings = new();
    private readonly HashSet<Identifier> _known = new();
    private readonly HashSet<Identifier> _highlight = new();
    private readonly HashSet<int> _seenDisplays = new();
    private readonly HashSet<Identifier> _seenRecipes = new();
    private readonly RecipeManager? _recipeManager;

    public ServerRecipeBook()
    {
    }

    public ServerRecipeBook(RecipeManager recipeManager) => _recipeManager = recipeManager;

    //Recipes the recipe manager used for display resolution, falls back to the active manager
    private RecipeManager? Recipes => _recipeManager ?? RecipeManager.Active;

    //Known unlocked recipe ids
    public IReadOnlyCollection<Identifier> Known => _known;

    //Highlight recipes that have not been seen yet
    public IReadOnlyCollection<Identifier> Highlight => _highlight;

    //SeenDisplays display ordinals the client has reported as seen
    public IReadOnlyCollection<int> SeenDisplays => _seenDisplays;

    //SeenRecipes recipe ids the client has opened or marked seen
    public IReadOnlyCollection<Identifier> SeenRecipes => _seenRecipes;

    //Add unlocks a recipe id without sending packets, maps to vanilla add
    public void Add(Identifier id) => _known.Add(id);

    //Add unlocks a recipe holder id
    public void Add(RecipeHolder recipe) => Add(recipe.Id);

    //Contains whether the recipe is unlocked
    public bool Contains(Identifier id) => _known.Contains(id);

    //Contains whether the recipe holder is unlocked
    public bool Contains(RecipeHolder recipe) => Contains(recipe.Id);

    //Remove removes one recipe id and its highlight flag, maps to vanilla remove
    public void Remove(Identifier id)
    {
        _known.Remove(id);
        _highlight.Remove(id);
    }

    //RemoveHighlight clears the new-recipe highlight flag, maps to vanilla removeHighlight
    public void RemoveHighlight(Identifier id) => _highlight.Remove(id);

    //IsHighlighted whether the recipe is still highlighted as new
    public bool IsHighlighted(Identifier id) => _highlight.Contains(id);

    //AddRecipes unlocks the given recipes, sends the add packet to the player and triggers recipe_unlocked
    //Returns the number of display entries added, maps to vanilla addRecipes
    public int AddRecipes(IEnumerable<RecipeHolder> recipes, ServerPlayer player)
    {
        var entries = new List<ClientboundRecipeBookAddPacket.Entry>();
        foreach (var recipe in recipes)
        {
            if (recipe.Value.IsSpecial) continue;
            if (_known.Contains(recipe.Id)) continue;
            _known.Add(recipe.Id);
            _highlight.Add(recipe.Id);
            ListDisplaysForRecipe(recipe.Id, display =>
                entries.Add(new ClientboundRecipeBookAddPacket.Entry(display,
                    recipe.Value.ShowNotification, true)));
            CriteriaTriggers.RecipeUnlocked.Trigger(player, recipe.Id);
        }
        if (entries.Count > 0 && player.Connection is { } connection)
            connection.Send(new ClientboundRecipeBookAddPacket(entries, false));
        return entries.Count;
    }

    //RemoveRecipes locks the given recipes, sends the remove packet and returns the number of removed display entries
    //maps to vanilla removeRecipes
    public int RemoveRecipes(IEnumerable<RecipeHolder> recipes, ServerPlayer player)
    {
        var displayIds = new List<RecipeDisplayId>();
        foreach (var recipe in recipes)
        {
            if (!_known.Contains(recipe.Id)) continue;
            Remove(recipe.Id);
            ListDisplaysForRecipe(recipe.Id, display => displayIds.Add(display.Id));
        }
        if (displayIds.Count > 0 && player.Connection is { } connection)
            connection.Send(new ClientboundRecipeBookRemovePacket(displayIds));
        return displayIds.Count;
    }

    //SendInitialRecipeBook sends the settings packet and every known display to a joining player, maps to vanilla sendInitialRecipeBook
    public void SendInitialRecipeBook(ServerPlayer player)
    {
        if (player.Connection is not { } connection) return;
        connection.Send(new ClientboundRecipeBookSettingsPacket(_bookSettings.Copy().ToData()));
        var entries = new List<ClientboundRecipeBookAddPacket.Entry>();
        foreach (var id in _known)
        {
            var highlight = _highlight.Contains(id);
            ListDisplaysForRecipe(id, display =>
                entries.Add(new ClientboundRecipeBookAddPacket.Entry(display, false, highlight)));
        }
        connection.Send(new ClientboundRecipeBookAddPacket(entries, true));
    }

    //MarkSeen marks a display entry as seen and clears the parent recipe highlight
    //Maps to the seen recipe packet path of vanilla ServerGamePacketListenerImpl.handleRecipeBookSeenRecipePacket
    public void MarkSeen(RecipeDisplayId displayId)
    {
        _seenDisplays.Add(displayId.Index);
        if (Recipes?.GetRecipeFromDisplay(displayId) is { } info)
        {
            _seenRecipes.Add(info.Parent.Id);
            RemoveHighlight(info.Parent.Id);
        }
    }

    //MarkSeen by display ordinal
    public void MarkSeen(int displayOrdinal) => MarkSeen(new RecipeDisplayId(displayOrdinal));

    //SeenRecipe alias for the seen recipe packet handler path
    public void SeenRecipe(int displayOrdinal) => MarkSeen(displayOrdinal);

    //SeenRecipe by display id
    public void SeenRecipe(RecipeDisplayId displayId) => MarkSeen(displayId);

    //MarkSeen marks an entire recipe as seen together with all its displays
    public void MarkSeen(RecipeHolder recipe)
    {
        _seenRecipes.Add(recipe.Id);
        RemoveHighlight(recipe.Id);
        if (Recipes is { } manager)
            foreach (var display in manager.GetDisplaysForRecipe(recipe.Id))
                _seenDisplays.Add(display.Id.Index);
    }

    //HasSeen whether a display entry has been seen
    public bool HasSeen(RecipeDisplayId displayId) => _seenDisplays.Contains(displayId.Index);

    //HasSeen by display ordinal
    public bool HasSeen(int displayOrdinal) => _seenDisplays.Contains(displayOrdinal);

    //IsSeen alias of HasSeen
    public bool IsSeen(int displayOrdinal) => HasSeen(displayOrdinal);

    //IsSeen by display id
    public bool IsSeen(RecipeDisplayId displayId) => HasSeen(displayId);

    //HasSeenRecipe whether the recipe has been marked seen
    public bool HasSeenRecipe(Identifier recipeId) => _seenRecipes.Contains(recipeId);

    //IsOpen whether the recipe book of the given type is open
    public bool IsOpen(RecipeBookType type) => _bookSettings.IsOpen(type);

    //SetOpen toggles the open flag of the given recipe book type
    public void SetOpen(RecipeBookType type, bool open) => _bookSettings.SetOpen(type, open);

    //IsFiltering whether the recipe book of the given type filters craftable recipes
    public bool IsFiltering(RecipeBookType type) => _bookSettings.IsFiltering(type);

    //SetFiltering toggles the filtering flag of the given recipe book type
    public void SetFiltering(RecipeBookType type, bool filtering) => _bookSettings.SetFiltering(type, filtering);

    //SetBookSetting updates both flags of one recipe book type, maps to vanilla setBookSetting
    public void SetBookSetting(RecipeBookType type, bool open, bool filtering)
        => _bookSettings.SetBookSetting(type, open, filtering);

    //SetBookSetting by packet book type ordinal
    public void SetBookSetting(int bookTypeOrdinal, bool open, bool filtering)
        => SetBookSetting((RecipeBookType)bookTypeOrdinal, open, filtering);

    //GetBookSettings live settings object
    public RecipeBookSettings GetBookSettings() => _bookSettings;

    //BookSettings live settings object alias
    public RecipeBookSettings BookSettings => _bookSettings;

    //SetBookSettings replaces all flags from the given settings
    public void SetBookSettings(RecipeBookSettings settings) => _bookSettings.ReplaceFrom(settings);

    //CopyOverData copies another book's state into this one, maps to vanilla copyOverData
    public void CopyOverData(ServerRecipeBook bookToCopy) => Apply(bookToCopy.Pack());

    //Pack captures the persisted state, maps to vanilla pack
    public Packed Pack() => new(_bookSettings.Copy(), new List<Identifier>(_known), new List<Identifier>(_highlight));

    //Apply replaces the state from a packed value
    public void Apply(Packed packed)
    {
        _known.Clear();
        _highlight.Clear();
        _seenDisplays.Clear();
        _seenRecipes.Clear();
        _bookSettings.ReplaceFrom(packed.Settings);
        foreach (var id in packed.Known) _known.Add(id);
        foreach (var id in packed.Highlight) _highlight.Add(id);
    }

    //LoadUntrusted loads persisted ids through a validator, dropping unknown recipe ids, maps to vanilla loadUntrusted
    public void LoadUntrusted(Packed packed, Func<Identifier, bool> validator)
    {
        _known.Clear();
        _highlight.Clear();
        _seenDisplays.Clear();
        _seenRecipes.Clear();
        _bookSettings.ReplaceFrom(packed.Settings);
        foreach (var id in packed.Known)
            if (validator(id)) _known.Add(id);
        foreach (var id in packed.Highlight)
            if (validator(id)) _highlight.Add(id);
    }

    //WriteNbt writes the recipe book compound fields into the given tag, maps to vanilla ServerRecipeBook pack codec
    public void WriteNbt(CompoundTag tag)
    {
        tag.PutBoolean("isGuiOpen", _bookSettings.GetSettings(RecipeBookType.Crafting).Open);
        tag.PutBoolean("isFilteringCraftable", _bookSettings.GetSettings(RecipeBookType.Crafting).Filtering);
        tag.PutBoolean("isFurnaceGuiOpen", _bookSettings.GetSettings(RecipeBookType.Furnace).Open);
        tag.PutBoolean("isFurnaceFilteringCraftable", _bookSettings.GetSettings(RecipeBookType.Furnace).Filtering);
        tag.PutBoolean("isBlastingFurnaceGuiOpen", _bookSettings.GetSettings(RecipeBookType.BlastFurnace).Open);
        tag.PutBoolean("isBlastingFurnaceFilteringCraftable",
            _bookSettings.GetSettings(RecipeBookType.BlastFurnace).Filtering);
        tag.PutBoolean("isSmokerGuiOpen", _bookSettings.GetSettings(RecipeBookType.Smoker).Open);
        tag.PutBoolean("isSmokerFilteringCraftable", _bookSettings.GetSettings(RecipeBookType.Smoker).Filtering);
        var known = new ListTag();
        foreach (var id in _known.OrderBy(id => id.ToString(), StringComparer.Ordinal))
            known.Add(new StringTag(id.ToString()));
        tag.Put(KnownListTag, known);
        var highlight = new ListTag();
        foreach (var id in _highlight.OrderBy(id => id.ToString(), StringComparer.Ordinal))
            highlight.Add(new StringTag(id.ToString()));
        tag.Put(HighlightListTag, highlight);
    }

    //ReadNbt reads the recipe book compound fields from the given tag, validating ids through the callback when provided
    public void ReadNbt(CompoundTag tag, Func<Identifier, bool>? validator = null)
    {
        _bookSettings.SetBookSetting(RecipeBookType.Crafting, tag.GetBooleanOr("isGuiOpen", false),
            tag.GetBooleanOr("isFilteringCraftable", false));
        _bookSettings.SetBookSetting(RecipeBookType.Furnace, tag.GetBooleanOr("isFurnaceGuiOpen", false),
            tag.GetBooleanOr("isFurnaceFilteringCraftable", false));
        _bookSettings.SetBookSetting(RecipeBookType.BlastFurnace,
            tag.GetBooleanOr("isBlastingFurnaceGuiOpen", false),
            tag.GetBooleanOr("isBlastingFurnaceFilteringCraftable", false));
        _bookSettings.SetBookSetting(RecipeBookType.Smoker, tag.GetBooleanOr("isSmokerGuiOpen", false),
            tag.GetBooleanOr("isSmokerFilteringCraftable", false));
        _known.Clear();
        _highlight.Clear();
        _seenDisplays.Clear();
        _seenRecipes.Clear();
        ReadRecipeList(tag.GetList(KnownListTag), _known, validator);
        ReadRecipeList(tag.GetList(HighlightListTag), _highlight, validator);
    }

    private static void ReadRecipeList(ListTag? list, HashSet<Identifier> target,
        Func<Identifier, bool>? validator)
    {
        if (list is null) return;
        for (var i = 0; i < list.Count; i++)
        {
            var text = list.GetString(i)?.Value;
            if (string.IsNullOrEmpty(text)) continue;
            var id = Identifier.TryParse(text);
            if (id is null) continue;
            if (validator is not null && !validator(id.Value)) continue;
            target.Add(id.Value);
        }
    }

    //ListDisplaysForRecipe invokes the output callback for each display entry of a recipe
    private void ListDisplaysForRecipe(Identifier recipeId, Action<RecipeDisplayEntry> output)
        => Recipes?.ListDisplaysForRecipe(recipeId, output);

    //Packed persisted recipe book contents, maps to vanilla ServerRecipeBook.Packed
    public sealed record Packed(RecipeBookSettings Settings, List<Identifier> Known, List<Identifier> Highlight);
}
