using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items;

//ItemTags item tag keys, maps to the repair tags of vanilla net.minecraft.tags.ItemTags
//Only the tags the armor materials reference are declared here; more are added as their consumers land
public static class ItemTags
{
    //Create builds a default-namespace item tag key
    private static TagKey<Item> Create(string path)
        => TagKey<Item>.Create(Registries.ITEM, Identifier.WithDefaultNamespace(path));

    public static readonly TagKey<Item> RepairsLeatherArmor = Create("repairs_leather_armor");
    public static readonly TagKey<Item> RepairsCopperArmor = Create("repairs_copper_armor");
    public static readonly TagKey<Item> RepairsChainArmor = Create("repairs_chain_armor");
    public static readonly TagKey<Item> RepairsIronArmor = Create("repairs_iron_armor");
    public static readonly TagKey<Item> RepairsGoldArmor = Create("repairs_gold_armor");
    public static readonly TagKey<Item> RepairsDiamondArmor = Create("repairs_diamond_armor");
    public static readonly TagKey<Item> RepairsTurtleHelmet = Create("repairs_turtle_helmet");
    public static readonly TagKey<Item> RepairsNetheriteArmor = Create("repairs_netherite_armor");
    public static readonly TagKey<Item> RepairsWolfArmor = Create("repairs_wolf_armor");

    //Swords swords used for sweep attacks when a fully charged swing lands, maps to vanilla SWORDS
    public static readonly TagKey<Item> Swords = Create("swords");

    //BreaksDecoratedPots tools that shatter decorated pots into their sherds when mining them, maps to vanilla BREAKS_DECORATED_POTS
    public static readonly TagKey<Item> BreaksDecoratedPots = Create("breaks_decorated_pots");

    //PigFood items a pig follows and breeds with, maps to vanilla PIG_FOOD
    public static readonly TagKey<Item> PigFood = Create("pig_food");

    //CowFood items a cow follows and breeds with, maps to vanilla COW_FOOD
    public static readonly TagKey<Item> CowFood = Create("cow_food");

    //ChickenFood items a chicken follows and breeds with, maps to vanilla CHICKEN_FOOD
    public static readonly TagKey<Item> ChickenFood = Create("chicken_food");

    //SheepFood items a sheep follows and breeds with, maps to vanilla SHEEP_FOOD
    public static readonly TagKey<Item> SheepFood = Create("sheep_food");

    //Saddles items usable as a saddle, maps to vanilla SADDLES
    public static readonly TagKey<Item> Saddles = Create("saddles");

    //StriderTemptItems items that tempt a strider, maps to vanilla STRIDER_TEMPT_ITEMS
    public static readonly TagKey<Item> StriderTemptItems = Create("strider_tempt_items");

    //StriderFood items a strider follows and breeds with, maps to vanilla STRIDER_FOOD
    public static readonly TagKey<Item> StriderFood = Create("strider_food");

    //LlamaFood items a llama/trader llama can eat and breed with, maps to vanilla LLAMA_FOOD
    public static readonly TagKey<Item> LlamaFood = Create("llama_food");

    //LlamaTemptItems items that tempt a llama, maps to vanilla LLAMA_TEMPT_ITEMS
    public static readonly TagKey<Item> LlamaTemptItems = Create("llama_tempt_items");

    //CauldronCanRemoveDye dyed items a water cauldron cleans, maps to vanilla CAULDRON_CAN_REMOVE_DYE
    public static readonly TagKey<Item> CauldronCanRemoveDye = Create("cauldron_can_remove_dye");

    //SulfurCubeSwallowable items a sulfur cube can swallow as its held block, maps to vanilla SULFUR_CUBE_SWALLOWABLE
    public static readonly TagKey<Item> SulfurCubeSwallowable = Create("sulfur_cube_swallowable");

    //MapInvisibilityEquipment equipment that removes the wearer's map icon, maps to vanilla MAP_INVISIBILITY_EQUIPMENT
    public static readonly TagKey<Item> MapInvisibilityEquipment = Create("map_invisibility_equipment");

    //SulfurCubeFood items a baby sulfur cube follows and ages up with, maps to vanilla SULFUR_CUBE_FOOD
    public static readonly TagKey<Item> SulfurCubeFood = Create("sulfur_cube_food");

    //AxolotlFood items an axolotl follows and breeds with, maps to vanilla AXOLOTL_FOOD
    public static readonly TagKey<Item> AxolotlFood = Create("axolotl_food");

    //FrogFood items a tadpole ages up with and a frog follows and breeds with, maps to vanilla FROG_FOOD
    public static readonly TagKey<Item> FrogFood = Create("frog_food");

    //BeaconPaymentItems items accepted by the beacon payment slot, maps to vanilla BEACON_PAYMENT_ITEMS
    public static readonly TagKey<Item> BeaconPaymentItems = Create("beacon_payment_items");
}
