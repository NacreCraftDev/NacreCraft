using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Recipes;

//RecipeUnlockAdvancementBuilder collects the criteria that unlock a recipe, maps to vanilla RecipeUnlockAdvancementBuilder
public sealed class RecipeUnlockAdvancementBuilder
{
    private readonly Dictionary<string, object?> _criteria = new();

    public void UnlockedBy(string name, object? criterion) => _criteria[name] = criterion;

    public IReadOnlyDictionary<string, object?> Criteria => _criteria;

    //Build returns the unlock advancement descriptor; the raw embedded runner writes the exact vanilla JSON
    public object Build(RecipeOutput output, Identifier id, RecipeCategory category)
    {
        if (_criteria.Count == 0) throw new InvalidOperationException($"No way of obtaining recipe {id}");
        return new { Recipe = id, Category = category.GetFolderName(), Criteria = _criteria };
    }
}
