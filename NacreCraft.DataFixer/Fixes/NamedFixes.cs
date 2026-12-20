using NacreCraft.Codec;
using NacreCraft.DataFixer.Schemas;

namespace NacreCraft.DataFixer.Fixes;

//area effect cloud duration scale, maps to vanilla AreaEffectCloudDurationScaleFix
public class AreaEffectCloudDurationScaleFix : NamedRemainderFix
{
    public AreaEffectCloudDurationScaleFix(Schema outputSchema)
        : base(outputSchema, false, "AreaEffectCloudDurationScaleFix", References.Entity, "minecraft:area_effect_cloud") { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
        => tag.Set("potion_duration_scale", tag.CreateFloat(0.25f));
}

//area effect cloud potion component migration, maps to vanilla AreaEffectCloudPotionFix
public class AreaEffectCloudPotionFix : NamedRemainderFix
{
    public AreaEffectCloudPotionFix(Schema outputSchema)
        : base(outputSchema, false, "AreaEffectCloudPotionFix", References.Entity, "minecraft:area_effect_cloud") { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
    {
        var color = tag.Get("Color").Result();
        var effects = tag.Get("effects").Result();
        var potion = tag.Get("Potion").Result();
        var result = tag.Remove("Color").Remove("effects").Remove("Potion");
        if (!color.IsPresent && !effects.IsPresent && !potion.IsPresent) return result;
        var contents = result.EmptyMap();
        if (color.IsPresent) contents = contents.Set("custom_color", color.Get());
        if (effects.IsPresent) contents = contents.Set("custom_effects", effects.Get());
        if (potion.IsPresent) contents = contents.Set("potion", potion.Get());
        return result.Set("potion_contents", contents);
    }
}

//banner pattern id/name format migration, maps to vanilla BannerPatternFormatFix
public class BannerPatternFormatFix : NamedRemainderFix
{
    private static readonly Dictionary<string, string> PatternIdMap = new()
    {
        ["b"] = "minecraft:base", ["bl"] = "minecraft:square_bottom_left", ["br"] = "minecraft:square_bottom_right",
        ["tl"] = "minecraft:square_top_left", ["tr"] = "minecraft:square_top_right", ["bs"] = "minecraft:stripe_bottom",
        ["ts"] = "minecraft:stripe_top", ["ls"] = "minecraft:stripe_left", ["rs"] = "minecraft:stripe_right",
        ["cs"] = "minecraft:stripe_center", ["ms"] = "minecraft:stripe_middle", ["drs"] = "minecraft:stripe_downright",
        ["dls"] = "minecraft:stripe_downleft", ["ss"] = "minecraft:small_stripes", ["cr"] = "minecraft:cross",
        ["sc"] = "minecraft:straight_cross", ["bt"] = "minecraft:triangle_bottom", ["tt"] = "minecraft:triangle_top",
        ["bts"] = "minecraft:triangles_bottom", ["tts"] = "minecraft:triangles_top", ["ld"] = "minecraft:diagonal_left",
        ["rd"] = "minecraft:diagonal_up_right", ["lud"] = "minecraft:diagonal_up_left", ["rud"] = "minecraft:diagonal_right",
        ["mc"] = "minecraft:circle", ["mr"] = "minecraft:rhombus", ["vh"] = "minecraft:half_vertical",
        ["hh"] = "minecraft:half_horizontal", ["vhr"] = "minecraft:half_vertical_right", ["hhb"] = "minecraft:half_horizontal_bottom",
        ["bo"] = "minecraft:border", ["cbo"] = "minecraft:curly_border", ["gra"] = "minecraft:gradient",
        ["gru"] = "minecraft:gradient_up", ["bri"] = "minecraft:bricks", ["glb"] = "minecraft:globe",
        ["cre"] = "minecraft:creeper", ["sku"] = "minecraft:skull", ["flo"] = "minecraft:flower",
        ["moj"] = "minecraft:mojang", ["pig"] = "minecraft:piglin",
    };

    public BannerPatternFormatFix(Schema outputSchema)
        : base(outputSchema, false, "BannerPatternFormatFix", References.BlockEntity, "minecraft:banner") { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
        => tag.RenameAndFixField("Patterns", "patterns", patterns => patterns.CreateList(patterns.AsStreamOpt().Select(FixLayer)));

    private static Dynamic<object> FixLayer(Dynamic<object> layer)
    {
        var result = layer.RenameAndFixField("Pattern", "pattern", pattern =>
        {
            var id = pattern.AsString(string.Empty);
            if (PatternIdMap.TryGetValue(id, out var mapped)) return pattern.CreateString(mapped);
            return pattern.CreateString(NamespacedSchema.EnsureNamespaced(id));
        });
        var colorName = ExtraDataFixUtils.DyeColorIdToName(result.Get("Color").AsInt(0));
        return result.Set("color", result.CreateString(colorName)).Remove("Color");
    }
}

//furnace burn time field rename, maps to vanilla BlockEntityFurnaceBurnTimeFix
public class BlockEntityFurnaceBurnTimeFix : NamedRemainderFix
{
    public BlockEntityFurnaceBurnTimeFix(Schema outputSchema, string entityType)
        : base(outputSchema, false, "BlockEntityFurnaceBurnTimeFix" + entityType, References.BlockEntity, entityType) { }

    public Dynamic<object> FixBurnTime(Dynamic<object> data)
    {
        var result = data.RenameField("CookTime", "cooking_time_spent")
            .RenameField("CookTimeTotal", "cooking_total_time")
            .RenameField("BurnTime", "lit_time_remaining");
        var litTime = result.Get("lit_time_remaining").Result();
        return litTime.IsPresent ? result.Set("lit_total_time", litTime.Get()) : result;
    }

    protected override Dynamic<object> FixTag(Dynamic<object> tag) => FixBurnTime(tag);
}

//copper golem numeric weather state to serialized name, maps to vanilla CopperGolemWeatherStateFix
public class CopperGolemWeatherStateFix : NamedRemainderFix
{
    public CopperGolemWeatherStateFix(Schema outputSchema)
        : base(outputSchema, false, "CopperGolemWeatherStateFix", References.Entity, "minecraft:copper_golem") { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
        => tag.Update("weather_state", value =>
        {
            var name = value.AsInt(0) switch
            {
                1 => "exposed",
                2 => "weathered",
                3 => "oxidized",
                _ => "unaffected",
            };
            return value.CreateString(name);
        });
}

//fixes wolf max health from 20 to 40, maps to vanilla FixWolfHealth
public class FixWolfHealth : NamedRemainderFix
{
    public FixWolfHealth(Schema outputSchema)
        : base(outputSchema, false, "FixWolfHealth", References.Entity, "minecraft:wolf") { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
    {
        var adjusted = false;
        var updated = tag.Update("Attributes", attributes => attributes.CreateList(attributes.AsStreamOpt().Select(attribute =>
        {
            var name = NamespacedSchema.EnsureNamespaced(attribute.Get("Name").AsString(string.Empty));
            if (name != "minecraft:generic.max_health") return attribute;
            return attribute.Update("Base", @base =>
            {
                if (Math.Abs(@base.AsDouble(0.0) - 20.0) > 1e-6) return @base;
                adjusted = true;
                return @base.CreateDouble(40.0);
            });
        })));
        if (adjusted)
            updated = updated.Update("Health", health => health.CreateFloat(health.AsFloat(0.0f) * 2.0f));
        return updated;
    }
}

//migrates player head SkullOwner/ExtraType into profile, maps to vanilla PlayerHeadBlockProfileFix
public class PlayerHeadBlockProfileFix : NamedRemainderFix
{
    public PlayerHeadBlockProfileFix(Schema outputSchema)
        : base(outputSchema, false, "PlayerHeadBlockProfileFix", References.BlockEntity, "minecraft:skull") { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
    {
        var skullOwner = tag.Get("SkullOwner").Result();
        var extraType = tag.Get("ExtraType").Result();
        var source = skullOwner.IsPresent ? skullOwner.Get() : extraType.IsPresent ? extraType.Get() : null;
        if (source is null) return tag;
        return tag.Remove("SkullOwner").Remove("ExtraType").Set("profile", FixHelpers.FixProfile(source));
    }
}

//sets villager data finalized flag, maps to vanilla VillagerSetVillagerDataFinalized
public class VillagerSetVillagerDataFinalized : NamedRemainderFix
{
    public VillagerSetVillagerDataFinalized(Schema outputSchema)
        : base(outputSchema, true, "Villager VillagerDataFinalized default value", References.Entity, "minecraft:villager") { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
        => tag.Set("VillagerDataFinalized", tag.CreateBoolean(true));
}

//sets zombie villager data finalized flag, maps to vanilla ZombieVillagerSetVillagerDataFinalized
public class ZombieVillagerSetVillagerDataFinalized : NamedRemainderFix
{
    public ZombieVillagerSetVillagerDataFinalized(Schema outputSchema)
        : base(outputSchema, true, "Zombie Villager VillagerDataFinalized default value", References.Entity, "minecraft:zombie_villager") { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
        => tag.Set("VillagerDataFinalized", tag.CreateBoolean(true));
}

//migrates sign legacy text fields to front_text/back_text, maps to vanilla BlockEntitySignDoubleSidedEditableTextFix
public class BlockEntitySignDoubleSidedEditableTextFix : NamedEntityWriteReadFix
{
    public static readonly IReadOnlyList<string> FieldsToDrop = new[]
    {
        "Text1", "Text2", "Text3", "Text4", "FilteredText1", "FilteredText2", "FilteredText3", "FilteredText4",
        "Color", "GlowingText",
    };
    public const string FilteredCorrect = "_filtered_correct";
    private const string DefaultColor = "black";

    public BlockEntitySignDoubleSidedEditableTextFix(Schema outputSchema, string name, string entityName)
        : base(outputSchema, true, name, References.BlockEntity, entityName) { }

    protected override Dynamic<object> Fix(Dynamic<object> input)
    {
        var result = input.Set("front_text", FixFrontTextTag(input))
            .Set("back_text", CreateDefaultText(input))
            .Set("is_waxed", input.CreateBoolean(false))
            .Set(FilteredCorrect, input.CreateBoolean(true));
        foreach (var field in FieldsToDrop) result = result.Remove(field);
        return result;
    }

    private static Dynamic<object> FixFrontTextTag(Dynamic<object> tag)
    {
        var emptyLine = LegacyComponentDataFixUtils.CreateEmptyComponent(tag.Ops);
        var textLines = GetLines(tag, "Text").Select(line => line.Result().IsPresent ? line.GetOrThrow() : emptyLine).ToList();
        var text = tag.EmptyMap()
            .Set("messages", tag.CreateList(textLines))
            .Set("color", tag.Get("Color").Result().IsPresent ? tag.Get("Color").GetOrThrow() : tag.CreateString(DefaultColor))
            .Set("has_glowing_text", tag.Get("GlowingText").Result().IsPresent ? tag.Get("GlowingText").GetOrThrow() : tag.CreateBoolean(false));
        var filtered = GetLines(tag, "FilteredText").ToList();
        if (filtered.Any(f => f.Result().IsPresent))
            text = text.Set("filtered_messages", tag.CreateList(filtered.Select((line, index) =>
                line.Result().IsPresent ? line.GetOrThrow() : textLines[Math.Min(index, textLines.Count - 1)])));
        return text;
    }

    private static IEnumerable<OptionalDynamic<object>> GetLines(Dynamic<object> tag, string prefix)
    {
        for (var i = 1; i <= 4; i++) yield return tag.Get(prefix + i);
    }

    private static Dynamic<object> CreateDefaultText(Dynamic<object> tag)
    {
        var empty = LegacyComponentDataFixUtils.CreateEmptyComponent(tag.Ops);
        return tag.EmptyMap()
            .Set("messages", tag.CreateList(new[] { empty, empty, empty, empty }))
            .Set("color", tag.CreateString(DefaultColor))
            .Set("has_glowing_text", tag.CreateBoolean(false));
    }
}

//migrates horse body armor item fields, maps to vanilla HorseBodyArmorItemFix
public class HorseBodyArmorItemFix : NamedEntityWriteReadFix
{
    private readonly string _previousBodyArmorTag;
    private readonly bool _clearArmorItems;

    public HorseBodyArmorItemFix(Schema outputSchema, string entityName, string previousBodyArmorTag, bool clearArmorItems)
        : base(outputSchema, true, "Horse armor fix for " + entityName, References.Entity, entityName)
    {
        _previousBodyArmorTag = previousBodyArmorTag;
        _clearArmorItems = clearArmorItems;
    }

    protected override Dynamic<object> Fix(Dynamic<object> input)
    {
        var previous = input.Get(_previousBodyArmorTag).Result();
        if (!previous.IsPresent) return input;
        var output = input.Remove(_previousBodyArmorTag);
        if (_clearArmorItems)
        {
            output = output.Update("ArmorItems", items => items.CreateList(FixHelpers.MapIndexed(
                    items.AsStream().Result().IsPresent ? items.AsStream().Result().Get().ToList() : new List<Dynamic<object>>(),
                    (entry, index) => index == 2 ? entry.EmptyMap() : entry)))
                .Update("ArmorDropChances", chances => chances.CreateList(FixHelpers.MapIndexed(
                    chances.AsStream().Result().IsPresent ? chances.AsStream().Result().Get().ToList() : new List<Dynamic<object>>(),
                    (entry, index) => index == 2 ? entry.CreateFloat(0.085f) : entry)));
        }
        return output.Set("body_armor_item", previous.Get()).Set("body_armor_drop_chance", input.CreateFloat(2.0f));
    }
}

//inserts tnt block state and renames fuse, maps to vanilla PrimedTntBlockStateFixer
public class PrimedTntBlockStateFixer : NamedEntityWriteReadFix
{
    public PrimedTntBlockStateFixer(Schema outputSchema)
        : base(outputSchema, true, "PrimedTnt BlockState fixer", References.Entity, "minecraft:tnt") { }

    protected override Dynamic<object> Fix(Dynamic<object> input)
    {
        var state = input.CreateMap(new[]
        {
            new Pair<Dynamic<object>, Dynamic<object>>(input.CreateString("Name"), input.CreateString("minecraft:tnt")),
        });
        var output = input.Set("block_state", state);
        var fuse = output.Get("Fuse").Result();
        if (fuse.IsPresent) output = output.Set("fuse", fuse.Get());
        return output;
    }
}

//removes empty item in brushable block, maps to vanilla RemoveEmptyItemInBrushableBlockFix
public class RemoveEmptyItemInBrushableBlockFix : NamedEntityWriteReadFix
{
    public RemoveEmptyItemInBrushableBlockFix(Schema outputSchema)
        : base(outputSchema, false, "RemoveEmptyItemInSuspiciousBlockFix", References.BlockEntity, "minecraft:brushable_block") { }

    protected override Dynamic<object> Fix(Dynamic<object> input)
    {
        var item = input.Get("item").Result();
        if (!item.IsPresent) return input;
        var id = NamespacedSchema.EnsureNamespaced(item.Get().Get("id").AsString("minecraft:air"));
        var count = item.Get().Get("count").AsInt(0);
        return id == "minecraft:air" || count == 0 ? input.Remove("item") : input;
    }
}

//moves tipped arrow potion fields into item tag, maps to vanilla TippedArrowPotionToItemFix
public class TippedArrowPotionToItemFix : NamedEntityWriteReadFix
{
    public TippedArrowPotionToItemFix(Schema outputSchema)
        : base(outputSchema, false, "TippedArrowPotionToItemFix", References.Entity, "minecraft:arrow") { }

    protected override Dynamic<object> Fix(Dynamic<object> input)
    {
        var potion = input.Get("Potion").Result();
        var effects = input.Get("custom_potion_effects").Result();
        var color = input.Get("Color").Result();
        if (!potion.IsPresent && !effects.IsPresent && !color.IsPresent) return input;
        var result = input.Remove("Potion").Remove("custom_potion_effects").Remove("Color");
        return result.Update("Item", item =>
        {
            var tag = item.Get("tag").Result().IsPresent ? item.Get("tag").GetOrThrow() : item.EmptyMap();
            if (potion.IsPresent) tag = tag.Set("Potion", potion.Get());
            if (effects.IsPresent) tag = tag.Set("custom_potion_effects", effects.Get());
            if (color.IsPresent) tag = tag.Set("CustomPotionColor", color.Get());
            return item.Set("tag", tag);
        });
    }
}

//drops invalid sign data fields, maps to vanilla DropInvalidSignDataFix
public class DropInvalidSignDataFix : NamedRemainderFix
{
    public DropInvalidSignDataFix(Schema outputSchema, string entityName)
        : base(outputSchema, false, "DropInvalidSignDataFix for " + entityName, References.BlockEntity, entityName) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
    {
        if (tag.Get(BlockEntitySignDoubleSidedEditableTextFix.FilteredCorrect).AsBoolean(false))
            return tag.Remove(BlockEntitySignDoubleSidedEditableTextFix.FilteredCorrect);
        var result = tag.Update("front_text", FixText).Update("back_text", FixText);
        foreach (var field in BlockEntitySignDoubleSidedEditableTextFix.FieldsToDrop) result = result.Remove(field);
        return result;
    }

    private static Dynamic<object> FixText(Dynamic<object> text)
    {
        var filtered = text.Get("filtered_messages").AsStream().Result();
        if (!filtered.IsPresent) return text;
        var empty = LegacyComponentDataFixUtils.CreateEmptyComponent(text.Ops);
        var messages = text.Get("messages").AsStream().Result().IsPresent
            ? text.Get("messages").AsStream().Result().Get().ToList()
            : new List<Dynamic<object>>();
        var fixedFiltered = filtered.Get().Select((line, index) =>
            line.AsString(string.Empty) == empty.AsString(string.Empty)
                ? (index < messages.Count ? messages[index] : empty)
                : line).ToList();
        if (fixedFiltered.Count == messages.Count && fixedFiltered.Zip(messages).All(p => p.First.AsString(string.Empty) == p.Second.AsString(string.Empty)))
            return text.Remove("filtered_messages");
        return text.Set("filtered_messages", text.CreateList(fixedFiltered));
    }
}

//fixes block pos formats and field renames across entities/block entities/items, maps to vanilla BlockPosFormatAndRenamesFix
public class BlockPosFormatAndRenamesFix : DataFix
{
    private static readonly string[] PatrollingMobs =
    {
        "minecraft:witch", "minecraft:ravager", "minecraft:pillager", "minecraft:illusioner", "minecraft:evoker", "minecraft:vindicator",
    };

    public BlockPosFormatAndRenamesFix(Schema outputSchema) : base(outputSchema, true) { }

    protected override TypeRewriteRule MakeRule()
    {
        var rules = new List<TypeRewriteRule>
        {
            NamedRule(References.Entity, "minecraft:bee", tag => tag.RenameAndFixField("HivePos", "hive_pos", FixHelpers.FixBlockPos)
                .RenameAndFixField("FlowerPos", "flower_pos", FixHelpers.FixBlockPos)),
            NamedRule(References.Entity, "minecraft:end_crystal", tag => tag.RenameField("BeamTarget", "beam_target")),
            NamedRule(References.Entity, "minecraft:wandering_trader", tag => tag.RenameField("WanderTarget", "wander_target")),
            NamedRule(References.BlockEntity, "minecraft:beehive", tag => tag.RenameAndFixField("FlowerPos", "flower_pos", FixHelpers.FixBlockPos)),
            NamedRule(References.BlockEntity, "minecraft:end_gateway", tag => tag.RenameField("ExitPortal", "exit_portal")),
            FixTypeEverywhereTyped("BlockPos format in Leash for mobs", GetInputSchema().GetType(References.Entity),
                input => input.Update(DSL.RemainderFinder(), tag => tag.RenameAndFixField("Leash", "leash", FixHelpers.FixBlockPos))),
            FixTypeEverywhereTyped("BlockPos format for compass target", GetInputSchema().GetType(References.ItemStack),
                input => input.Update(DSL.RemainderFinder(), tag => tag.Update("LodestonePos", FixHelpers.FixBlockPos)))
        };
        foreach (var mob in PatrollingMobs)
            rules.Add(NamedRule(References.Entity, mob, tag => tag.RenameAndFixField("PatrolTarget", "patrol_target", FixHelpers.FixBlockPos)));
        return TypeRewriteRule.Seq(rules.ToList());
    }

    private TypeRewriteRule NamedRule(DSL.ITypeReference type, string entityName, Func<Dynamic<object>, Dynamic<object>> fix)
        => new NamedEntityTagFix(GetInputSchema(), $"BlockPos format for {entityName}", type, entityName, fix).GetRule();
}

//converts inline BlockPos fields into list fields, maps to vanilla InlineBlockPosFormatFix
public class InlineBlockPosFormatFix : DataFix
{
    public InlineBlockPosFormatFix(Schema outputSchema) : base(outputSchema, false) { }

    protected override TypeRewriteRule MakeRule()
    {
        var playerRule = FixTypeEverywhereTyped("InlineBlockPosFormatFix - player",
            GetInputSchema().GetType(References.Player), player =>
                player.Update(DSL.RemainderFinder(), FixPlayer));
        var entityRule = FixTypeEverywhereTyped("InlineBlockPosFormatFix - entity",
            GetInputSchema().GetType(References.Entity), entity =>
                entity.Update(DSL.RemainderFinder(), FixEntity));
        return TypeRewriteRule.Seq(playerRule, entityRule);
    }

    private static Dynamic<object> FixLivingEntity(Dynamic<object> tag)
        => tag.ApplyFixInline("SleepingX", "SleepingY", "SleepingZ", "sleeping_pos");

    private static Dynamic<object> FixPlayer(Dynamic<object> tag)
    {
        var result = FixLivingEntity(tag);
        var x = result.Get("SpawnX").AsNumber().Result();
        var y = result.Get("SpawnY").AsNumber().Result();
        var z = result.Get("SpawnZ").AsNumber().Result();
        if (x.IsPresent && y.IsPresent && z.IsPresent)
        {
            var respawn = result.CreateMap(new[]
            {
                new Pair<Dynamic<object>, Dynamic<object>>(result.CreateString("pos"),
                    ExtraDataFixUtils.CreateBlockPos(result, (int)x.Get(), (int)y.Get(), (int)z.Get())),
            });
            respawn = Dynamic<object>.CopyField(result, "SpawnAngle", respawn, "angle");
            respawn = Dynamic<object>.CopyField(result, "SpawnDimension", respawn, "dimension");
            respawn = Dynamic<object>.CopyField(result, "SpawnForced", respawn, "forced");
            result = result.Remove("SpawnX").Remove("SpawnY").Remove("SpawnZ").Remove("SpawnAngle")
                .Remove("SpawnDimension").Remove("SpawnForced").Set("respawn", respawn);
        }
        var entered = result.Get("enteredNetherPosition").Result();
        if (entered.IsPresent)
        {
            var pos = entered.Get();
            var list = new[] { pos.CreateDouble(pos.Get("x").AsDouble(0.0)), pos.CreateDouble(pos.Get("y").AsDouble(0.0)), pos.CreateDouble(pos.Get("z").AsDouble(0.0)) };
            result = result.Remove("enteredNetherPosition").Set("entered_nether_pos", result.CreateList(list));
        }
        return result;
    }

    private static Dynamic<object> FixEntity(Dynamic<object> tag)
    {
        var result = FixLivingEntity(tag);
        result = result.RenameField("LifeTicks", "life_ticks")
            .ApplyFixInline("BoundX", "BoundY", "BoundZ", "bound_pos");
        result = result.RenameField("Size", "size")
            .ApplyFixInline("AX", "AY", "AZ", "anchor_pos");
        result = result.Remove("TravelPosX").Remove("TravelPosY").Remove("TravelPosZ")
            .ApplyFixInline("HomePosX", "HomePosY", "HomePosZ", "home_pos")
            .RenameField("HasEgg", "has_egg");
        return result.ApplyFixInline("TileX", "TileY", "TileZ", "block_pos");
    }
}

//migrates entity equipment fields into equipment map, maps to vanilla EquipmentFormatFix
public class EquipmentFormatFix : SimpleRemainderFix
{
    public EquipmentFormatFix(Schema outputSchema)
        : base(outputSchema, "EquipmentFormatFix", References.EntityEquipment, true) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
    {
        var equipment = tag.EmptyMap();
        equipment = MoveSlot(tag, equipment, "ArmorItems", 0, "feet");
        equipment = MoveSlot(tag, equipment, "ArmorItems", 1, "legs");
        equipment = MoveSlot(tag, equipment, "ArmorItems", 2, "chest");
        equipment = MoveSlot(tag, equipment, "ArmorItems", 3, "head");
        equipment = MoveSlot(tag, equipment, "HandItems", 0, "mainhand");
        equipment = MoveSlot(tag, equipment, "HandItems", 1, "offhand");
        var bodyArmor = tag.Get("body_armor_item").Result();
        if (bodyArmor.IsPresent) equipment = equipment.Set("body", bodyArmor.Get());
        var saddle = tag.Get("saddle").Result();
        if (saddle.IsPresent) equipment = equipment.Set("saddle", saddle.Get());
        var result = tag.Remove("ArmorItems").Remove("HandItems").Remove("body_armor_item").Remove("saddle");
        var map = equipment.AsMap().Result();
        return map.IsPresent && map.Get().Any() ? result.Set("equipment", equipment) : result;
    }

    private static Dynamic<object> MoveSlot(Dynamic<object> tag, Dynamic<object> equipment, string field, int index, string slot)
    {
        var list = tag.Get(field).AsStream().Result();
        if (!list.IsPresent) return equipment;
        var items = list.Get().ToList();
        if (index >= items.Count) return equipment;
        var item = items[index];
        if (item.Get("id").AsString(string.Empty).Length == 0) return equipment;
        return equipment.Set(slot, item);
    }
}

//moves player inventory equipment slots into equipment map, maps to vanilla PlayerEquipmentFix
public class PlayerEquipmentFix : SimpleRemainderFix
{
    private static readonly Dictionary<int, string> SlotTranslations = new()
    {
        [100] = "feet", [101] = "legs", [102] = "chest", [103] = "head", [-106] = "offhand",
    };

    public PlayerEquipmentFix(Schema outputSchema) : base(outputSchema, "Player Equipment Fix", References.Player, true) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
    {
        var equipment = new List<Dynamic<object>>();
        var inventory = tag.Get("Inventory").AsStream().Result();
        var remaining = inventory.IsPresent ? inventory.Get().ToList() : new List<Dynamic<object>>();
        var kept = new List<Dynamic<object>>();
        foreach (var item in remaining)
        {
            var slot = item.Get("Slot").AsInt(-1);
            if (SlotTranslations.TryGetValue(slot, out var name))
            {
                var moved = item.Remove("Slot");
                equipment.Add(item.EmptyMap()
                    .Set("slot", item.CreateString(name))
                    .Set("item", moved));
            }
            else
            {
                kept.Add(item);
            }
        }
        var result = tag.Set("Inventory", tag.CreateList(kept));
        if (equipment.Count > 0)
        {
            var map = tag.EmptyMap();
            foreach (var entry in equipment)
            {
                var slot = entry.Get("slot").AsString(string.Empty);
                map = map.Set(slot, entry.Get("item").AsStream().Result().IsPresent
                    ? entry.Get("item").GetOrThrow()
                    : entry.EmptyMap());
            }
            result = result.Set("equipment", map);
        }
        return result;
    }
}

//shifts chested horse inventories to zero-based slot indices, maps to vanilla ChestedHorsesInventoryZeroIndexingFix
public class ChestedHorsesInventoryZeroIndexingFix : DataFix
{
    private static readonly string[] HorseIds = { "minecraft:llama", "minecraft:trader_llama", "minecraft:mule", "minecraft:donkey" };

    public ChestedHorsesInventoryZeroIndexingFix(Schema outputSchema) : base(outputSchema, false) { }

    protected override TypeRewriteRule MakeRule()
    {
        var rules = HorseIds.Select(id => new NamedEntityTagFix(GetInputSchema(),
            "Fix non-zero indexing in chest horse type " + id, References.Entity, id,
            tag => tag.Update("Items", items => items.CreateList(items.AsStreamOpt().Select(stack =>
                stack.Update("Slot", slot => slot.CreateByte((byte)(slot.AsInt(2) - 2))))))).GetRule()).ToArray();
        return TypeRewriteRule.Seq(rules.ToList());
    }
}
