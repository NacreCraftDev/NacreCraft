using System.Text.Json;
using System.Text.Json.Nodes;
using NacreCraft.Codec;
using NacreCraft.DataFixer.Schemas;

namespace NacreCraft.DataFixer.Fixes;

//shared recursive JSON component transform for the text component fixes
internal static class TextJsonTransform
{
    public static string Transform(string json, Action<JsonObject> mutate)
    {
        try
        {
            var node = JsonNode.Parse(json);
            if (node is null) return json;
            Visit(node, mutate);
            return node.ToJsonString();
        }
        catch (JsonException)
        {
            return json;
        }
    }

    private static void Visit(JsonNode? node, Action<JsonObject> mutate)
    {
        if (node is JsonObject obj)
        {
            foreach (var key in obj.Select(kv => kv.Key).ToList())
            {
                if (obj.TryGetPropertyValue(key, out var child)) Visit(child, mutate);
            }
            mutate(obj);
        }
        else if (node is JsonArray array)
        {
            foreach (var item in array) Visit(item, mutate);
        }
    }

    public static bool TryParseJson(string text, out JsonNode? node)
    {
        try
        {
            node = JsonNode.Parse(text, documentOptions: new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip,
            });
            return node is not null;
        }
        catch (JsonException)
        {
            node = null;
            return false;
        }
    }
}

//renames and validates hover/click events in text components, maps to vanilla TextComponentHoverAndClickEventFix
public class TextComponentHoverAndClickEventFix : DataFix
{
    public TextComponentHoverAndClickEventFix(Schema outputSchema) : base(outputSchema, true) { }

    protected override TypeRewriteRule MakeRule()
        => WriteFixAndRead("TextComponentHoverAndClickEventFix",
            GetInputSchema().GetType(References.TextComponent),
            GetOutputSchema().GetType(References.TextComponent),
            tag =>
            {
                var text = tag.AsString().Result();
                if (!text.IsPresent) return tag;
                var fixedText = TextJsonTransform.Transform(text.Get(), FixObject);
                return tag.CreateString(fixedText);
            });

    private static void FixObject(JsonObject obj)
    {
        if (obj.TryGetPropertyValue("hoverEvent", out var hover) && hover is JsonObject hoverObj)
        {
            obj.Remove("hoverEvent");
            obj["hover_event"] = FixHover(hoverObj);
        }
        if (obj.TryGetPropertyValue("clickEvent", out var click) && click is JsonObject clickObj)
        {
            obj.Remove("clickEvent");
            if (FixClick(clickObj) is { } fixedClick) obj["click_event"] = fixedClick;
        }
    }

    private static JsonObject FixHover(JsonObject hover)
    {
        var action = (hover["action"] as JsonValue)?.GetValue<string>() ?? string.Empty;
        switch (action)
        {
            case "show_text":
                if (hover.TryGetPropertyValue("contents", out var contents))
                {
                    hover.Remove("contents");
                    hover["value"] = contents;
                }
                break;
            case "show_item":
                if (hover["contents"] is JsonObject contentsObj)
                {
                    hover.Remove("contents");
                    foreach (var field in new[] { "id", "count", "components" })
                    {
                        if (!contentsObj.TryGetPropertyValue(field, out var value)) continue;
                        hover[field] = value?.DeepClone();
                    }
                }
                else if (hover["contents"] is JsonValue contentsValue && contentsValue.TryGetValue<string>(out var simpleId))
                {
                    hover.Remove("contents");
                    hover["id"] = JsonValue.Create(simpleId);
                }
                break;
            case "show_entity":
                if (hover["contents"] is JsonObject entityObj)
                {
                    hover.Remove("contents");
                    foreach (var field in new[] { "id", "type", "name" })
                        if (entityObj.TryGetPropertyValue(field, out var value)) hover[field] = value?.DeepClone();
                }
                var idValue = hover["id"];
                hover.Remove("id");
                if (idValue is not null) hover["uuid"] = idValue;
                var typeValue = hover["type"];
                hover.Remove("type");
                if (typeValue is not null) hover["id"] = typeValue;
                break;
        }
        return hover;
    }

    private static JsonObject? FixClick(JsonObject click)
    {
        var action = (click["action"] as JsonValue)?.GetValue<string>() ?? string.Empty;
        var value = (click["value"] as JsonValue)?.GetValue<string>() ?? string.Empty;
        switch (action)
        {
            case "open_url":
                if (!ValidateUri(value)) return null;
                click.Remove("value");
                click["url"] = JsonValue.Create(value);
                break;
            case "open_file":
                click.Remove("value");
                click["path"] = JsonValue.Create(value);
                break;
            case "run_command":
            case "suggest_command":
                if (!ValidateChat(value)) return null;
                click.Remove("value");
                click["command"] = JsonValue.Create(value);
                break;
            case "change_page":
                if (!int.TryParse(value, out var page) && !(click["value"] is JsonValue number && number.TryGetValue<int>(out page)))
                    return null;
                click.Remove("value");
                click["page"] = JsonValue.Create(Math.Max(page, 1));
                break;
        }
        return click;
    }

    private static bool ValidateUri(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)) return false;
        return uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase)
            || uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase);
    }

    private static bool ValidateChat(string value)
        => value.All(c => c != '\u00A7' && c >= ' ' && c != 127);
}

//converts stringified boolean component flags to booleans, maps to vanilla TextComponentStringifiedFlagsFix
public class TextComponentStringifiedFlagsFix : DataFix
{
    private static readonly string[] FlagFields = { "bold", "italic", "underlined", "strikethrough", "obfuscated" };

    public TextComponentStringifiedFlagsFix(Schema outputSchema) : base(outputSchema, false) { }

    protected override TypeRewriteRule MakeRule()
        => WriteFixAndRead("TextComponentStringyFlagsFix",
            GetInputSchema().GetType(References.TextComponent),
            GetOutputSchema().GetType(References.TextComponent),
            tag =>
            {
                var text = tag.AsString().Result();
                if (!text.IsPresent) return tag;
                return tag.CreateString(TextJsonTransform.Transform(text.Get(), obj =>
                {
                    foreach (var field in FlagFields)
                    {
                        if (obj[field] is JsonValue value && value.GetValueKind() == JsonValueKind.String
                            && bool.TryParse(value.GetValue<string>(), out var parsed))
                            obj[field] = JsonValue.Create(parsed);
                    }
                }));
            });
}

//migrates legacy hoverEvent value format, maps to vanilla LegacyHoverEventFix
public class LegacyHoverEventFix : DataFix
{
    public LegacyHoverEventFix(Schema outputSchema) : base(outputSchema, false) { }

    protected override TypeRewriteRule MakeRule()
        => WriteFixAndRead("LegacyHoverEventFix",
            GetInputSchema().GetType(References.TextComponent),
            GetOutputSchema().GetType(References.TextComponent),
            tag =>
            {
                var text = tag.AsString().Result();
                if (!text.IsPresent) return tag;
                return tag.CreateString(TextJsonTransform.Transform(text.Get(), obj =>
                {
                    if (!obj.TryGetPropertyValue("hoverEvent", out var hover) || hover is not JsonObject hoverObj) return;
                    var action = (hoverObj["action"] as JsonValue)?.GetValue<string>() ?? string.Empty;
                    if (!hoverObj.TryGetPropertyValue("value", out var legacyValue)) return;
                    if (action == "show_text")
                    {
                        hoverObj.Remove("value");
                        hoverObj["contents"] = legacyValue;
                    }
                    else
                    {
                        hoverObj.Clear();
                        hoverObj["action"] = "show_text";
                        hoverObj["contents"] = new JsonObject { ["text"] = "Legacy hoverEvent: " + legacyValue?.ToJsonString() };
                    }
                }));
            });
}

//unflattens a JSON-encoded text component string, maps to vanilla UnflattenTextComponentFix
public class UnflattenTextComponentFix : DataFix
{
    public UnflattenTextComponentFix(Schema outputSchema) : base(outputSchema, true) { }

    protected override TypeRewriteRule MakeRule()
        => WriteFixAndRead("UnflattenTextComponentFix",
            GetInputSchema().GetType(References.TextComponent),
            GetOutputSchema().GetType(References.TextComponent),
            tag =>
            {
                var text = tag.AsString().Result();
                if (!text.IsPresent) return tag;
                if (!TextJsonTransform.TryParseJson(text.Get(), out var parsed) || parsed is null) return tag;
                return tag.CreateString(parsed.ToJsonString());
            });
}

//splits thrown potion into splash or lingering entity type, maps to vanilla ThrownPotionSplitFix
public class ThrownPotionSplitFix : EntityRenameFix
{
    public ThrownPotionSplitFix(Schema outputSchema) : base("ThrownPotionSplitFix", outputSchema, true) { }

    protected override (string Name, Typed<object> Entity) Fix(string name, Typed<object> entity)
    {
        if (name != "minecraft:potion") return (name, entity);
        var itemId = entity.Update(DSL.RemainderFinder(), tag =>
        {
            var item = tag.Get("Item").GetOrThrow();
            var id = item.Get("id").AsString("minecraft:splash_potion");
            return tag.Set("Item", item.Set("id", tag.CreateString(NamespacedSchema.EnsureNamespaced(id))));
        });
        var resolved = itemId.Get(DSL.RemainderFinder()).Get("Item").GetOrThrow().Get("id").AsString("minecraft:splash_potion");
        return (resolved == "minecraft:lingering_potion" ? "minecraft:lingering_potion" : "minecraft:splash_potion", itemId);
    }
}

//moves spawner bucket entity variants into separate item components, maps to vanilla EntitySpawnerItemVariantComponentFix
public class EntitySpawnerItemVariantComponentFix : SimpleRemainderFix
{
    public EntitySpawnerItemVariantComponentFix(Schema outputSchema)
        : base(outputSchema, "ItemStack bucket_entity_data variants to separate components", References.ItemStack) { }

    protected override Dynamic<object> FixTag(Dynamic<object> stack)
    {
        var id = NamespacedSchema.EnsureNamespaced(stack.Get("id").AsString(string.Empty));
        var componentsOpt = stack.Get("components").Result();
        if (!componentsOpt.IsPresent) return stack;
        var components = componentsOpt.Get();
        switch (id)
        {
            case "minecraft:salmon_bucket":
                return FixSalmonBucket(stack, components);
            case "minecraft:axolotl_bucket":
                return FixAxolotlBucket(stack, components);
            case "minecraft:tropical_fish_bucket":
                return FixTropicalFishBucket(stack, components);
            case "minecraft:painting":
                return FixPainting(stack, components);
            default:
                return stack;
        }
    }

    private static Dynamic<object> FixSalmonBucket(Dynamic<object> stack, Dynamic<object> components)
    {
        var bucketData = components.Get("minecraft:bucket_entity_data").Result();
        if (!bucketData.IsPresent) return stack;
        var type = bucketData.Get().Get("type").Result();
        if (!type.IsPresent) return stack;
        return stack.Set("components", components
            .Set("minecraft:bucket_entity_data", bucketData.Get().Remove("type"))
            .Set("minecraft:salmon/size", type.Get()));
    }

    private static Dynamic<object> FixAxolotlBucket(Dynamic<object> stack, Dynamic<object> components)
    {
        var bucketData = components.Get("minecraft:bucket_entity_data").Result();
        if (!bucketData.IsPresent) return stack;
        var variant = bucketData.Get().Get("Variant").AsNumber().Result();
        if (!variant.IsPresent) return stack;
        var name = (int)variant.Get() switch
        {
            1 => "wild",
            2 => "gold",
            3 => "cyan",
            4 => "blue",
            _ => "lucy",
        };
        return stack.Set("components", components
            .Set("minecraft:bucket_entity_data", bucketData.Get().Remove("Variant"))
            .Set("minecraft:axolotl/variant", components.CreateString(name)));
    }

    private static Dynamic<object> FixTropicalFishBucket(Dynamic<object> stack, Dynamic<object> components)
    {
        var bucketData = components.Get("minecraft:bucket_entity_data").Result();
        if (!bucketData.IsPresent) return stack;
        var oldVariant = bucketData.Get().Get("BucketVariantTag").AsNumber().Result();
        if (!oldVariant.IsPresent) return stack;
        var packed = (int)oldVariant.Get();
        var pattern = (packed & 0xFFFF) switch
        {
            1 => "flopper",
            256 => "sunstreak",
            257 => "stripey",
            512 => "snooper",
            513 => "glitter",
            768 => "dasher",
            769 => "blockfish",
            1024 => "brinely",
            1025 => "betty",
            1280 => "spotty",
            1281 => "clayfish",
            _ => "kob",
        };
        var baseColor = ColorName((packed >> 16) & 255);
        var patternColor = ColorName((packed >> 24) & 255);
        return stack.Set("components", components
            .Set("minecraft:bucket_entity_data", bucketData.Get().Remove("BucketVariantTag"))
            .Set("minecraft:tropical_fish/pattern", components.CreateString(pattern))
            .Set("minecraft:tropical_fish/base_color", components.CreateString(baseColor))
            .Set("minecraft:tropical_fish/pattern_color", components.CreateString(patternColor)));
    }

    private static string ColorName(int id) => ExtraDataFixUtils.DyeColorIdToName(id);

    private static Dynamic<object> FixPainting(Dynamic<object> stack, Dynamic<object> components)
    {
        var entityData = components.Get("minecraft:entity_data").Result();
        if (!entityData.IsPresent) return stack;
        var data = entityData.Get();
        if (NamespacedSchema.EnsureNamespaced(data.Get("id").AsString(string.Empty)) != "minecraft:painting")
            return stack;
        var variant = data.Get("variant").Result();
        var remainder = data.Remove("variant");
        var withoutId = remainder.Remove("id");
        var updatedComponents = withoutId.AsMap().Result().IsPresent && withoutId.AsMap().Result().Get().Count() == 0
            ? components.Remove("minecraft:entity_data")
            : components.Set("minecraft:entity_data", remainder);
        if (variant.IsPresent)
            updatedComponents = updatedComponents.Set("minecraft:painting/variant", variant.Get());
        return stack.Set("components", updatedComponents);
    }
}

//migrates numeric mob effect ids and effect list fields, maps to vanilla MobEffectIdFix
public class MobEffectIdFix : DataFix
{
    private static readonly Dictionary<int, string> IdMap = new()
    {
        [1] = "minecraft:speed", [2] = "minecraft:slowness", [3] = "minecraft:haste", [4] = "minecraft:mining_fatigue",
        [5] = "minecraft:strength", [6] = "minecraft:instant_health", [7] = "minecraft:instant_damage",
        [8] = "minecraft:jump_boost", [9] = "minecraft:nausea", [10] = "minecraft:regeneration", [11] = "minecraft:resistance",
        [12] = "minecraft:fire_resistance", [13] = "minecraft:water_breathing", [14] = "minecraft:invisibility",
        [15] = "minecraft:blindness", [16] = "minecraft:night_vision", [17] = "minecraft:hunger", [18] = "minecraft:weakness",
        [19] = "minecraft:poison", [20] = "minecraft:wither", [21] = "minecraft:health_boost", [22] = "minecraft:absorption",
        [23] = "minecraft:saturation", [24] = "minecraft:glowing", [25] = "minecraft:levitation", [26] = "minecraft:luck",
        [27] = "minecraft:unluck", [28] = "minecraft:slow_falling", [29] = "minecraft:conduit_power",
        [30] = "minecraft:dolphins_grace", [31] = "minecraft:bad_omen", [32] = "minecraft:hero_of_the_village",
        [33] = "minecraft:darkness",
    };
    private static readonly HashSet<string> MobEffectInstanceCarrierItems = new()
    {
        "minecraft:potion", "minecraft:splash_potion", "minecraft:lingering_potion", "minecraft:tipped_arrow",
    };

    public MobEffectIdFix(Schema outputSchema) : base(outputSchema, false) { }

    protected override TypeRewriteRule MakeRule()
    {
        var rules = new List<TypeRewriteRule>
        {
            new NamedEntityTagFix(GetInputSchema(), "BlockEntityMobEffectIdFix", References.BlockEntity, "minecraft:beacon",
                tag => UpdateMobEffectIdField(UpdateMobEffectIdField(tag, "Primary", "primary_effect"), "Secondary", "secondary_effect")).GetRule(),
            new NamedEntityTagFix(GetInputSchema(), "EntityMobEffectIdFix mooshroom", References.Entity, "minecraft:mooshroom",
                FixMooshroomTag).GetRule(),
            new NamedEntityTagFix(GetInputSchema(), "EntityMobEffectIdFix arrow", References.Entity, "minecraft:arrow",
                tag => UpdateMobEffectInstanceList(tag, "CustomPotionEffects", "custom_potion_effects")).GetRule(),
            new NamedEntityTagFix(GetInputSchema(), "EntityMobEffectIdFix area_effect_cloud", References.Entity, "minecraft:area_effect_cloud",
                tag => UpdateMobEffectInstanceList(tag, "Effects", "effects")).GetRule(),
            FixTypeEverywhereTyped("LivingEntityMobEffectIdFix", GetInputSchema().GetType(References.Entity),
                entity => entity.Update(DSL.RemainderFinder(), tag => UpdateMobEffectInstanceList(tag, "ActiveEffects", "active_effects"))),
            FixTypeEverywhereTyped("PlayerMobEffectIdFix", GetInputSchema().GetType(References.Player),
                player => player.Update(DSL.RemainderFinder(), tag => UpdateMobEffectInstanceList(tag, "ActiveEffects", "active_effects"))),
            FixTypeEverywhereTyped("ItemStackMobEffectIdFix", GetInputSchema().GetType(References.ItemStack),
                stack => stack.Update(DSL.RemainderFinder(), FixItemStack))
        };
        return TypeRewriteRule.Seq(rules);
    }

    public static Dynamic<object> UpdateMobEffectIdField(Dynamic<object> input, string oldFieldName, string newFieldName)
        => UpdateMobEffectIdField(input, oldFieldName, input, newFieldName);

    public static Dynamic<object> UpdateMobEffectIdField(Dynamic<object> input, string oldFieldName, Dynamic<object> output,
        string newFieldName)
    {
        var idValue = input.Get(oldFieldName).AsNumber().Result();
        if (!idValue.IsPresent) return output.RenameField(oldFieldName, newFieldName);
        var newId = IdMap.TryGetValue((int)idValue.Get(), out var mapped)
            ? output.CreateString(mapped)
            : output.CreateString("minecraft:speed");
        return output.RenameField(oldFieldName, newFieldName).Set(newFieldName, newId);
    }

    public static Dynamic<object> UpdateMobEffectInstanceList(Dynamic<object> input, string oldField, string newField)
    {
        var newValue = input.Get(oldField).AsStream().Result();
        var result = input.RenameField(oldField, newField);
        return newValue.IsPresent
            ? result.Set(newField, input.CreateList(newValue.Get().Select(UpdateMobEffectInstance)))
            : result;
    }

    private static Dynamic<object> UpdateMobEffectInstance(Dynamic<object> input)
    {
        var result = UpdateMobEffectIdField(input, "Id", "id")
            .RenameField("Ambient", "ambient")
            .RenameField("Amplifier", "amplifier")
            .RenameField("Duration", "duration")
            .RenameField("ShowParticles", "show_particles")
            .RenameField("ShowIcon", "show_icon");
        var hidden = input.Get("HiddenEffect").Result();
        result = result.RenameField("HiddenEffect", "hidden_effect");
        if (hidden.IsPresent) result = result.Set("hidden_effect", UpdateMobEffectInstance(hidden.Get()));
        return result;
    }

    private static Dynamic<object> UpdateSuspiciousStewEntry(Dynamic<object> input)
    {
        var entry = UpdateMobEffectIdField(input, "EffectId", "id");
        var duration = input.Get("EffectDuration").Result();
        entry = entry.RenameField("EffectDuration", "duration");
        return duration.IsPresent ? entry.Set("duration", duration.Get()) : entry;
    }

    private static Dynamic<object> FixMooshroomTag(Dynamic<object> entityTag)
    {
        var entry = UpdateSuspiciousStewEntry(entityTag);
        var initialEntry = entityTag.EmptyMap();
        var remainder = entityTag.Remove("EffectId").Remove("EffectDuration");
        if (entry.AsMap().Result().IsPresent && entry.AsMap().Result().Get().Any())
            remainder = remainder.Set("stew_effects", entityTag.CreateList(new[] { entry }));
        return remainder;
    }

    private static Dynamic<object> FixSuspiciousStewTag(Dynamic<object> tag)
    {
        var effects = tag.Get("Effects").AsStream().Result();
        var result = tag.RenameField("Effects", "effects");
        return effects.IsPresent ? result.Set("effects", tag.CreateList(effects.Get().Select(UpdateSuspiciousStewEntry))) : result;
    }

    private static Dynamic<object> FixItemStack(Dynamic<object> input)
    {
        var id = NamespacedSchema.EnsureNamespaced(input.Get("id").AsString(string.Empty));
        if (id == "minecraft:suspicious_stew")
            return input.Update("tag", tag => FixSuspiciousStewTag(tag));
        if (MobEffectInstanceCarrierItems.Contains(id))
            return input.Update("tag", tag => UpdateMobEffectInstanceList(tag, "CustomPotionEffects", "custom_potion_effects"));
        return input;
    }
}

//unflattens particle option strings into map structures, maps to vanilla ParticleUnflatteningFix
public class ParticleUnflatteningFix : DataFix
{
    public ParticleUnflatteningFix(Schema outputSchema) : base(outputSchema, true) { }

    protected override TypeRewriteRule MakeRule()
        => WriteFixAndRead("ParticleUnflatteningFix",
            GetInputSchema().GetType(References.Particle),
            GetOutputSchema().GetType(References.Particle),
            FixDynamic);

    private static Dynamic<object> FixDynamic(Dynamic<object> input)
    {
        var textOpt = input.AsString().Result();
        if (!textOpt.IsPresent) return input;
        var parts = textOpt.Get().Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
        var id = NamespacedSchema.EnsureNamespaced(parts[0]);
        var result = input.CreateMap(new[]
        {
            new Pair<Dynamic<object>, Dynamic<object>>(input.CreateString("type"), input.CreateString(id)),
        });
        var contents = parts.Length > 1 ? parts[1] : string.Empty;
        switch (id)
        {
            case "minecraft:item":
                return contents.Length == 0 ? result : FixItem(result, contents);
            case "minecraft:block":
            case "minecraft:block_marker":
            case "minecraft:falling_dust":
            case "minecraft:dust_pillar":
                return contents.Length == 0 ? result : FixBlock(result, contents);
            case "minecraft:dust":
                return FixDust(result, contents);
            case "minecraft:dust_color_transition":
                return FixDustTransition(result, contents);
            case "minecraft:sculk_charge":
                return float.TryParse(contents, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var roll)
                    ? result.Set("roll", result.CreateFloat(roll))
                    : result;
            case "minecraft:shriek":
                return int.TryParse(contents, out var delay) ? result.Set("delay", result.CreateInt(delay)) : result;
            case "minecraft:vibration":
                return FixVibration(result, contents);
            default:
                return result;
        }
    }

    private static Dynamic<object> FixItem(Dynamic<object> result, string contents)
    {
        var tagStart = contents.IndexOf('{');
        var id = tagStart == -1 ? contents : contents[..tagStart];
        var item = result.EmptyMap().Set("id", result.CreateString(id)).Set("count", result.CreateInt(1));
        if (tagStart != -1) item = item.Set("components", result.EmptyMap());
        return result.Set("item", item);
    }

    private static Dynamic<object> FixBlock(Dynamic<object> result, string contents)
    {
        var stateStart = contents.IndexOf('[');
        var blockName = stateStart == -1 ? contents : contents[..stateStart];
        var state = result.EmptyMap().Set("Name", result.CreateString(NamespacedSchema.EnsureNamespaced(blockName)));
        if (stateStart != -1)
        {
            var end = contents.LastIndexOf(']');
            var propsText = end > stateStart ? contents[(stateStart + 1)..end] : string.Empty;
            var props = result.EmptyMap();
            foreach (var part in propsText.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = part.Split('=', 2);
                if (kv.Length == 2) props = props.Set(kv[0].Trim(), result.CreateString(kv[1].Trim()));
            }
            if (props.AsMap().Result().IsPresent && props.AsMap().Result().Get().Any())
                state = state.Set("Properties", props);
        }
        return result.Set("block_state", state);
    }

    private static bool TryParseFloats(string text, out float[] values)
    {
        values = Array.Empty<float>();
        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 3) return false;
        values = new float[parts.Length];
        for (var i = 0; i < parts.Length; i++)
            if (!float.TryParse(parts[i], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out values[i]))
                return false;
        return true;
    }

    private static Dynamic<object> FixDust(Dynamic<object> result, string contents)
    {
        if (!TryParseFloats(contents, out var values)) return result;
        var vector = result.CreateList(new[] { result.CreateFloat(values[0]), result.CreateFloat(values[1]), result.CreateFloat(values[2]) });
        var scale = values.Length >= 4 ? values[3] : 1.0f;
        return result.Set("color", vector).Set("scale", result.CreateFloat(scale));
    }

    private static Dynamic<object> FixDustTransition(Dynamic<object> result, string contents)
    {
        if (!TryParseFloats(contents, out var values) || values.Length < 7) return result;
        var from = result.CreateList(new[] { result.CreateFloat(values[0]), result.CreateFloat(values[1]), result.CreateFloat(values[2]) });
        var to = result.CreateList(new[] { result.CreateFloat(values[4]), result.CreateFloat(values[5]), result.CreateFloat(values[6]) });
        return result.Set("from_color", from).Set("to_color", to).Set("scale", result.CreateFloat(values[3]));
    }

    private static Dynamic<object> FixVibration(Dynamic<object> result, string contents)
    {
        if (!TryParseFloats(contents, out var values) || values.Length < 4) return result;
        var pos = result.CreateList(new[]
        {
            result.CreateInt((int)MathF.Floor(values[0])),
            result.CreateInt((int)MathF.Floor(values[1])),
            result.CreateInt((int)MathF.Floor(values[2])),
        });
        var destination = result.CreateMap(new[]
        {
            new Pair<Dynamic<object>, Dynamic<object>>(result.CreateString("type"), result.CreateString("minecraft:block")),
            new Pair<Dynamic<object>, Dynamic<object>>(result.CreateString("pos"), pos),
        });
        return result.Set("destination", destination).Set("arrival_in_ticks", result.CreateInt((int)values[3]));
    }
}
