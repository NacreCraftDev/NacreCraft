using System.Text.Json.Nodes;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Advancements;

//AdvancementHolder one generated advancement, id plus its JSON tree
public sealed record AdvancementHolder(Identifier Id, JsonNode? Value);

//AdvancementSubProvider one source of advancements, maps to vanilla net.minecraft.data.advancements.AdvancementSubProvider
public abstract class AdvancementSubProvider
{
    public abstract void Generate(HolderLookupProvider registries, Action<AdvancementHolder> output);
}
