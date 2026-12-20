using NacreCraft.Codec;
using NacreCraft.DataFixer.Schemas;

namespace NacreCraft.DataFixer.Fixes;

//converts banner entity custom name to item_name component, maps to vanilla BannerEntityCustomNameToOverrideComponentFix
public class BannerEntityCustomNameToOverrideComponentFix : NamedRemainderFix
{
    public BannerEntityCustomNameToOverrideComponentFix(Schema outputSchema)
        : base(outputSchema, false, "Banner entity custom_name to item_name component fix", References.BlockEntity, "minecraft:banner") { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
    {
        var customName = tag.Get("CustomName").AsString().Result();
        if (!customName.IsPresent) return tag;
        var translation = LegacyComponentDataFixUtils.ExtractTranslationString(customName.Get());
        if (!translation.IsPresent || translation.Get() != "block.minecraft.ominous_banner") return tag;
        var components = tag.Get("components").Result().IsPresent ? tag.Get("components").GetOrThrow() : tag.EmptyMap();
        components = components.EmptyMap()
            .Set("minecraft:item_name", tag.CreateString(customName.Get()))
            .Set("minecraft:hide_additional_tooltip", components.EmptyMap());
        return tag.Set("components", components).Remove("CustomName");
    }
}

//fixes beehive and bee field names, maps to vanilla BeehiveFieldRenameFix
public class BeehiveFieldRenameFix : NamedRemainderFix
{
    public BeehiveFieldRenameFix(Schema outputSchema)
        : base(outputSchema, true, "BeehiveFieldRenameFix", References.BlockEntity, "minecraft:beehive") { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
    {
        var result = tag.Remove("Bees");
        if (result.Get("bees").AsStream().Result().IsPresent)
            result = result.Update("bees", bees => bees.CreateList(bees.AsStreamOpt().Select(bee =>
                bee.Remove("EntityData")
                    .RenameField("TicksInHive", "ticks_in_hive")
                    .RenameField("MinOccupationTicks", "min_ticks_in_hive"))));
        return result;
    }
}

//recomputes chunk blending_data for overworld chunks, maps to vanilla BlendingDataFix
public class BlendingDataFix : DataFix
{
    private static readonly HashSet<string> StatusesToSkipBlending = new()
    {
        "minecraft:empty", "minecraft:structure_starts", "minecraft:structure_references", "minecraft:biomes",
    };
    private readonly string _name;

    public BlendingDataFix(Schema outputSchema) : base(outputSchema, false)
        => _name = "Blending Data Fix v" + outputSchema.GetVersionKey();

    protected override TypeRewriteRule MakeRule()
        => FixTypeEverywhereTyped(_name, GetOutputSchema().GetType(References.Chunk), chunk =>
            chunk.Update(DSL.RemainderFinder(), tag => UpdateChunkTag(tag, tag.Get(ChunkHeightAndBiomeFix.DatafixerContextTag))));

    public static Dynamic<object> UpdateChunkTag(Dynamic<object> chunkTag, OptionalDynamic<object> contextTag)
    {
        var result = chunkTag.Remove("blending_data");
        var context = contextTag.Result();
        var isOverworld = context.IsPresent && context.Get().Get("dimension").AsString(string.Empty) == "minecraft:overworld";
        var statusOpt = result.Get("Status").AsString().Result();
        if (!isOverworld || !statusOpt.IsPresent) return result;
        var status = NamespacedSchema.EnsureNamespaced(statusOpt.Get());
        var belowZero = result.Get("below_zero_retrogen").Result();
        if (!StatusesToSkipBlending.Contains(status))
            return UpdateBlendingData(result, 384, -64);
        if (belowZero.IsPresent)
        {
            var target = NamespacedSchema.EnsureNamespaced(belowZero.Get().Get("target_status").AsString("empty"));
            if (!StatusesToSkipBlending.Contains(target))
                return UpdateBlendingData(result, 256, 0);
        }
        return result;
    }

    private static Dynamic<object> UpdateBlendingData(Dynamic<object> tag, int height, int minY)
    {
        var map = tag.CreateMap(new[]
        {
            new Pair<Dynamic<object>, Dynamic<object>>(tag.CreateString("min_section"), tag.CreateInt(minY >> 4)),
            new Pair<Dynamic<object>, Dynamic<object>>(tag.CreateString("max_section"), tag.CreateInt((minY + height) >> 4)),
        });
        return tag.Set("blending_data", map);
    }
}

//removes client light data from chunk tags, maps to vanilla ChunkDeleteLightFix
public class ChunkDeleteLightFix : SimpleRemainderFix
{
    public ChunkDeleteLightFix(Schema outputSchema)
        : base(outputSchema, "ChunkDeleteLightFix", References.Chunk) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
    {
        var result = tag.Remove("isLightOn");
        if (result.Get("sections").AsStream().Result().IsPresent)
            result = result.Update("sections", sections => sections.CreateList(sections.AsStreamOpt().Select(section =>
                section.Remove("BlockLight").Remove("SkyLight"))));
        return result;
    }
}

//unpacks chunk ticket positions from packed long to [x,z] list, maps to vanilla ChunkTicketUnpackPosFix
public class ChunkTicketUnpackPosFix : SimpleRemainderFix
{
    public ChunkTicketUnpackPosFix(Schema outputSchema)
        : base(outputSchema, "ChunkTicketUnpackPosFix", References.SavedDataTickets) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
        => tag.Update("data", data => data.Update("tickets", tickets => tickets.CreateList(tickets.AsStreamOpt().Select(ticket =>
            ticket.Update("chunk_pos", chunkPos =>
            {
                var key = chunkPos.AsLong(0L);
                var x = (int)(key & 0xFFFFFFFFL);
                var z = (int)(((ulong)key >> 32) & 0xFFFFFFFFUL);
                return chunkPos.CreateList(new[] { chunkPos.CreateInt(x), chunkPos.CreateInt(z) });
            })))));
}

//moves day time into overworld world clock, maps to vanilla DayTimeToClockFix
public class DayTimeToClockFix : SimpleRemainderFix
{
    public DayTimeToClockFix(Schema outputSchema)
        : base(outputSchema, "DayTimeToClockFix", References.Level) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
    {
        var gameTime = tag.Get("Time").AsLong(0L);
        var dayTime = tag.Get("DayTime").AsLong(gameTime);
        var result = tag.Remove("DayTime");
        var clock = result.EmptyMap().Set("total_ticks", result.CreateLong(dayTime)).Set("paused", result.CreateBoolean(false));
        return result.Set("world_clocks", result.EmptyMap().Set("minecraft:overworld", clock));
    }
}

//splits debug profile looking_at keys, maps to vanilla DebugProfileLookingAtSplitFix
public class DebugProfileLookingAtSplitFix : SimpleRemainderFix
{
    public DebugProfileLookingAtSplitFix(Schema outputSchema)
        : base(outputSchema, "DebugProfileLookingAtSplitFix", References.DebugProfile) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
        => tag.Update("custom", custom => custom.UpdateMapValues(entry =>
        {
            var key = entry.First.AsString(string.Empty);
            if (key == "minecraft:looking_at_block") key = "minecraft:looking_at_block_state";
            else if (key == "minecraft:looking_at_fluid") key = "minecraft:looking_at_fluid_state";
            return new Pair<Dynamic<object>, Dynamic<object>>(entry.First.CreateString(key), entry.Second);
        }));
}

//renames debug profile inF3 overlay option, maps to vanilla DebugProfileOverlayReferenceFix
public class DebugProfileOverlayReferenceFix : SimpleRemainderFix
{
    public DebugProfileOverlayReferenceFix(Schema outputSchema)
        : base(outputSchema, "DebugProfileOverlayReferenceFix", References.DebugProfile) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
        => tag.Update("custom", custom => custom.UpdateMapValues(entry =>
            new Pair<Dynamic<object>, Dynamic<object>>(entry.First,
                entry.Second.AsString(string.Empty) == "inF3" ? entry.Second.CreateString("inOverlay") : entry.Second)));
}

//removes empty item stacks from hotbar, maps to vanilla EmptyItemInHotbarFix
public class EmptyItemInHotbarFix : SimpleRemainderFix
{
    public EmptyItemInHotbarFix(Schema outputSchema) : base(outputSchema, "EmptyItemInHotbarFix", References.Hotbar) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
    {
        var stream = tag.AsStream().Result();
        if (!stream.IsPresent) return tag;
        return tag.CreateList(stream.Get().Select(item =>
        {
            var id = NamespacedSchema.EnsureNamespaced(item.Get("id").AsString("minecraft:air"));
            var count = item.Get("Count").AsInt(0);
            return id == "minecraft:air" || count <= 0 ? item.EmptyMap() : item;
        }));
    }
}

//removes empty second buy item from villager trades, maps to vanilla EmptyItemInVillagerTradeFix
public class EmptyItemInVillagerTradeFix : DataFix
{
    public EmptyItemInVillagerTradeFix(Schema outputSchema) : base(outputSchema, false) { }

    protected override TypeRewriteRule MakeRule()
        => FixTypeEverywhereTyped("EmptyItemInVillagerTradeFix", GetInputSchema().GetType(References.VillagerTrade),
            trade => trade.Update(DSL.RemainderFinder(), FixTag));

    private static Dynamic<object> FixTag(Dynamic<object> input)
    {
        var buyB = input.Get("buyB").Result().IsPresent ? input.Get("buyB").GetOrThrow() : input.EmptyMap();
        var id = NamespacedSchema.EnsureNamespaced(buyB.Get("id").AsString("minecraft:air"));
        var count = buyB.Get("count").AsInt(0);
        return id == "minecraft:air" || count == 0 ? input.Remove("buyB") : input;
    }
}

//applies an attribute base value transform to an entity attribute, maps to vanilla EntityAttributeBaseValueFix
public class EntityAttributeBaseValueFix : NamedRemainderFix
{
    private readonly string _attributeId;
    private readonly Func<double, double> _valueFixer;

    public EntityAttributeBaseValueFix(Schema outputSchema, string name, string entityName, string attributeId,
        Func<double, double> valueFixer)
        : base(outputSchema, false, name, References.Entity, entityName)
    {
        _attributeId = attributeId;
        _valueFixer = valueFixer;
    }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
        => tag.Update("Attributes", attributes => attributes.CreateList(attributes.AsStreamOpt().Select(attribute =>
        {
            var id = NamespacedSchema.EnsureNamespaced(attribute.Get("id").AsString(string.Empty));
            if (id != _attributeId) return attribute;
            var @base = attribute.Get("base").AsDouble(0.0);
            return attribute.Set("base", attribute.CreateDouble(_valueFixer(@base)));
        })));
}

//converts FallDistance float to double, maps to vanilla EntityFallDistanceFloatToDoubleFix
public class EntityFallDistanceFloatToDoubleFix : DataFix
{
    private readonly DSL.ITypeReference _type;

    public EntityFallDistanceFloatToDoubleFix(Schema outputSchema, DSL.ITypeReference type) : base(outputSchema, false)
        => _type = type;

    protected override TypeRewriteRule MakeRule()
        => FixTypeEverywhereTyped("EntityFallDistanceFloatToDoubleFixFor" + _type.TypeName(),
            GetOutputSchema().GetType(_type), entity => entity.Update(DSL.RemainderFinder(),
                tag => tag.RenameAndFixField("FallDistance", "fall_distance", value => value.CreateDouble(value.AsFloat(0f))))); 
}

//converts forced chunk long list into ticket entries, maps to vanilla ForcedChunkToTicketFix
public class ForcedChunkToTicketFix : SimpleRemainderFix
{
    public ForcedChunkToTicketFix(Schema outputSchema)
        : base(outputSchema, "ForcedChunkToTicketFix", References.SavedDataTickets) { }

    protected override Dynamic<object> FixTag(Dynamic<object> remainder)
        => remainder.Update("data", data => data.RenameAndFixField("Forced", "tickets", forced =>
        {
            var longs = forced.AsStream().Result();
            return forced.CreateList(longs.IsPresent
                ? longs.Get().Select(item => item.AsLong(0L)).Select(l => forced.EmptyMap()
                    .Set("type", forced.CreateString("minecraft:forced"))
                    .Set("level", forced.CreateInt(31))
                    .Set("ticks_left", forced.CreateLong(0L))
                    .Set("chunk_pos", forced.CreateLong(l)))
                : Enumerable.Empty<Dynamic<object>>());
        }));
}

//renames and converts legacy game rules, maps to vanilla GameRuleRegistryFix
public class GameRuleRegistryFix : SimpleRemainderFix
{
    public GameRuleRegistryFix(Schema outputSchema) : base(outputSchema, "GameRuleRegistryFix", References.Level) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
        => tag.RenameAndFixField("GameRules", "game_rules", FixGameRules);

    private static Dynamic<object> FixGameRules(Dynamic<object> gameRules)
    {
        var doFireTick = bool.Parse(gameRules.Get("doFireTick").AsString("true"));
        var allowFireAway = bool.Parse(gameRules.Get("allowFireTicksAwayFromPlayer").AsString("false"));
        var fireSpreadRadius = !doFireTick ? 0 : !allowFireAway ? 128 : -1;
        var result = gameRules;
        if (fireSpreadRadius != 128)
            result = result.Set("minecraft:fire_spread_radius_around_player", result.CreateInt(fireSpreadRadius));
        result = result.Remove("spawnChunkRadius").Remove("entitiesWithPassengersCanUsePortals")
            .Remove("gameLoopFunction").Remove("doFireTick").Remove("allowFireTicksAwayFromPlayer");
        (string Old, string New, bool Inverted)[] boolRules =
        {
            ("allowEnteringNetherUsingPortals", "minecraft:allow_entering_nether_using_portals", false),
            ("announceAdvancements", "minecraft:show_advancement_messages", false),
            ("blockExplosionDropDecay", "minecraft:block_explosion_drop_decay", false),
            ("commandBlockOutput", "minecraft:command_block_output", false),
            ("enableCommandBlocks", "minecraft:command_blocks_work", false),
            ("commandBlocksEnabled", "minecraft:command_blocks_work", false),
            ("disableElytraMovementCheck", "minecraft:elytra_movement_check", true),
            ("disablePlayerMovementCheck", "minecraft:player_movement_check", true),
            ("disableRaids", "minecraft:raids", true),
            ("doDaylightCycle", "minecraft:advance_time", false),
            ("doEntityDrops", "minecraft:entity_drops", false),
            ("doImmediateRespawn", "minecraft:immediate_respawn", false),
            ("doInsomnia", "minecraft:spawn_phantoms", false),
            ("doLimitedCrafting", "minecraft:limited_crafting", false),
            ("doMobLoot", "minecraft:mob_drops", false),
            ("doMobSpawning", "minecraft:spawn_mobs", false),
            ("doPatrolSpawning", "minecraft:spawn_patrols", false),
            ("doTileDrops", "minecraft:block_drops", false),
            ("doTraderSpawning", "minecraft:spawn_wandering_traders", false),
            ("doVinesSpread", "minecraft:spread_vines", false),
            ("doWardenSpawning", "minecraft:spawn_wardens", false),
            ("doWeatherCycle", "minecraft:advance_weather", false),
            ("drowningDamage", "minecraft:drowning_damage", false),
            ("enderPearlsVanishOnDeath", "minecraft:ender_pearls_vanish_on_death", false),
            ("fallDamage", "minecraft:fall_damage", false),
            ("fireDamage", "minecraft:fire_damage", false),
            ("forgiveDeadPlayers", "minecraft:forgive_dead_players", false),
            ("freezeDamage", "minecraft:freeze_damage", false),
            ("globalSoundEvents", "minecraft:global_sound_events", false),
            ("keepInventory", "minecraft:keep_inventory", false),
            ("lavaSourceConversion", "minecraft:lava_source_conversion", false),
            ("locatorBar", "minecraft:locator_bar", false),
            ("logAdminCommands", "minecraft:log_admin_commands", false),
            ("mobExplosionDropDecay", "minecraft:mob_explosion_drop_decay", false),
            ("mobGriefing", "minecraft:mob_griefing", false),
            ("naturalRegeneration", "minecraft:natural_health_regeneration", false),
            ("projectilesCanBreakBlocks", "minecraft:projectiles_can_break_blocks", false),
            ("pvp", "minecraft:pvp", false),
            ("reducedDebugInfo", "minecraft:reduced_debug_info", false),
            ("sendCommandFeedback", "minecraft:send_command_feedback", false),
            ("showDeathMessages", "minecraft:show_death_messages", false),
            ("spawnMonsters", "minecraft:spawn_monsters", false),
            ("spawnerBlocksEnabled", "minecraft:spawner_blocks_work", false),
            ("spectatorsGenerateChunks", "minecraft:spectators_generate_chunks", false),
            ("tntExplodes", "minecraft:tnt_explodes", false),
            ("tntExplosionDropDecay", "minecraft:tnt_explosion_drop_decay", false),
            ("universalAnger", "minecraft:universal_anger", false),
            ("waterSourceConversion", "minecraft:water_source_conversion", false),
        };
        foreach (var (oldName, newName, inverted) in boolRules)
            result = result.RenameAndFixField(oldName, newName, value =>
            {
                var parsed = bool.Parse(value.AsString("false"));
                return value.CreateBoolean(inverted ? !parsed : parsed);
            });
        (string Old, string New, int Min, int Max)[] intRules =
        {
            ("commandModificationBlockLimit", "minecraft:max_block_modifications", 1, int.MaxValue),
            ("maxCommandChainLength", "minecraft:max_command_sequence_length", 0, int.MaxValue),
            ("maxCommandForkCount", "minecraft:max_command_forks", 0, int.MaxValue),
            ("maxEntityCramming", "minecraft:max_entity_cramming", 0, int.MaxValue),
            ("minecartMaxSpeed", "minecraft:max_minecart_speed", int.MinValue, int.MaxValue),
            ("playersNetherPortalCreativeDelay", "minecraft:players_nether_portal_creative_delay", 0, int.MaxValue),
            ("playersNetherPortalDefaultDelay", "minecraft:players_nether_portal_default_delay", 0, int.MaxValue),
            ("playersSleepingPercentage", "minecraft:players_sleeping_percentage", 0, int.MaxValue),
            ("randomTickSpeed", "minecraft:random_tick_speed", 0, int.MaxValue),
            ("snowAccumulationHeight", "minecraft:max_snow_accumulation_height", 0, 8),
            ("spawnRadius", "minecraft:respawn_radius", int.MinValue, int.MaxValue),
        };
        foreach (var (oldName, newName, min, max) in intRules)
            result = result.RenameAndFixField(oldName, newName, value => ConvertInteger(value, min, max));
        return result;
    }

    public static Dynamic<object> ConvertInteger(Dynamic<object> oldValue, int min)
        => ConvertInteger(oldValue, min, int.MaxValue);

    public static Dynamic<object> ConvertInteger(Dynamic<object> oldValue, int min, int max)
    {
        var text = oldValue.AsString(string.Empty);
        return int.TryParse(text, out var value)
            ? oldValue.CreateInt(Math.Clamp(value, min, max))
            : oldValue;
    }
}

//repairs invalid block entity lock tags, maps to vanilla InvalidBlockEntityLockFix
public class InvalidBlockEntityLockFix : SimpleRemainderFix
{
    public InvalidBlockEntityLockFix(Schema outputSchema)
        : base(outputSchema, "BlockEntityLockToComponentFix", References.BlockEntity) { }

    protected override Dynamic<object> FixTag(Dynamic<object> remainder)
    {
        var lockOpt = remainder.Get("Lock").Result();
        if (!lockOpt.IsPresent) return remainder;
        var fixedLock = InvalidLockComponentFix.FixLock(lockOpt.Get());
        return fixedLock is null ? remainder.Remove("Lock") : remainder.Set("Lock", fixedLock);
    }
}

//drops broken lock data components, maps to vanilla InvalidLockComponentFix
public class InvalidLockComponentFix : DataComponentRemainderFix
{
    public InvalidLockComponentFix(Schema outputSchema)
        : base(outputSchema, "InvalidLockComponentPredicateFix", "minecraft:lock") { }

    protected override Dynamic<object> FixComponent(Dynamic<object> input) => FixLock(input)!;

    public static Dynamic<object>? FixLock(Dynamic<object> input)
    {
        var components = input.Get("components");
        if (!components.Result().IsPresent) return input;
        var componentsDynamic = components.Result().Get();
        if (!IsMapWithOneField(componentsDynamic, "minecraft:custom_name", customName =>
                customName.AsString(string.Empty) == "\"\""))
            return input;
        return null;
    }

    public static bool IsMapWithOneField(Dynamic<object> input, string fieldName, Func<Dynamic<object>, bool> predicate)
    {
        var map = input.AsMap().Result();
        if (!map.IsPresent || map.Get().Count() != 1) return false;
        var field = input.Get(fieldName).Result();
        return field.IsPresent && predicate(field.Get());
    }
}

//migrates filled map/white banner custom_name component to item_name, maps to vanilla ItemStackCustomNameToOverrideComponentFix
public class ItemStackCustomNameToOverrideComponentFix : SimpleRemainderFix
{
    private static readonly HashSet<string> MapNames = new()
    {
        "filled_map.buried_treasure", "filled_map.explorer_jungle", "filled_map.explorer_swamp", "filled_map.mansion",
        "filled_map.monument", "filled_map.trial_chambers", "filled_map.village_desert", "filled_map.village_plains",
        "filled_map.village_savanna", "filled_map.village_snowy", "filled_map.village_taiga",
    };

    public ItemStackCustomNameToOverrideComponentFix(Schema outputSchema)
        : base(outputSchema, "ItemStack custom_name to item_name component fix", References.ItemStack) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
    {
        var id = NamespacedSchema.EnsureNamespaced(tag.Get("id").AsString(string.Empty));
        if (id != "minecraft:white_banner" && id != "minecraft:filled_map") return tag;
        var componentsOpt = tag.Get("components").Result();
        if (!componentsOpt.IsPresent) return tag;
        var components = componentsOpt.Get();
        var customName = components.Get("minecraft:custom_name").AsString().Result();
        if (!customName.IsPresent) return tag;
        var translation = LegacyComponentDataFixUtils.ExtractTranslationString(customName.Get());
        if (!translation.IsPresent) return tag;
        var matches = id == "minecraft:white_banner"
            ? translation.Get() == "block.minecraft.ominous_banner"
            : MapNames.Contains(translation.Get());
        if (!matches) return tag;
        return tag.Set("components", components.RenameField("minecraft:custom_name", "minecraft:item_name"));
    }
}

//restores legacy dragon fight data into level tag, maps to vanilla LegacyDragonFightFix
public class LegacyDragonFightFix : SimpleRemainderFix
{
    public LegacyDragonFightFix(Schema outputSchema) : base(outputSchema, "LegacyDragonFightFix", References.Level) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
    {
        if (tag.Get("DragonFight").Result().IsPresent) return tag;
        var dimensionData = tag.Get("DimensionData").Result();
        Dynamic<object>? legacy = null;
        if (dimensionData.IsPresent)
        {
            var one = dimensionData.Get().Get("1").Result();
            if (one.IsPresent) legacy = one.Get().Get("DragonFight").Result().IsPresent ? one.Get().Get("DragonFight").GetOrThrow() : null;
        }
        var fight = legacy is not null ? legacy.Update("ExitPortalLocation", FixHelpers.FixBlockPos) : tag.EmptyMap();
        return tag.Set("DragonFight", fight);
    }
}

//migrates legacy Border* level fields into world_border, maps to vanilla LegacyWorldBorderFix
public class LegacyWorldBorderFix : SimpleRemainderFix
{
    public LegacyWorldBorderFix(Schema outputSchema) : base(outputSchema, "LegacyWorldBorderFix", References.Level) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
    {
        var border = tag.EmptyMap()
            .Set("center_x", tag.CreateDouble(tag.Get("BorderCenterX").AsDouble(0.0)))
            .Set("center_z", tag.CreateDouble(tag.Get("BorderCenterZ").AsDouble(0.0)))
            .Set("size", tag.CreateDouble(tag.Get("BorderSize").AsDouble(5.9999968E7)))
            .Set("lerp_time", tag.CreateLong(tag.Get("BorderSizeLerpTime").AsLong(0L)))
            .Set("lerp_target", tag.CreateDouble(tag.Get("BorderSizeLerpTarget").AsDouble(0.0)))
            .Set("safe_zone", tag.CreateDouble(tag.Get("BorderSafeZone").AsDouble(5.0)))
            .Set("damage_per_block", tag.CreateDouble(tag.Get("BorderDamagePerBlock").AsDouble(0.2)))
            .Set("warning_blocks", tag.CreateInt(tag.Get("BorderWarningBlocks").AsInt(5)))
            .Set("warning_time", tag.CreateInt(tag.Get("BorderWarningTime").AsInt(15)));
        return tag.Remove("BorderCenterX").Remove("BorderCenterZ").Remove("BorderSize").Remove("BorderSizeLerpTime")
            .Remove("BorderSizeLerpTarget").Remove("BorderSafeZone").Remove("BorderDamagePerBlock")
            .Remove("BorderWarningBlocks").Remove("BorderWarningTime").Set("world_border", border);
    }
}

//migrates level.dat difficulty fields to difficulty_settings, maps to vanilla LevelDatDifficultyFix
public class LevelDatDifficultyFix : SimpleRemainderFix
{
    public LevelDatDifficultyFix(Schema outputSchema)
        : base(outputSchema, "LevelDatDifficultyFix", References.LightweightLevel) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
    {
        var difficulty = tag.Get("Difficulty").AsInt(2) switch
        {
            0 => "peaceful",
            1 => "easy",
            3 => "hard",
            _ => "normal",
        };
        var settings = tag.EmptyMap()
            .Set("difficulty", tag.CreateString(difficulty))
            .Set("hardcore", tag.CreateBoolean(tag.Get("hardcore").AsBoolean(false)))
            .Set("locked", tag.CreateBoolean(tag.Get("DifficultyLocked").AsBoolean(false)));
        return tag.Set("difficulty_settings", settings).Remove("Difficulty").Remove("hardcore").Remove("DifficultyLocked");
    }
}

//prepares level.dat fields for saved data migration, maps to vanilla LevelDatToSavedDataPreparationFix
public class LevelDatToSavedDataPreparationFix : DataFix
{
    public LevelDatToSavedDataPreparationFix(Schema outputSchema) : base(outputSchema, true) { }

    protected override TypeRewriteRule MakeRule()
        => FixTypeEverywhereTyped("LevelSplitSavedDataPreparationFix", GetInputSchema().GetType(References.Level),
            GetOutputSchema().GetType(References.Level), level => level.Update(DSL.RemainderFinder(), FixTag));

    private static Dynamic<object> FixTag(Dynamic<object> tag)
    {
        tag = FixDragonFight(tag);
        tag = FixWanderingTrader(tag);
        tag = FixWeatherData(tag);
        tag = FixScheduledEvents(tag);
        return FixWorldGenSettings(tag);
    }

    private static Dynamic<object> FixDragonFight(Dynamic<object> tag)
        => tag.RenameAndFixField("DragonFight", "dragon_fight", fight =>
        {
            var result = fight.RenameField("NeedsStateScanning", "needs_state_scanning")
                .RenameField("DragonKilled", "dragon_killed")
                .RenameField("PreviouslyKilled", "previously_killed")
                .RenameField("Dragon", "dragon_uuid")
                .RenameField("ExitPortalLocation", "exit_portal_location")
                .RenameField("Gateways", "gateways");
            if (fight.Get("IsRespawning").AsBoolean(false))
                result = result.Set("respawn_stage", tag.CreateString("start")).Set("respawn_time", tag.CreateInt(0));
            return result.Remove("IsRespawning");
        });

    private static Dynamic<object> FixWanderingTrader(Dynamic<object> tag)
    {
        var data = tag.EmptyMap()
            .Set("spawn_delay", tag.CreateInt(tag.Get("WanderingTraderSpawnDelay").AsInt(24000)))
            .Set("spawn_chance", tag.CreateInt(tag.Get("WanderingTraderSpawnChance").AsInt(25)));
        return tag.Set("wandering_trader_migration_data", data).Remove("WanderingTraderSpawnDelay")
            .Remove("WanderingTraderSpawnChance").Remove("WanderingTraderId");
    }

    private static Dynamic<object> FixWeatherData(Dynamic<object> tag)
    {
        var data = tag.EmptyMap()
            .Set("clear_weather_time", tag.CreateInt(tag.Get("clearWeatherTime").AsInt(0)))
            .Set("rain_time", tag.CreateInt(tag.Get("rainTime").AsInt(0)))
            .Set("thunder_time", tag.CreateInt(tag.Get("thunderTime").AsInt(0)))
            .Set("raining", tag.CreateBoolean(tag.Get("raining").AsBoolean(false)))
            .Set("thundering", tag.CreateBoolean(tag.Get("thundering").AsBoolean(false)));
        return tag.Remove("clearWeatherTime").Remove("rainTime").Remove("thunderTime")
            .Remove("raining").Remove("thundering").Set("weather_data", data);
    }

    private static Dynamic<object> FixScheduledEvents(Dynamic<object> tag)
    {
        var eventsOpt = tag.Get("ScheduledEvents").AsStream().Result();
        var events = eventsOpt.IsPresent
            ? eventsOpt.Get().Select(@event => @event.RenameField("Name", "id").RenameField("TriggerTime", "trigger_time")
                .RenameAndFixField("Callback", "callback", callback =>
                    callback.RenameField("Type", "type").RenameField("Name", "id"))).ToList()
            : new List<Dynamic<object>>();
        return tag.Remove("ScheduledEvents").Set("scheduled_events", tag.EmptyMap().Set("events", tag.CreateList(events)));
    }

    public static Dynamic<object> FixWorldGenSettings(Dynamic<object> levelData)
        => levelData.RenameAndFixField("WorldGenSettings", "world_gen_settings",
            tag => tag.RenameField("generate_features", "generate_structures"));
}

//formats map banner block positions, maps to vanilla MapBannerBlockPosFormatFix
public class MapBannerBlockPosFormatFix : SimpleRemainderFix
{
    public MapBannerBlockPosFormatFix(Schema outputSchema)
        : base(outputSchema, "MapBannerBlockPosFormatFix", References.SavedDataMapData) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
        => tag.Update("data", data => data.Update("banners", banners => banners.CreateList(banners.AsStreamOpt().Select(banner =>
            banner.Update("Pos", FixHelpers.FixBlockPos)))));
}

//sets ominous banner rarity to uncommon, maps to vanilla OminousBannerRarityFix
public class OminousBannerRarityFix : DataFix
{
    public OminousBannerRarityFix(Schema outputSchema) : base(outputSchema, false) { }

    protected override TypeRewriteRule MakeRule()
    {
        var bannerRule = new NamedEntityTagFix(GetInputSchema(), "Ominous Banner block entity common rarity to uncommon rarity fix",
            References.BlockEntity, "minecraft:banner", FixBanner).GetRule();
        var itemRule = FixTypeEverywhereTyped("Ominous Banner item stack common rarity to uncommon rarity fix",
            GetInputSchema().GetType(References.ItemStack), stack => stack.Update(DSL.RemainderFinder(), tag =>
            {
                var id = NamespacedSchema.EnsureNamespaced(tag.Get("id").AsString(string.Empty));
                return id == "minecraft:white_banner" ? FixBanner(tag) : tag;
            }));
        return TypeRewriteRule.Seq(bannerRule, itemRule);
    }

    private static Dynamic<object> FixBanner(Dynamic<object> tag)
    {
        var componentsOpt = tag.Get("components").Result();
        if (!componentsOpt.IsPresent) return tag;
        var components = componentsOpt.Get();
        var itemName = components.Get("minecraft:item_name").AsString().Result();
        if (!itemName.IsPresent) return tag;
        var translation = LegacyComponentDataFixUtils.ExtractTranslationString(itemName.Get());
        if (!translation.IsPresent || translation.Get() != "block.minecraft.ominous_banner") return tag;
        return tag.Set("components", components.Set("minecraft:rarity", components.CreateString("uncommon")));
    }
}

//migrates player respawn angle into respawn data, maps to vanilla PlayerRespawnDataFix
public class PlayerRespawnDataFix : SimpleRemainderFix
{
    public PlayerRespawnDataFix(Schema outputSchema)
        : base(outputSchema, "PlayerRespawnDataFix", References.Player) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
        => tag.Update("respawn", respawn => respawn
            .Set("dimension", respawn.CreateString(respawn.Get("dimension").AsString("minecraft:overworld")))
            .Set("yaw", respawn.CreateFloat(respawn.Get("angle").AsFloat(0f)))
            .Set("pitch", respawn.CreateFloat(0f))
            .Remove("angle"));
}

//renames raid saved data fields, maps to vanilla RaidRenamesDataFix
public class RaidRenamesDataFix : SimpleRemainderFix
{
    public RaidRenamesDataFix(Schema outputSchema)
        : base(outputSchema, "RaidRenamesDataFix", References.SavedDataRaids) { }

    protected override Dynamic<object> FixTag(Dynamic<object> container)
        => container.Update("data", data => data.RenameAndFixField("Raids", "raids", raids =>
                raids.CreateList(raids.AsStreamOpt().Select(FixRaid)))
            .RenameField("Tick", "tick").RenameField("NextAvailableID", "next_id"));

    private static Dynamic<object> FixRaid(Dynamic<object> raid)
        => raid.ApplyFixInline("CX", "CY", "CZ", "center")
            .RenameField("Id", "id").RenameField("Started", "started").RenameField("Active", "active")
            .RenameField("TicksActive", "ticks_active").RenameField("BadOmenLevel", "raid_omen_level")
            .RenameField("GroupsSpawned", "groups_spawned").RenameField("PreRaidTicks", "cooldown_ticks")
            .RenameField("PostRaidTicks", "post_raid_ticks").RenameField("TotalHealth", "total_health")
            .RenameField("NumGroups", "group_count").RenameField("Status", "status")
            .RenameField("HeroesOfTheVillage", "heroes_of_the_village");
}

//wraps random sequence saved data into sequences map, maps to vanilla RandomSequenceSettingsFix
public class RandomSequenceSettingsFix : SimpleRemainderFix
{
    public RandomSequenceSettingsFix(Schema outputSchema)
        : base(outputSchema, "RandomSequenceSettingsFix", References.SavedDataRandomSequences) { }

    protected override Dynamic<object> FixTag(Dynamic<object> container)
        => container.Update("data", tag => tag.EmptyMap().Set("sequences", tag));
}

//removes block entity tags for configured block entity ids, maps to vanilla RemoveBlockEntityTagFix
public class RemoveBlockEntityTagFix : DataFix
{
    private readonly HashSet<string> _blockEntityIdsToDrop;
    private readonly bool _useLegacyDataStructure;

    public RemoveBlockEntityTagFix(Schema outputSchema, HashSet<string> blockEntityIdsToDrop)
        : this(outputSchema, false, blockEntityIdsToDrop) { }

    public RemoveBlockEntityTagFix(Schema outputSchema, bool useLegacyDataStructure, HashSet<string> blockEntityIdsToDrop)
        : base(outputSchema, true)
    {
        _blockEntityIdsToDrop = blockEntityIdsToDrop;
        _useLegacyDataStructure = useLegacyDataStructure;
    }

    protected override TypeRewriteRule MakeRule()
    {
        var itemRule = FixTypeEverywhereTyped("ItemRemoveBlockEntityTagFix" + GetOutputSchema().GetVersionKey(),
            GetInputSchema().GetType(References.ItemStack), stack => stack.Update(DSL.RemainderFinder(), FixItemStack));
        var fallingRule = new NamedEntityTagFix(GetInputSchema(),
            "FallingBlockEntityRemoveBlockEntityTagFix" + GetOutputSchema().GetVersionKey(),
            References.Entity, "minecraft:falling_block", tag =>
            {
                var data = tag.Get("TileEntityData").Result();
                if (!data.IsPresent) return tag;
                var id = NamespacedSchema.EnsureNamespaced(data.Get().Get("id").AsString(string.Empty));
                return _blockEntityIdsToDrop.Contains(id) ? tag.Remove("TileEntityData") : tag;
            }).GetRule();
        var structureRule = FixTypeEverywhereTyped("StructureRemoveBlockEntityTagFix" + GetOutputSchema().GetVersionKey(),
            GetInputSchema().GetType(References.Structure), structure => structure.Update(DSL.RemainderFinder(), FixStructure));
        var chunkRule = FixTypeEverywhereTyped("BlockEntityChunkRemover" + GetOutputSchema().GetVersionKey(),
            GetInputSchema().GetType(References.Chunk), chunk => chunk.Update(DSL.RemainderFinder(), FixChunk));
        var convertRule = ConvertUnchecked("ItemRemoveBlockEntityTagFix - update block entity type" + GetOutputSchema().GetVersionKey(),
            GetInputSchema().GetType(References.BlockEntity), GetOutputSchema().GetType(References.BlockEntity));
        return TypeRewriteRule.Seq(itemRule, fallingRule, structureRule, chunkRule, convertRule);
    }

    private Dynamic<object> FixItemStack(Dynamic<object> stack)
    {
        if (_useLegacyDataStructure)
        {
            var result = stack.Update("tag", tag => RemoveLegacyBlockEntity(tag, "BlockEntityTag"));
            return result;
        }
        return stack.Update("components", components => RemoveModernBlockEntity(components, "minecraft:block_entity_data"));
    }

    private Dynamic<object> RemoveLegacyBlockEntity(Dynamic<object> tag, string field)
    {
        var data = tag.Get(field).Result();
        if (!data.IsPresent) return tag;
        var id = NamespacedSchema.EnsureNamespaced(data.Get().Get("id").AsString(string.Empty));
        return _blockEntityIdsToDrop.Contains(id) ? tag.Remove(field) : tag;
    }

    private Dynamic<object> RemoveModernBlockEntity(Dynamic<object> components, string field)
    {
        var data = components.Get(field).Result();
        if (!data.IsPresent) return components;
        var id = NamespacedSchema.EnsureNamespaced(data.Get().Get("id").AsString(string.Empty));
        return _blockEntityIdsToDrop.Contains(id) ? components.Remove(field) : components;
    }

    private Dynamic<object> FixStructure(Dynamic<object> structure)
        => structure.Update("blocks", blocks => blocks.CreateList(blocks.AsStreamOpt().Select(block =>
            block.Update("nbt", nbt => RemoveLegacyBlockEntity(nbt, "id")))));

    private Dynamic<object> FixChunk(Dynamic<object> chunk)
        => chunk.Update("block_entities", entities => entities.CreateList(entities.AsStreamOpt().Where(entity =>
        {
            var id = NamespacedSchema.EnsureNamespaced(entity.Get("id").AsString(string.Empty));
            return !_blockEntityIdsToDrop.Contains(id);
        })));
}

//renames legacy scoreboard display slot keys, maps to vanilla ScoreboardDisplaySlotFix
public class ScoreboardDisplaySlotFix : SimpleRemainderFix
{
    private static readonly Dictionary<string, string> SlotRenames = new()
    {
        ["slot_0"] = "list", ["slot_1"] = "sidebar", ["slot_2"] = "below_name",
        ["slot_3"] = "sidebar.team.black", ["slot_4"] = "sidebar.team.dark_blue", ["slot_5"] = "sidebar.team.dark_green",
        ["slot_6"] = "sidebar.team.dark_aqua", ["slot_7"] = "sidebar.team.dark_red", ["slot_8"] = "sidebar.team.dark_purple",
        ["slot_9"] = "sidebar.team.gold", ["slot_10"] = "sidebar.team.gray", ["slot_11"] = "sidebar.team.dark_gray",
        ["slot_12"] = "sidebar.team.blue", ["slot_13"] = "sidebar.team.green", ["slot_14"] = "sidebar.team.aqua",
        ["slot_15"] = "sidebar.team.red", ["slot_16"] = "sidebar.team.light_purple", ["slot_17"] = "sidebar.team.yellow",
        ["slot_18"] = "sidebar.team.white",
    };

    public ScoreboardDisplaySlotFix(Schema outputSchema)
        : base(outputSchema, "Scoreboard DisplaySlot rename", References.SavedDataScoreboard) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
        => tag.Update("data", data => data.Update("DisplaySlots", slots => slots.UpdateMapValues(entry =>
        {
            var key = entry.First.AsString(string.Empty);
            if (!SlotRenames.TryGetValue(key, out var renamed))
                return new Pair<Dynamic<object>, Dynamic<object>>(entry.First, entry.Second);
            return new Pair<Dynamic<object>, Dynamic<object>>(entry.First.CreateString(renamed), entry.Second);
        })));
}

//recipe and advancement rename maps for stonecutter fixes, maps to vanilla StonecutterRecipeRenameFix
public static class StonecutterRecipeRenameFix
{
    public static readonly IReadOnlyDictionary<string, string> RecipeRenames = new Dictionary<string, string>
    {
        ["minecraft:chiseled_stone_bricks_stone_from_stonecutting"] = "minecraft:chiseled_stone_bricks_from_stone_stonecutting",
        ["minecraft:end_stone_brick_slab_from_end_stone_brick_stonecutting"] = "minecraft:end_stone_brick_slab_from_end_stone_bricks_stonecutting",
        ["minecraft:end_stone_brick_stairs_from_end_stone_brick_stonecutting"] = "minecraft:end_stone_brick_stairs_from_end_stone_bricks_stonecutting",
        ["minecraft:end_stone_brick_wall_from_end_stone_brick_stonecutting"] = "minecraft:end_stone_brick_wall_from_end_stone_bricks_stonecutting",
        ["minecraft:mossy_stone_brick_slab_from_mossy_stone_brick_stonecutting"] = "minecraft:mossy_stone_brick_slab_from_mossy_stone_bricks_stonecutting",
        ["minecraft:mossy_stone_brick_stairs_from_mossy_stone_brick_stonecutting"] = "minecraft:mossy_stone_brick_stairs_from_mossy_stone_bricks_stonecutting",
        ["minecraft:mossy_stone_brick_wall_from_mossy_stone_brick_stonecutting"] = "minecraft:mossy_stone_brick_wall_from_mossy_stone_bricks_stonecutting",
        ["minecraft:prismarine_brick_slab_from_prismarine_stonecutting"] = "minecraft:prismarine_brick_slab_from_prismarine_bricks_stonecutting",
        ["minecraft:prismarine_brick_stairs_from_prismarine_stonecutting"] = "minecraft:prismarine_brick_stairs_from_prismarine_bricks_stonecutting",
        ["minecraft:quartz_slab_from_stonecutting"] = "minecraft:quartz_slab_from_quartz_block_stonecutting",
        ["minecraft:stone_brick_walls_from_stone_stonecutting"] = "minecraft:stone_brick_wall_from_stone_stonecutting",
    };

    public static readonly IReadOnlyDictionary<string, string> AdvancementRenames = new Dictionary<string, string>
    {
        ["minecraft:recipes/building_blocks/chiseled_stone_bricks_stone_from_stonecutting"] = "minecraft:recipes/building_blocks/chiseled_stone_bricks_from_stone_stonecutting",
        ["minecraft:recipes/building_blocks/end_stone_brick_slab_from_end_stone_brick_stonecutting"] = "minecraft:recipes/building_blocks/end_stone_brick_slab_from_end_stone_bricks_stonecutting",
        ["minecraft:recipes/building_blocks/end_stone_brick_stairs_from_end_stone_brick_stonecutting"] = "minecraft:recipes/building_blocks/end_stone_brick_stairs_from_end_stone_bricks_stonecutting",
        ["minecraft:recipes/decorations/end_stone_brick_wall_from_end_stone_brick_stonecutting"] = "minecraft:recipes/decorations/end_stone_brick_wall_from_end_stone_bricks_stonecutting",
        ["minecraft:recipes/building_blocks/mossy_stone_brick_slab_from_mossy_stone_brick_stonecutting"] = "minecraft:recipes/building_blocks/mossy_stone_brick_slab_from_mossy_stone_bricks_stonecutting",
        ["minecraft:recipes/building_blocks/mossy_stone_brick_stairs_from_mossy_stone_brick_stonecutting"] = "minecraft:recipes/building_blocks/mossy_stone_brick_stairs_from_mossy_stone_bricks_stonecutting",
        ["minecraft:recipes/building_blocks/mossy_stone_brick_wall_from_mossy_stone_brick_stonecutting"] = "minecraft:recipes/decorations/mossy_stone_brick_wall_from_mossy_stone_bricks_stonecutting",
        ["minecraft:recipes/building_blocks/prismarine_brick_slab_from_prismarine_stonecutting"] = "minecraft:recipes/building_blocks/prismarine_brick_slab_from_prismarine_bricks_stonecutting",
        ["minecraft:recipes/building_blocks/prismarine_brick_stairs_from_prismarine_stonecutting"] = "minecraft:recipes/building_blocks/prismarine_brick_stairs_from_prismarine_bricks_stonecutting",
        ["minecraft:recipes/building_blocks/quartz_slab_from_stonecutting"] = "minecraft:recipes/building_blocks/quartz_slab_from_quartz_block_stonecutting",
        ["minecraft:recipes/decorations/stone_brick_walls_from_stone_stonecutting"] = "minecraft:recipes/decorations/stone_brick_wall_from_stone_stonecutting",
    };
}

//renames consumable animation spear to trident, maps to vanilla TridentAnimationFix
public class TridentAnimationFix : DataComponentRemainderFix
{
    public TridentAnimationFix(Schema outputSchema)
        : base(outputSchema, "TridentAnimationFix", "minecraft:consumable") { }

    protected override Dynamic<object> FixComponent(Dynamic<object> input)
        => input.Update("animation", animation =>
            animation.AsString(string.Empty) == "spear" ? animation.CreateString("trident") : animation);
}

//converts world border warning time from seconds to ticks, maps to vanilla WorldBorderWarningTimeFix
public class WorldBorderWarningTimeFix : SimpleRemainderFix
{
    public WorldBorderWarningTimeFix(Schema outputSchema)
        : base(outputSchema, "WorldBorderWarningTimeFix", References.SavedDataWorldBorder) { }

    protected override Dynamic<object> FixTag(Dynamic<object> input)
        => input.Update("data", tag => tag.Update("warning_time", warningTime =>
            tag.CreateInt(warningTime.AsInt(15) * 20)));
}

//migrates level spawn fields into spawn data map, maps to vanilla WorldSpawnDataFix
public class WorldSpawnDataFix : SimpleRemainderFix
{
    public WorldSpawnDataFix(Schema outputSchema) : base(outputSchema, "WorldSpawnDataFix", References.Level) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
    {
        var x = tag.Get("SpawnX").AsInt(0);
        var y = tag.Get("SpawnY").AsInt(0);
        var z = tag.Get("SpawnZ").AsInt(0);
        var angle = tag.Get("SpawnAngle").AsFloat(0f);
        var spawn = tag.EmptyMap()
            .Set("dimension", tag.CreateString("minecraft:overworld"))
            .Set("pos", tag.CreateList(new[] { tag.CreateInt(x), tag.CreateInt(y), tag.CreateInt(z) }))
            .Set("yaw", tag.CreateFloat(angle))
            .Set("pitch", tag.CreateFloat(0f));
        return tag.Remove("SpawnX").Remove("SpawnY").Remove("SpawnZ").Remove("SpawnAngle").Set("spawn", spawn);
    }
}
