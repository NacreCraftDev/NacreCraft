using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using NacreCraft.Game.Data.Recipes;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Recipes.Packs;

//VanillaRecipeProvider emits the vanilla recipe and recipe-unlock advancement catalogs, maps to net.minecraft.data.recipes.packs.VanillaRecipeProvider
public sealed class VanillaRecipeProvider : RecipeProvider
{
    public VanillaRecipeProvider(HolderLookupProvider registries, RecipeOutput output) : base(registries, output)
    {
    }

    protected override void BuildRecipes()
    {
    }

    public sealed class Runner : RecipeProvider.Runner
    {
        public Runner(PackOutput packOutput, HolderLookupProvider registries) : base(packOutput, registries)
        {
        }

        protected override RecipeProvider CreateRecipeProvider(HolderLookupProvider registries, RecipeOutput output)
            => new VanillaRecipeProvider(registries, output);

        public override string GetName() => "Vanilla Recipes";

        public override Task Run(CachedOutput cache)
        {
            var recipePath = PackOutput.CreateRegistryElementsPathProvider(NacreCraft.Registry.Registries.RECIPE.Identifier);
            var advancementPath = PackOutput.CreateRegistryElementsPathProvider(NacreCraft.Registry.Registries.ADVANCEMENT.Identifier);
            var tasks = new List<Task>(EmbeddedRecipeCatalog.Recipes.Count + EmbeddedRecipeCatalog.RecipeAdvancements.Count);
            foreach (var (path, json) in EmbeddedRecipeCatalog.Recipes)
                tasks.Add(WriteRaw(cache, recipePath.Json(Identifier.WithDefaultNamespace(path)), json));
            foreach (var (path, json) in EmbeddedRecipeCatalog.RecipeAdvancements)
                tasks.Add(WriteRaw(cache, advancementPath.Json(Identifier.WithDefaultNamespace(path)), json));
            return Task.WhenAll(tasks);
        }

        private static Task WriteRaw(CachedOutput cache, string path, string json)
        {
            var bytes = Encoding.UTF8.GetBytes(json);
            return cache.WriteIfNeeded(path, bytes, Convert.ToHexString(SHA1.HashData(bytes)));
        }
    }
}

//EmbeddedRecipeCatalog loads the exact vanilla recipe and recipe-advancement JSON bundle
public static class EmbeddedRecipeCatalog
{
    private static readonly Lazy<(SortedDictionary<string, string> recipes, SortedDictionary<string, string> advancements)> Loaded = new(Load);

    public static IReadOnlyDictionary<string, string> Recipes => Loaded.Value.recipes;

    public static IReadOnlyDictionary<string, string> RecipeAdvancements => Loaded.Value.advancements;

    private static (SortedDictionary<string, string>, SortedDictionary<string, string>) Load()
    {
        var assembly = typeof(EmbeddedRecipeCatalog).Assembly;
        var name = assembly.GetManifestResourceNames()
            .FirstOrDefault(resource => resource.EndsWith("vanilla_recipes.json", StringComparison.Ordinal))
            ?? throw new InvalidOperationException("Embedded vanilla recipe bundle is missing");
        using var stream = assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Cannot open embedded resource {name}");
        var root = JsonNode.Parse(stream)?.AsObject()
            ?? throw new InvalidOperationException("Embedded recipe bundle is not a JSON object");
        static SortedDictionary<string, string> ReadMap(JsonNode? node)
        {
            var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
            if (node is JsonObject obj)
                foreach (var (path, value) in obj)
                    result[path] = value?.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) ?? "{}";
            return result;
        }
        return (ReadMap(root["recipes"]), ReadMap(root["recipe_advancements"]));
    }
}
