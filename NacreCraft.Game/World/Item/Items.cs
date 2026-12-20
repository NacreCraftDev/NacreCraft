using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items;

//Items built-in item constants, maps to vanilla net.minecraft.world.item.Items
//Registered into the BuiltInRegistries.ITEM registry
//Filled item by item in the vanilla registration order from VanillaItems.Order, so the ITEM registry ids equal the vanilla ids
//The client resolves ItemStack indices from its local vanilla ITEM table, a shifted index shows the wrong item
public static class Items
{
    //BasicItem plain item with only a registry name
    private sealed class BasicItem : Item
    {
        private readonly string _name;
        public BasicItem(string name) => _name = name;
        public override Identifier Id => Identifier.WithDefaultNamespace(_name);
    }

    //RemainderItem item that leaves another item behind when used; a lava bucket burning out into an empty bucket goes through it
    private sealed class RemainderItem(string name, Func<Item> remainder) : Item
    {
        public override Identifier Id => Identifier.WithDefaultNamespace(name);
        public override Item? CraftingRemainder => remainder();
    }

    //AIR air item, the ITEM registry default with id 0
    public static readonly Item AIR = new BasicItem("air");

    //STONE stone block item with id 1, places a stone block
    public static readonly Item STONE = new BlockItem("stone", Blocks.STONE);

    //GRASS_BLOCK grass block item with id 54
    public static readonly Item GRASS_BLOCK = new BlockItem("grass_block", Blocks.GRASS_BLOCK);

    //DIRT dirt item with id 55
    public static readonly Item DIRT = new BlockItem("dirt", Blocks.DIRT);

    //REDSTONE_TORCH redstone torch item, clicking a side places the wall torch variant
    public static readonly Item REDSTONE_TORCH = new BlockItem("redstone_torch", Blocks.REDSTONE_TORCH)
    {
        WallBlock = Blocks.REDSTONE_WALL_TORCH,
    };

    //REPEATER redstone repeater item
    public static readonly Item REPEATER = new BlockItem("repeater", Blocks.REPEATER);

    //COMPARATOR redstone comparator item
    public static readonly Item COMPARATOR = new BlockItem("comparator", Blocks.COMPARATOR);

    //REDSTONE redstone dust item, vanilla registers the redstone wire block with it, placing it drops redstone wire
    public static readonly Item REDSTONE = new BlockItem("redstone", Blocks.REDSTONE_WIRE);

    //OBSERVER observer item
    public static readonly Item OBSERVER = new BlockItem("observer", Blocks.OBSERVER);

    //BUCKET empty bucket, picks up a fluid from a BucketPickup block
    public static readonly Item BUCKET = new BucketItem("bucket", Fluids.Empty);

    //WATER_BUCKET water bucket, places water or fills from waterlogged blocks and water sources
    public static readonly Item WATER_BUCKET = new BucketItem("water_bucket", Fluids.Water);

    //LAVA_BUCKET lava bucket, leaves an empty bucket when burned as fuel or emptied
    public static readonly Item LAVA_BUCKET = new BucketItem("lava_bucket", Fluids.Lava);

    //POWDER_SNOW_BUCKET powder snow bucket, places powder snow or fills from a powder snow cauldron and powder snow blocks
    public static readonly Item POWDER_SNOW_BUCKET =
        new SolidBucketItem("powder_snow_bucket", Blocks.GetBlock("powder_snow"));

    //Projectile items: the dispenser spawns and shoots them via ProjectileItem, player throwing will use the same path
    public static readonly Item ARROW = new ArrowItem("arrow");

    public static readonly Item SNOWBALL = new SnowballItem("snowball");

    public static readonly Item EGG = new EggItem("egg");

    public static readonly Item ENDER_PEARL = new EnderPearlItem("ender_pearl");

    public static readonly Item FIRE_CHARGE = new FireChargeItem("fire_charge");

    //FLINT_AND_STEEL flint and steel, using it on a block lights a fire outside the clicked face, behavior lives in IUseOnBlockItem
    public static readonly Item FLINT_AND_STEEL = new FlintAndSteelItem("flint_and_steel");

    //OMINOUS_BOTTLE ominous bottle, drinking it grants bad omen
    public static readonly Item OMINOUS_BOTTLE = new OminousBottleItem("ominous_bottle");

    //SHIELD shield, right click holds the blocking use action
    public static readonly Item SHIELD = new ShieldItem("shield");

    //Behavior items wired in the interaction and inventory batch
    public static readonly Item SHEARS = new ShearsItem("shears");
    public static readonly Item NAME_TAG = new NameTagItem("name_tag");
    public static readonly Item LEAD = new LeadItem("lead");
    public static readonly Item BUNDLE = new BundleItem("bundle");
    public static readonly Item WHITE_BUNDLE = new BundleItem("white_bundle");
    public static readonly Item ORANGE_BUNDLE = new BundleItem("orange_bundle");
    public static readonly Item MAGENTA_BUNDLE = new BundleItem("magenta_bundle");
    public static readonly Item LIGHT_BLUE_BUNDLE = new BundleItem("light_blue_bundle");
    public static readonly Item YELLOW_BUNDLE = new BundleItem("yellow_bundle");
    public static readonly Item LIME_BUNDLE = new BundleItem("lime_bundle");
    public static readonly Item PINK_BUNDLE = new BundleItem("pink_bundle");
    public static readonly Item GRAY_BUNDLE = new BundleItem("gray_bundle");
    public static readonly Item LIGHT_GRAY_BUNDLE = new BundleItem("light_gray_bundle");
    public static readonly Item CYAN_BUNDLE = new BundleItem("cyan_bundle");
    public static readonly Item PURPLE_BUNDLE = new BundleItem("purple_bundle");
    public static readonly Item BLUE_BUNDLE = new BundleItem("blue_bundle");
    public static readonly Item BROWN_BUNDLE = new BundleItem("brown_bundle");
    public static readonly Item GREEN_BUNDLE = new BundleItem("green_bundle");
    public static readonly Item RED_BUNDLE = new BundleItem("red_bundle");
    public static readonly Item BLACK_BUNDLE = new BundleItem("black_bundle");
    public static readonly Item WRITABLE_BOOK = new WritableBookItem("writable_book");
    public static readonly Item WRITTEN_BOOK = new WrittenBookItem("written_book");
    public static readonly Item KNOWLEDGE_BOOK = new KnowledgeBookItem("knowledge_book");
    public static readonly Item SPYGLASS = new SpyglassItem("spyglass");

    //Implemented items with actual behavior wired up, everything not listed becomes a placeholder from the vanilla registry name
    //Must be declared after the concrete item fields, static fields initialize in textual order
    private static readonly Dictionary<string, Item> Implemented = new(StringComparer.Ordinal)
    {
        ["air"] = AIR,
        ["stone"] = STONE,
        ["grass_block"] = GRASS_BLOCK,
        ["dirt"] = DIRT,
        ["redstone_torch"] = REDSTONE_TORCH,
        ["repeater"] = REPEATER,
        ["comparator"] = COMPARATOR,
        ["redstone"] = REDSTONE,
        ["observer"] = OBSERVER,
        ["bucket"] = BUCKET,
        ["water_bucket"] = WATER_BUCKET,
        ["lava_bucket"] = LAVA_BUCKET,
        ["powder_snow_bucket"] = POWDER_SNOW_BUCKET,
        ["arrow"] = ARROW,
        ["snowball"] = SNOWBALL,
        ["egg"] = EGG,
        ["ender_pearl"] = ENDER_PEARL,
        ["fire_charge"] = FIRE_CHARGE,
        ["flint_and_steel"] = FLINT_AND_STEEL,
        ["ominous_bottle"] = OMINOUS_BOTTLE,
        ["shield"] = SHIELD,
        ["shears"] = SHEARS,
        ["name_tag"] = NAME_TAG,
        ["lead"] = LEAD,
        ["bundle"] = BUNDLE,
        ["white_bundle"] = WHITE_BUNDLE,
        ["orange_bundle"] = ORANGE_BUNDLE,
        ["magenta_bundle"] = MAGENTA_BUNDLE,
        ["light_blue_bundle"] = LIGHT_BLUE_BUNDLE,
        ["yellow_bundle"] = YELLOW_BUNDLE,
        ["lime_bundle"] = LIME_BUNDLE,
        ["pink_bundle"] = PINK_BUNDLE,
        ["gray_bundle"] = GRAY_BUNDLE,
        ["light_gray_bundle"] = LIGHT_GRAY_BUNDLE,
        ["cyan_bundle"] = CYAN_BUNDLE,
        ["purple_bundle"] = PURPLE_BUNDLE,
        ["blue_bundle"] = BLUE_BUNDLE,
        ["brown_bundle"] = BROWN_BUNDLE,
        ["green_bundle"] = GREEN_BUNDLE,
        ["red_bundle"] = RED_BUNDLE,
        ["black_bundle"] = BLACK_BUNDLE,
        ["writable_book"] = WRITABLE_BOOK,
        ["written_book"] = WRITTEN_BOOK,
        ["knowledge_book"] = KNOWLEDGE_BOOK,
        ["spyglass"] = SPYGLASS,
    };

    //ByBlock reverse lookup from block to item, maps to vanilla Item.BY_BLOCK
    //Used to find the default drop when a block is broken, populated when block items are registered
    private static readonly Dictionary<Block, Item> ByBlock = new();

    //ItemForBlock returns the item for a block, null when there is none
    public static Item? ItemForBlock(Block block) => ByBlock.GetValueOrDefault(block);

    //Bootstrap populates the ITEM registry in vanilla registration order
    //Called by GameBootstrap before BootStrap freezes the registries
    //Ids must align one-to-one with the client's local vanilla ITEM table, otherwise ItemStack indices shift and show the wrong item
    public static void Bootstrap()
    {
        foreach (var name in VanillaItems.Order)
            Register(Implemented.TryGetValue(name, out var item) ? item : CreateDefault(name));
    }

    //CreateDefault for items without wired behavior: build a block item when a registered block with the same name exists, otherwise a plain placeholder
    //Block items are a prerequisite for placement, the server places PlacedBlock and the client resolves the same item id from its local table
    private static Item CreateDefault(string name)
    {
        var id = Identifier.WithDefaultNamespace(name);
        //BLOCK is a DefaultedRegistry, unknown ids fall back to air, so existence must be checked first
        if (!BuiltInRegistries.BLOCK.ContainsKey(id)) return new BasicItem(name);
        var block = BuiltInRegistries.BLOCK.GetValue(id);
        return block is null ? new BasicItem(name) : new BlockItem(name, block);
    }

    //Register registers an item into the ITEM registry, block items also populate the block reverse lookup
    private static void Register(Item item)
    {
        Registry<Item>.Register(BuiltInRegistries.ITEM, item.Id, item);
        if (item is BlockItem blockItem) ByBlock[blockItem.PlacedBlock] = item;
    }
}
