using System.Text.Json.Nodes;
using NacreCraft.Codec;
using NacreCraft.Game.Data;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Info;

//BlockListReport dumps every block with its properties and expanded states, maps to vanilla net.minecraft.data.info.BlockListReport
//The definition section encodes each block through BlockTypes.CODEC exactly like vanilla reports/blocks.json
public sealed class BlockListReport(PackOutput output) : DataProvider
{
    public Task Run(CachedOutput cache)
    {
        var root = new JsonObject();
        foreach (var entry in BuiltInRegistries.BLOCK.EntrySet)
        {
            var block = entry.Value;
            var blockEntry = new JsonObject();
            var defaultState = block.DefaultBlockState;

            var defaultProperties = defaultState.GetProperties();
            if (defaultProperties.Count > 0)
            {
                var properties = new JsonObject();
                foreach (var property in defaultProperties)
                {
                    var values = new JsonArray();
                    foreach (var value in property.PossibleValuesAsObjects)
                        values.Add(property.GetNameForValue(value));
                    properties[property.Name] = values;
                }
                blockEntry["properties"] = properties;
            }

            var states = new JsonArray();
            foreach (var state in block.AllStates)
            {
                var stateEntry = new JsonObject();
                var stateProperties = new JsonObject();
                foreach (var propertyValue in state.GetValues())
                    stateProperties[propertyValue.Property.Name] =
                        propertyValue.Property.GetNameForValue(propertyValue.Value);
                if (stateProperties.Count > 0) stateEntry["properties"] = stateProperties;
                stateEntry["id"] = state.Id;
                if (state == defaultState) stateEntry["default"] = true;
                states.Add(stateEntry);
            }
            blockEntry["states"] = states;
            blockEntry["definition"] = BlockTypes.CODEC.EncodeStart(JsonOps.Instance, block).GetOrThrow()
                ?? throw new InvalidOperationException($"Block definition encoded to null: {block.Id}");
            root[entry.Key.Identifier.ToString()] = blockEntry;
        }
        var path = Path.Combine(output.GetOutputFolder(PackOutput.Target.REPORTS), "blocks.json");
        return DataProvider.SaveStable(cache, root, path);
    }

    public string GetName() => "Block List";
}
