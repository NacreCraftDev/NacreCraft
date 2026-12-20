using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Recipes;

//RecipeProvider base for recipe generator logic, maps to vanilla net.minecraft.data.recipes.RecipeProvider
public abstract class RecipeProvider
{
    protected readonly HolderLookupProvider Registries;
    protected readonly RecipeOutput Output;

    protected RecipeProvider(HolderLookupProvider registries, RecipeOutput output)
    {
        Registries = registries;
        Output = output;
    }

    protected abstract void BuildRecipes();

    //Runner drives one RecipeProvider and writes its results, maps to vanilla RecipeProvider.Runner
    public abstract class Runner : DataProvider
    {
        protected readonly PackOutput PackOutput;
        protected readonly HolderLookupProvider Registries;

        protected Runner(PackOutput packOutput, HolderLookupProvider registries)
        {
            PackOutput = packOutput;
            Registries = registries;
        }

        protected abstract RecipeProvider CreateRecipeProvider(HolderLookupProvider registries, RecipeOutput output);

        public virtual Task Run(CachedOutput cache)
        {
            var provider = CreateRecipeProvider(Registries, new NullRecipeOutput());
            provider.BuildRecipes();
            return Task.CompletedTask;
        }

        public virtual string GetName() => "Recipes";

        private sealed class NullRecipeOutput : RecipeOutput
        {
            public void Accept(Identifier id, object recipe, object? advancement = null)
            {
            }

            public void IncludeRootAdvancement()
            {
            }
        }
    }
}
