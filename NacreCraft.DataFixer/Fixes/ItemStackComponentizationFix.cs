using NacreCraft.Codec;
using NacreCraft.DataFixer.Schemas;

namespace NacreCraft.DataFixer.Fixes;

//converts legacy item stack tag fields into data components, maps to vanilla ItemStackComponentizationFix
//Covers the common gameplay components; unrecognized old tag fields survive under minecraft:custom_data
public class ItemStackComponentizationFix : DataFix
{
    private static readonly HashSet<string> BooleanBlockStateProperties = new()
    {
        "attached", "bottom", "conditional", "disarmed", "drag", "distance", "down", "east", "enabled", "extended",
        "eye", "hanging", "has_bottle_0", "has_bottle_1", "has_bottle_2", "has_brewed", "in_wall", "level", "locked",
        "north", "occupied", "open", "persistent", "powered", "rail_shape", "short", "signal_fire", "snowy", "south",
        "triggered", "up", "waterlogged", "west",
    };

    public ItemStackComponentizationFix(Schema outputSchema) : base(outputSchema, true) { }

    protected override TypeRewriteRule MakeRule()
        => WriteFixAndRead("ItemStack componentization",
            GetInputSchema().GetType(References.ItemStack),
            GetOutputSchema().GetType(References.ItemStack),
            FixItemStack);

    public static Dynamic<object> FixProfile(Dynamic<object> dynamic) => FixHelpers.FixProfile(dynamic);

    public static Dynamic<object> FixBlockStatePredicate(Dynamic<object> predicate, string blockStateString)
    {
        var stateStart = blockStateString.IndexOf('[');
        var name = stateStart < 0 ? blockStateString : blockStateString[..stateStart];
        var state = predicate.EmptyMap().Set("Name", predicate.CreateString(NamespacedSchema.EnsureNamespaced(name)));
        if (stateStart < 0) return state;
        var end = blockStateString.LastIndexOf(']');
        if (end <= stateStart) return state;
        var props = predicate.EmptyMap();
        foreach (var part in blockStateString[(stateStart + 1)..end].Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split('=', 2);
            if (kv.Length != 2) continue;
            var key = kv[0].Trim();
            var value = kv[1].Trim();
            if (BooleanBlockStateProperties.Contains(key) && bool.TryParse(value, out var boolValue))
                value = boolValue.ToString().ToLowerInvariant();
            props = props.Set(key, predicate.CreateString(value));
        }
        return state.Set("Properties", props);
    }

    public static Dynamic<object> FixDisplay(Dynamic<object> display, int hideFlags)
    {
        var result = display.EmptyMap();
        var name = display.Get("Name").Result();
        if (name.IsPresent) result = result.Set("custom_name", name.Get());
        var lore = display.Get("Lore").Result();
        if (lore.IsPresent) result = result.Set("lore", lore.Get());
        var color = display.Get("color").AsNumber().Result();
        if (color.IsPresent || (hideFlags & 64) != 0)
        {
            var dyed = display.EmptyMap().Set("rgb", display.CreateInt(color.IsPresent ? (int)color.Get() : 10511680));
            if ((hideFlags & 64) != 0) dyed = dyed.Set("show_in_tooltip", display.CreateBoolean(false));
            result = result.Set("dyed_color", dyed);
        }
        return result;
    }

    private static Dynamic<object> FixItemStack(Dynamic<object> stack)
    {
        var idOpt = stack.Get("id").AsString().Result();
        var countOpt = stack.Get("Count").AsNumber().Result();
        if (!idOpt.IsPresent || !countOpt.IsPresent) return stack;
        var item = NamespacedSchema.EnsureNamespaced(idOpt.Get());
        var count = (int)countOpt.Get();
        var remainder = stack.Remove("id").Remove("Count");
        var tagData = remainder.Get("tag").Result();
        var tag = tagData.IsPresent ? tagData.Get() : remainder.EmptyMap();
        remainder = remainder.Remove("tag");
        var components = remainder.EmptyMap();

        Dynamic<object> Take(string key)
        {
            var value = tag.Get(key).Result();
            tag = tag.Remove(key);
            return value.IsPresent ? value.Get() : remainder.EmptyMap();
        }

        bool HasTag(string key) => tag.Get(key).Result().IsPresent;
        void Set(string component, Dynamic<object> value) => components = components.Set(component, value);

        var customName = tag.Get("CustomName").Result();
        if (customName.IsPresent) { Set("minecraft:custom_name", customName.Get()); tag = tag.Remove("CustomName"); }
        var lore = tag.Get("Lore").Result();
        if (lore.IsPresent) { Set("minecraft:lore", lore.Get()); tag = tag.Remove("Lore"); }
        var display = tag.Get("display").Result();
        if (display.IsPresent)
        {
            var fixedDisplay = FixDisplay(display.Get(), tag.Get("HideFlags").AsInt(0));
            foreach (var field in new[] { "custom_name", "lore", "dyed_color" })
            {
                var value = fixedDisplay.Get(field).Result();
                if (value.IsPresent) Set("minecraft:" + field, value.Get());
            }
            tag = tag.Remove("display");
        }
        if (HasTag("Unbreakable") && tag.Get("Unbreakable").AsBoolean(false))
            Set("minecraft:unbreakable", remainder.EmptyMap());
        tag = tag.Remove("Unbreakable").Remove("HideFlags");
        var repairCost = tag.Get("RepairCost").AsNumber().Result();
        if (repairCost.IsPresent) { Set("minecraft:repair_cost", remainder.CreateInt((int)repairCost.Get())); tag = tag.Remove("RepairCost"); }
        var damage = tag.Get("Damage").AsNumber().Result();
        if (damage.IsPresent) { Set("minecraft:damage", remainder.CreateInt((int)damage.Get())); tag = tag.Remove("Damage"); }
        var modelData = tag.Get("CustomModelData").AsNumber().Result();
        if (modelData.IsPresent) { Set("minecraft:custom_model_data", remainder.CreateInt((int)modelData.Get())); tag = tag.Remove("CustomModelData"); }
        var enchantments = tag.Get("Enchantments").Result();
        if (enchantments.IsPresent)
        {
            Set("minecraft:enchantments", BuildEnchantments(remainder, enchantments.Get()));
            tag = tag.Remove("Enchantments");
        }
        var storedEnchantments = tag.Get("StoredEnchantments").Result();
        if (storedEnchantments.IsPresent)
        {
            Set("minecraft:stored_enchantments", BuildEnchantments(remainder, storedEnchantments.Get()));
            tag = tag.Remove("StoredEnchantments");
        }
        var attributes = tag.Get("AttributeModifiers").Result();
        if (attributes.IsPresent)
        {
            Set("minecraft:attribute_modifiers", remainder.EmptyMap().Set("modifiers", attributes.Get()));
            tag = tag.Remove("AttributeModifiers");
        }
        var glint = tag.Get("EnchantmentGlintOverride").Result();
        if (glint.IsPresent) { Set("minecraft:enchantment_glint_override", glint.Get()); tag = tag.Remove("EnchantmentGlintOverride"); }
        var canDestroy = tag.Get("CanDestroy").Result();
        if (canDestroy.IsPresent)
        {
            Set("minecraft:can_break", BuildPredicates(remainder, canDestroy.Get()));
            tag = tag.Remove("CanDestroy");
        }
        var canPlaceOn = tag.Get("CanPlaceOn").Result();
        if (canPlaceOn.IsPresent)
        {
            Set("minecraft:can_place_on", BuildPredicates(remainder, canPlaceOn.Get()));
            tag = tag.Remove("CanPlaceOn");
        }
        MoveTagToComponent(tag, ref components, ref tag, "EntityTag", "minecraft:entity_data", remainder);
        MoveTagToComponent(tag, ref components, ref tag, "BlockEntityTag", "minecraft:block_entity_data", remainder);
        MoveTagToComponent(tag, ref components, ref tag, "BucketEntityData", "minecraft:bucket_entity_data", remainder);
        MoveTagToComponent(tag, ref components, ref tag, "Trim", "minecraft:trim", remainder);
        MoveTagToComponent(tag, ref components, ref tag, "ChargedProjectiles", "minecraft:charged_projectiles", remainder);
        MoveTagToComponent(tag, ref components, ref tag, "Fireworks", "minecraft:fireworks", remainder);
        MoveTagToComponent(tag, ref components, ref tag, "MapId", "minecraft:map_id", remainder);
        MoveTagToComponent(tag, ref components, ref tag, "DecoratedPot", "minecraft:pot_decorations", remainder);
        var skullOwner = tag.Get("SkullOwner").Result();
        if (skullOwner.IsPresent)
        {
            Set("minecraft:profile", FixProfile(skullOwner.Get()));
            tag = tag.Remove("SkullOwner");
        }

        var potion = tag.Get("Potion").Result();
        var potionEffects = tag.Get("CustomPotionEffects").Result();
        var potionColor = tag.Get("CustomPotionColor").Result();
        if (potion.IsPresent || potionEffects.IsPresent || potionColor.IsPresent)
        {
            var contents = remainder.EmptyMap();
            if (potion.IsPresent) contents = contents.Set("potion", potion.Get());
            if (potionEffects.IsPresent) contents = contents.Set("custom_effects", potionEffects.Get());
            if (potionColor.IsPresent) contents = contents.Set("custom_color", potionColor.Get());
            Set("minecraft:potion_contents", contents);
            tag = tag.Remove("Potion").Remove("CustomPotionEffects").Remove("CustomPotionColor");
        }

        if (item == "minecraft:suspicious_stew")
            MoveTagToComponent(tag, ref components, ref tag, "effects", "minecraft:suspicious_stew_effects", remainder);
        if (item == "minecraft:goat_horn")
            MoveTagToComponent(tag, ref components, ref tag, "instrument", "minecraft:instrument", remainder);
        if (item == "minecraft:debug_stick")
            MoveTagToComponent(tag, ref components, ref tag, "DebugProperty", "minecraft:debug_stick_state", remainder);
        if (item == "minecraft:knowledge_book")
            MoveTagToComponent(tag, ref components, ref tag, "Recipes", "minecraft:recipes", remainder);
        if (item == "minecraft:writable_book")
        {
            var pages = tag.Get("pages").Result();
            if (pages.IsPresent)
            {
                Set("minecraft:writable_book_content", remainder.EmptyMap().Set("pages", pages.Get()));
                tag = tag.Remove("pages");
            }
        }
        if (item == "minecraft:written_book")
        {
            var pages = tag.Get("pages").Result();
            var content = remainder.EmptyMap();
            if (pages.IsPresent) content = content.Set("pages", pages.Get());
            foreach (var field in new[] { "title", "author", "generation", "resolved" })
            {
                var value = tag.Get(field).Result();
                if (!value.IsPresent) continue;
                content = content.Set(field, value.Get());
                tag = tag.Remove(field);
            }
            if (!content.Equals(remainder.EmptyMap()))
                Set("minecraft:written_book_content", content);
        }
        if (item == "minecraft:player_head" || item == "minecraft:skull")
        {
            var owner = tag.Get("SkullOwner").Result();
            if (owner.IsPresent)
            {
                Set("minecraft:profile", FixProfile(owner.Get()));
                tag = tag.Remove("SkullOwner");
            }
        }

        var leftover = tag;
        if (leftover.AsMap().Result().IsPresent && leftover.AsMap().Result().Get().Any())
            components = components.Set("minecraft:custom_data", leftover);

        var result = remainder.EmptyMap().Set("id", remainder.CreateString(item)).Set("count", remainder.CreateInt(count));
        foreach (var entry in remainder.AsMapOpt())
            if (entry.First.AsString(string.Empty) is not ("id" or "count" or "components"))
                result = result.Set(entry.First, entry.Second);
        if (components.AsMap().Result().IsPresent && components.AsMap().Result().Get().Any())
            result = result.Set("components", components);
        return result;
    }

    private static void MoveTagToComponent(Dynamic<object> tag, ref Dynamic<object> components, ref Dynamic<object> tagRef,
        string key, string component, Dynamic<object> remainder)
    {
        var value = tag.Get(key).Result();
        if (!value.IsPresent) return;
        components = components.Set(component, value.Get());
        tagRef = tag.Remove(key);
    }

    private static Dynamic<object> BuildEnchantments(Dynamic<object> remainder, Dynamic<object> list)
    {
        var levels = remainder.EmptyMap();
        foreach (var entry in list.AsStreamOpt())
        {
            var id = NamespacedSchema.EnsureNamespaced(entry.Get("id").AsString(string.Empty));
            var lvl = entry.Get("lvl").AsInt(1);
            levels = levels.Set(id, remainder.CreateInt(lvl));
        }
        return remainder.EmptyMap().Set("levels", levels);
    }

    private static Dynamic<object> BuildPredicates(Dynamic<object> remainder, Dynamic<object> list)
    {
        var predicates = list.AsStreamOpt().Select(entry => entry.AsString(string.Empty))
            .Select(text => FixBlockStatePredicate(remainder, NamespacedSchema.EnsureNamespaced(text))).ToList();
        return remainder.EmptyMap().Set("predicates", remainder.CreateList(predicates));
    }
}
