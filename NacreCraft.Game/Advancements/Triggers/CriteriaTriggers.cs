using NacreCraft.Registry;
using RegistryCriterionTrigger = NacreCraft.Registry.CriterionTrigger<object>;

namespace NacreCraft.Game.Advancements.Triggers;

//CriteriaTriggers built-in advancement trigger instances, maps to vanilla net.minecraft.advancements.triggers.CriteriaTriggers
//The first batch covers the item/block/combat/trade/location triggers needed by the early advancement set
public static class CriteriaTriggers
{
    private static bool _bootstrapped;

    public static readonly ImpossibleTrigger Impossible = Register("impossible", new ImpossibleTrigger("impossible"));
    public static readonly KilledTrigger PlayerKilledEntity = Register("player_killed_entity", new KilledTrigger("player_killed_entity"));
    public static readonly KilledTrigger EntityKilledPlayer = Register("entity_killed_player", new KilledTrigger("entity_killed_player"));
    public static readonly EnterBlockTrigger EnterBlock = Register("enter_block", new EnterBlockTrigger("enter_block"));
    public static readonly InventoryChangeTrigger InventoryChanged = Register("inventory_changed", new InventoryChangeTrigger("inventory_changed"));
    public static readonly PlayerTrigger Location = Register("location", new PlayerTrigger("location"));
    public static readonly PlayerTrigger Tick = Register("tick", new PlayerTrigger("tick"));
    public static readonly PlayerTrigger SleptInBed = Register("slept_in_bed", new PlayerTrigger("slept_in_bed"));
    public static readonly TradeTrigger Trade = Register("villager_trade", new TradeTrigger("villager_trade"));
    public static readonly CuredZombieVillagerTrigger CuredZombieVillager = Register("cured_zombie_villager", new CuredZombieVillagerTrigger("cured_zombie_villager"));
    public static readonly ChangeDimensionTrigger ChangedDimension = Register("changed_dimension", new ChangeDimensionTrigger("changed_dimension"));
    public static readonly ItemUsedOnLocationTrigger PlacedBlock = Register("placed_block", new ItemUsedOnLocationTrigger("placed_block"));
    public static readonly ItemUsedOnLocationTrigger ItemUsedOnBlock = Register("item_used_on_block", new ItemUsedOnLocationTrigger("item_used_on_block"));
    public static readonly ItemUsedOnLocationTrigger DefaultBlockUse = Register("default_block_use", new ItemUsedOnLocationTrigger("default_block_use"));
    public static readonly ItemUsedOnLocationTrigger AnyBlockUse = Register("any_block_use", new ItemUsedOnLocationTrigger("any_block_use"));
    public static readonly ConsumeItemTrigger ConsumeItem = Register("consume_item", new ConsumeItemTrigger("consume_item"));
    public static readonly UsingItemTrigger UsingItem = Register("using_item", new UsingItemTrigger("using_item"));
    public static readonly DistanceTrigger NetherTravel = Register("nether_travel", new DistanceTrigger("nether_travel"));
    public static readonly DistanceTrigger FallFromHeight = Register("fall_from_height", new DistanceTrigger("fall_from_height"));
    public static readonly PlayerTrigger RaidOmen = Register("raid_omen", new PlayerTrigger("raid_omen"));
    public static readonly PlayerTrigger RaidWin = Register("raid_win", new PlayerTrigger("raid_win"));
    public static readonly RecipeCraftedTrigger RecipeCrafted = Register("recipe_crafted", new RecipeCraftedTrigger("recipe_crafted"));
    public static readonly RecipeUnlockedTrigger RecipeUnlocked = Register("recipe_unlocked", new RecipeUnlockedTrigger("recipe_unlocked"));
    public static readonly ConstructBeaconTrigger ConstructBeacon = Register("construct_beacon", new ConstructBeaconTrigger("construct_beacon"));
    public static readonly FilledBucketTrigger FilledBucket = Register("filled_bucket", new FilledBucketTrigger("filled_bucket"));

    public static void Bootstrap() => _ = Impossible;

    private static T Register<T>(string name, T trigger) where T : CriterionTrigger
    {
        Registry<RegistryCriterionTrigger>.Register(BuiltInRegistries.TRIGGER_TYPES, trigger.Id, trigger);
        return trigger;
    }
}
