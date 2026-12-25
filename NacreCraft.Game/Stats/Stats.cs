using NacreCraft.Game.Bootstrap;
using NacreCraft.Registry;
using Block = NacreCraft.Registry.Block;
using EntityType = NacreCraft.Registry.EntityType<object>;
using Item = NacreCraft.Registry.Item;

namespace NacreCraft.Game.Stats;

//Stats built-in statistic types and custom statistic ids, maps to vanilla net.minecraft.stats.Stats
//The registry-backed families (mined/crafted/used/...) are registered into BuiltInRegistries.STAT_TYPE before the freeze;
//custom ids are the values already registered by ContentBootstrap into BuiltInRegistries.CUSTOM_STAT
public static class Stats
{
    private static bool _bootstrapped;

    //CustomStats every custom stat id, keyed by the vanilla path; the values are the exact registered Identifier instances,
    //which matters because the registry's reverse id lookup is reference-based
    public static readonly IReadOnlyDictionary<string, Identifier> CustomStats = BuildCustomStats();

    public static readonly StatType<Block> BlockMined = StatType.Register<Block>("mined", block => BuiltInRegistries.BLOCK.GetId(block));
    public static readonly StatType<Item> ItemCrafted = StatType.Register<Item>("crafted", item => BuiltInRegistries.ITEM.GetId(item));
    public static readonly StatType<Item> ItemUsed = StatType.Register<Item>("used", item => BuiltInRegistries.ITEM.GetId(item));
    public static readonly StatType<Item> ItemBroken = StatType.Register<Item>("broken", item => BuiltInRegistries.ITEM.GetId(item));
    public static readonly StatType<Item> ItemPickedUp = StatType.Register<Item>("picked_up", item => BuiltInRegistries.ITEM.GetId(item));
    public static readonly StatType<Item> ItemDropped = StatType.Register<Item>("dropped", item => BuiltInRegistries.ITEM.GetId(item));
    public static readonly StatType<EntityType> EntityKilled = StatType.Register<EntityType>("killed", type => BuiltInRegistries.ENTITY_TYPE.GetId(type));
    public static readonly StatType<EntityType> EntityKilledBy = StatType.Register<EntityType>("killed_by", type => BuiltInRegistries.ENTITY_TYPE.GetId(type));
    public static readonly StatType<Identifier> Custom = StatType.Register<Identifier>("custom", id => BuiltInRegistries.CUSTOM_STAT.GetId(id));

    public static readonly Identifier LeaveGame = CustomStat("leave_game");
    public static readonly Identifier PlayTime = CustomStat("play_time");
    public static readonly Identifier TotalWorldTime = CustomStat("total_world_time");
    public static readonly Identifier TimeSinceDeath = CustomStat("time_since_death");
    public static readonly Identifier TimeSinceRest = CustomStat("time_since_rest");
    public static readonly Identifier Deaths = CustomStat("deaths");
    public static readonly Identifier MobKills = CustomStat("mob_kills");
    public static readonly Identifier PlayerKills = CustomStat("player_kills");
    public static readonly Identifier AnimalsBred = CustomStat("animals_bred");
    public static readonly Identifier FishCaught = CustomStat("fish_caught");
    public static readonly Identifier TalkedToVillager = CustomStat("talked_to_villager");
    public static readonly Identifier TradedWithVillager = CustomStat("traded_with_villager");
    public static readonly Identifier FillCauldron = CustomStat("fill_cauldron");
    public static readonly Identifier UseCauldron = CustomStat("use_cauldron");
    public static readonly Identifier CleanArmor = CustomStat("clean_armor");
    public static readonly Identifier CleanBanner = CustomStat("clean_banner");
    public static readonly Identifier CleanShulkerBox = CustomStat("clean_shulker_box");
    public static readonly Identifier RaidTrigger = CustomStat("raid_trigger");
    public static readonly Identifier RaidWin = CustomStat("raid_win");
    public static readonly Identifier Jump = CustomStat("jump");
    public static readonly Identifier Drop = CustomStat("drop");
    public static readonly Identifier DamageDealt = CustomStat("damage_dealt");
    public static readonly Identifier DamageTaken = CustomStat("damage_taken");
    public static readonly Identifier WalkOneCm = CustomStat("walk_one_cm");
    public static readonly Identifier SprintOneCm = CustomStat("sprint_one_cm");
    public static readonly Identifier CrouchOneCm = CustomStat("crouch_one_cm");
    public static readonly Identifier SwimOneCm = CustomStat("swim_one_cm");
    public static readonly Identifier FallOneCm = CustomStat("fall_one_cm");
    public static readonly Identifier FlyOneCm = CustomStat("fly_one_cm");
    public static readonly Identifier OpenChest = CustomStat("open_chest");
    public static readonly Identifier OpenBarrel = CustomStat("open_barrel");
    public static readonly Identifier OpenEnderChest = CustomStat("open_enderchest");
    public static readonly Identifier TriggerTrappedChest = CustomStat("trigger_trapped_chest");
    public static readonly Identifier InteractWithBrewingStand = CustomStat("interact_with_brewingstand");
    public static readonly Identifier BellRing = CustomStat("bell_ring");
    public static readonly Identifier EnchantItem = CustomStat("enchant_item");

    public static void Bootstrap() => _ = BlockMined;

    private static IReadOnlyDictionary<string, Identifier> BuildCustomStats()
    {
        var result = new Dictionary<string, Identifier>(ContentTables.CustomStatNames.Length);
        foreach (var name in ContentTables.CustomStatNames)
        {
            var id = Identifier.WithDefaultNamespace(name);
            //Use the registered instance when ContentBootstrap already ran; the fallback keeps detached tests working
            result[name] = BuiltInRegistries.CUSTOM_STAT.GetValue(id) is Identifier registered ? registered : id;
        }
        return result;
    }

    //CustomStat looks up a custom stat id by path, creating a namespaced id when the table does not know it
    public static Identifier CustomStat(string name)
        => CustomStats.TryGetValue(name, out var id) ? id : Identifier.WithDefaultNamespace(name);

    //Resolve rebuilds a stat from the saved type id and value id, used by ServerStatsCounter.Load
    public static Stat? Resolve(string typeId, string valueId)
    {
        var type = Identifier.Parse(typeId);
        var id = Identifier.Parse(valueId);
        return type.Path switch
        {
            "mined" => ResolveBlock(BlockMined, id),
            "crafted" => ResolveItem(ItemCrafted, id),
            "used" => ResolveItem(ItemUsed, id),
            "broken" => ResolveItem(ItemBroken, id),
            "picked_up" => ResolveItem(ItemPickedUp, id),
            "dropped" => ResolveItem(ItemDropped, id),
            "killed" => ResolveEntity(EntityKilled, id),
            "killed_by" => ResolveEntity(EntityKilledBy, id),
            "custom" => Custom.Get(id),
            _ => null,
        };
    }

    private static Stat? ResolveBlock(StatType<Block> type, Identifier id)
        => BuiltInRegistries.BLOCK.GetValue(id) is { } block ? type.Get(block) : null;

    private static Stat? ResolveItem(StatType<Item> type, Identifier id)
        => BuiltInRegistries.ITEM.GetValue(id) is { } item ? type.Get(item) : null;

    private static Stat? ResolveEntity(StatType<EntityType> type, Identifier id)
        => BuiltInRegistries.ENTITY_TYPE.GetValue(id) is { } entityType ? type.Get(entityType) : null;

    //ValueKey the registry path of a stat value, used as the save half of a stat key
    public static string ValueKey(object value) => value switch
    {
        Identifier id => id.ToString(),
        Block block => block.Id.ToString(),
        Item item => item.Id.ToString(),
        EntityType entityType => entityType.Id.ToString(),
        _ => value.ToString() ?? string.Empty,
    };
}
