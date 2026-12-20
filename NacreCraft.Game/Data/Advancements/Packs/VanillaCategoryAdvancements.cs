using System.Text.Json.Nodes;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Advancements.Packs;

//VanillaCategoryAdvancementProvider base for one vanilla advancement category slice
public abstract class VanillaCategoryAdvancementProvider : AdvancementSubProvider
{
    private readonly string _prefix;

    protected VanillaCategoryAdvancementProvider(string prefix)
    {
        _prefix = prefix;
    }

    public override void Generate(HolderLookupProvider registries, Action<AdvancementHolder> output)
    {
        foreach (var (path, json) in EmbeddedAdvancementCatalog.WithPrefix(_prefix))
            output(new AdvancementHolder(Identifier.WithDefaultNamespace(path), JsonNode.Parse(json)));
    }
}

//VanillaAdventureAdvancements adventure/* advancements
public sealed class VanillaAdventureAdvancements : VanillaCategoryAdvancementProvider
{
    public VanillaAdventureAdvancements() : base("adventure/")
    {
    }
}

//VanillaHusbandryAdvancements husbandry/* advancements
public sealed class VanillaHusbandryAdvancements : VanillaCategoryAdvancementProvider
{
    public VanillaHusbandryAdvancements() : base("husbandry/")
    {
    }
}

//VanillaNetherAdvancements nether/* advancements
public sealed class VanillaNetherAdvancements : VanillaCategoryAdvancementProvider
{
    public VanillaNetherAdvancements() : base("nether/")
    {
    }
}

//VanillaStoryAdvancements story/* advancements
public sealed class VanillaStoryAdvancements : VanillaCategoryAdvancementProvider
{
    public VanillaStoryAdvancements() : base("story/")
    {
    }
}

//VanillaTheEndAdvancements end/* advancements
public sealed class VanillaTheEndAdvancements : VanillaCategoryAdvancementProvider
{
    public VanillaTheEndAdvancements() : base("end/")
    {
    }
}
