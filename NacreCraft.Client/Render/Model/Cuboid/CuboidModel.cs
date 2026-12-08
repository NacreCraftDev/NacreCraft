using System.Text.Json;
using NacreCraft.Client.Render.Model.Geometry;
using NacreCraft.Client.Render.Model.Sprite;
using NacreCraft.Registry;

namespace NacreCraft.Client.Render.Model.Cuboid;

//CuboidModel a parsed model file with cuboid elements, maps to
//net.minecraft.client.resources.model.cuboid.CuboidModel
public sealed record CuboidModel(
    UnbakedGeometry? Geometry,
    UnbakedModel.GuiLight? GuiLight,
    bool? AmbientOcclusion,
    ItemTransforms? Transforms,
    TextureSlots.Data TextureSlotsData,
    Identifier? Parent) : UnbakedModel
{
    UnbakedGeometry? UnbakedModel.Geometry() => Geometry;

    UnbakedModel.GuiLight? UnbakedModel.GuiLightMode() => GuiLight;

    bool? UnbakedModel.AmbientOcclusion() => AmbientOcclusion;

    ItemTransforms? UnbakedModel.Transforms() => Transforms;

    TextureSlots.Data UnbakedModel.TextureSlotsData() => TextureSlotsData;

    Identifier? UnbakedModel.Parent() => Parent;

    public static CuboidModel Parse(JsonElement root)
    {
        UnbakedGeometry? geometry = null;
        if (root.TryGetProperty("elements", out var elements) && elements.ValueKind == JsonValueKind.Array)
        {
            var parsed = new List<CuboidModelElement>(elements.GetArrayLength());
            foreach (var element in elements.EnumerateArray()) parsed.Add(CuboidModelElement.Parse(element));
            geometry = new UnbakedCuboidGeometry(parsed);
        }

        var textureData = root.TryGetProperty("textures", out var textures) && textures.ValueKind == JsonValueKind.Object
            ? TextureSlots.ParseTextureMap(textures)
            : TextureSlots.Data.Empty;
        bool? ambientOcclusion = root.TryGetProperty("ambientocclusion", out var ao) ? ao.GetBoolean() : null;
        UnbakedModel.GuiLight? guiLight = root.TryGetProperty("gui_light", out var gui)
            ? UnbakedModel.GuiLightByName(gui.GetString() ?? "side")
            : null;
        ItemTransforms? transforms = root.TryGetProperty("display", out var display)
            ? ItemTransforms.Parse(display)
            : null;
        Identifier? parent = root.TryGetProperty("parent", out var parentNode) && parentNode.GetString() is { Length: > 0 } parentName
            ? Identifier.Parse(parentName.Contains(':') ? parentName : $"minecraft:{parentName}")
            : null;
        return new CuboidModel(geometry, guiLight, ambientOcclusion, transforms, textureData, parent);
    }
}
