using NacreCraft.Registry;

namespace NacreCraft.Game.World.Crafting;

//RecipeMap recipes indexed by type and id, maps to vanilla net.minecraft.world.item.crafting.RecipeMap
//Indexes both the real RecipeType registry element and the raw serializer id string for compatibility
public sealed class RecipeMap
{
    public static readonly RecipeMap Empty = new(new Dictionary<string, List<RecipeHolder>>(),
        new Dictionary<RecipeType<object>, List<RecipeHolder>>(),
        new Dictionary<Identifier, RecipeHolder>());

    private readonly Dictionary<string, List<RecipeHolder>> _bySerializer;
    private readonly Dictionary<RecipeType<object>, List<RecipeHolder>> _byType;
    private readonly Dictionary<Identifier, RecipeHolder> _byKey;

    private RecipeMap(Dictionary<string, List<RecipeHolder>> bySerializer,
        Dictionary<RecipeType<object>, List<RecipeHolder>> byType,
        Dictionary<Identifier, RecipeHolder> byKey)
    {
        _bySerializer = bySerializer;
        _byType = byType;
        _byKey = byKey;
    }

    public IReadOnlyCollection<RecipeHolder> Values => _byKey.Values;

    //Create builds the indexes from a recipe collection, maps to vanilla create
    public static RecipeMap Create(IEnumerable<RecipeHolder> recipes)
    {
        var bySerializer = new Dictionary<string, List<RecipeHolder>>(StringComparer.Ordinal);
        var byType = new Dictionary<RecipeType<object>, List<RecipeHolder>>();
        var byKey = new Dictionary<Identifier, RecipeHolder>();
        foreach (var holder in recipes)
        {
            var serializerId = holder.Value.Type;
            if (!bySerializer.TryGetValue(serializerId, out var serializerList))
                bySerializer[serializerId] = serializerList = new List<RecipeHolder>();
            serializerList.Add(holder);
            if (holder.Value.RecipeType is { } recipeType)
            {
                if (!byType.TryGetValue(recipeType, out var typeList))
                    byType[recipeType] = typeList = new List<RecipeHolder>();
                typeList.Add(holder);
            }
            byKey[holder.Id] = holder;
        }
        return new RecipeMap(bySerializer, byType, byKey);
    }

    //ByType by serializer id, kept for callers that still address recipes by their JSON type string
    public IReadOnlyList<RecipeHolder> ByType(string type)
        => _bySerializer.TryGetValue(type, out var list) ? list : Array.Empty<RecipeHolder>();

    //ByType by the real RecipeType registry element
    public IReadOnlyList<RecipeHolder> ByType(RecipeType<object> type)
        => _byType.TryGetValue(type, out var list) ? list : Array.Empty<RecipeHolder>();

    public RecipeHolder? ByKey(Identifier id) => _byKey.GetValueOrDefault(id);

    //GetRecipesFor returns the recipes of the given serializer id matching the input, maps to vanilla getRecipesFor
    public IEnumerable<RecipeHolder> GetRecipesFor(string type, CraftingInput input)
    {
        if (input.IsEmpty) return Enumerable.Empty<RecipeHolder>();
        return ByType(type).Where(holder => holder.Value is CraftingRecipe recipe && recipe.Matches(input));
    }

    //GetRecipesFor by real recipe type and any input kind
    public IEnumerable<RecipeHolder> GetRecipesFor(RecipeType<object> type, RecipeInput input)
    {
        if (input.IsEmpty) return Enumerable.Empty<RecipeHolder>();
        return ByType(type).Where(holder => RecipeManager.Matches(holder.Value, input));
    }
}
