using System.Text.Json;
using NacreCraft.Logging;
using NacreCraft.Registry;
using NacreCraft.Resources;

namespace NacreCraft.Client.Render.Entity;

//EquipmentLayer one texture layer of an equipment asset, maps to vanilla EquipmentClientInfo.Layer
public sealed record EquipmentLayer(Identifier Texture, bool Dyeable, int ColorWhenUndyed);

//EquipmentAssets loads equipment/*.json asset definitions from the client resource manager, maps to EquipmentAssets/EquipmentClientInfo
public static class EquipmentAssets
{
    private static readonly Dictionary<(Identifier Asset, string LayerType), List<EquipmentLayer>> Layers = new();

    //Reload parses every equipment asset JSON; called once the world render pipeline is built
    public static void Reload(ResourceManager resources)
    {
        Layers.Clear();
        foreach (var ns in resources.GetNamespaces(PackType.ClientResources))
        {
            foreach (var id in resources.ListResourceIds(PackType.ClientResources, ns, "equipment"))
            {
                if (!id.Path.EndsWith(".json", StringComparison.Ordinal)) continue;
                var resource = resources.GetResource(PackType.ClientResources, id);
                if (resource is null) continue;
                var assetName = id.Path["equipment/".Length..^".json".Length];
                var assetId = Identifier.FromNamespaceAndPath(id.Namespace, assetName);
                try
                {
                    using var doc = JsonDocument.Parse(resource.Open());
                    if (!doc.RootElement.TryGetProperty("layers", out var layersNode)
                        || layersNode.ValueKind != JsonValueKind.Object) continue;
                    foreach (var layerProperty in layersNode.EnumerateObject())
                    {
                        if (layerProperty.Value.ValueKind != JsonValueKind.Array) continue;
                        var list = new List<EquipmentLayer>();
                        foreach (var layerNode in layerProperty.Value.EnumerateArray())
                        {
                            if (!layerNode.TryGetProperty("texture", out var textureNode)
                                || textureNode.ValueKind != JsonValueKind.String) continue;
                            var textureString = textureNode.GetString();
                            if (textureString is null) continue;
                            var textureId = Identifier.TryParse(textureString)
                                ?? Identifier.WithDefaultNamespace(textureString);
                            var logical = Identifier.FromNamespaceAndPath(textureId.Namespace,
                                $"entity/equipment/{layerProperty.Name}/{textureId.Path}");
                            var dyeable = false;
                            var colorWhenUndyed = 0;
                            if (layerNode.TryGetProperty("dyeable", out var dyeNode)
                                && dyeNode.ValueKind == JsonValueKind.Object)
                            {
                                dyeable = true;
                                if (dyeNode.TryGetProperty("color_when_undyed", out var colorNode)
                                    && colorNode.TryGetInt32(out var c))
                                    colorWhenUndyed = c;
                            }
                            list.Add(new EquipmentLayer(logical, dyeable, colorWhenUndyed));
                        }
                        if (list.Count > 0)
                            Layers[(assetId, layerProperty.Name)] = list;
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning($"Failed to parse equipment asset {id}: {ex.Message}");
                }
            }
        }
        Log.Info($"Equipment assets loaded: {Layers.Count} layer groups");
    }

    public static IReadOnlyList<EquipmentLayer> GetLayers(Identifier assetId, string layerType)
        => Layers.TryGetValue((assetId, layerType), out var layers) ? layers : Array.Empty<EquipmentLayer>();
}
