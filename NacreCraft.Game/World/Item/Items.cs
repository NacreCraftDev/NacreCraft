using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Food;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items.Equipment;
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

    //SaddleItem saddle item, stacks to one and carries the saddle equippable component, maps to vanilla Items.SADDLE
    private sealed class SaddleItem : Item
    {
        private readonly string _name;
        private DataComponentMap? _components;

        public SaddleItem(string name) => _name = name;

        public override Identifier Id => Identifier.WithDefaultNamespace(_name);
        public override int GetDefaultMaxStackSize() => 1;
        public override DataComponentMap Components
            => _components ??= DataComponentMap.Builder()
                .Set<object>(DataComponents.EQUIPPABLE, Equippable.Saddle())
                .Build();
    }

    //RemainderItem item that leaves another item behind when used; a lava bucket burning out into an empty bucket goes through it
    private sealed class RemainderItem(string name, Func<Item> remainder) : Item
    {
        public override Identifier Id => Identifier.WithDefaultNamespace(name);
        public override Item? CraftingRemainder => remainder();
    }

    //AIR air item, the ITEM registry default with id 0
    public static readonly Item AIR = new AirItem();

    //STONE stone block item with id 1, places a stone block
    public static readonly Item STONE = new BlockItem("stone", Blocks.STONE);

    //GRASS_BLOCK grass block item with id 54
    public static readonly Item GRASS_BLOCK = new BlockItem("grass_block", Blocks.GRASS_BLOCK);

    //DIRT dirt item with id 55
    public static readonly Item DIRT = new BlockItem("dirt", Blocks.DIRT);

    //REDSTONE_TORCH redstone torch item, clicking a side places the wall torch variant
    public static readonly Item REDSTONE_TORCH = new StandingAndWallBlockItem("redstone_torch",
        Blocks.REDSTONE_TORCH, Blocks.REDSTONE_WALL_TORCH);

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

    //Mob buckets carrying fish, tadpoles, axolotls and sulfur cubes
    public static readonly Item PUFFERFISH_BUCKET = new MobBucketItem("pufferfish_bucket",
        EntityTypes.PUFFERFISH, Fluids.Water, SoundEvents.BucketEmptyFish, Foods.Pufferfish);
    public static readonly Item SALMON_BUCKET = new MobBucketItem("salmon_bucket",
        EntityTypes.SALMON, Fluids.Water, SoundEvents.BucketEmptyFish, Foods.Salmon);
    public static readonly Item COD_BUCKET = new MobBucketItem("cod_bucket",
        EntityTypes.COD, Fluids.Water, SoundEvents.BucketEmptyFish, Foods.Cod);
    public static readonly Item TROPICAL_FISH_BUCKET = new MobBucketItem("tropical_fish_bucket",
        EntityTypes.TROPICAL_FISH, Fluids.Water, SoundEvents.BucketEmptyFish, Foods.TropicalFish);
    public static readonly Item AXOLOTL_BUCKET = new MobBucketItem("axolotl_bucket",
        EntityTypes.AXOLOTL, Fluids.Water, SoundEvents.BucketEmptyAxolotl);
    public static readonly Item SULFUR_CUBE_BUCKET = new MobBucketItem("sulfur_cube_bucket",
        EntityTypes.SULFUR_CUBE, Fluids.Empty, SoundEvents.BucketEmptySulfurCube);
    public static readonly Item TADPOLE_BUCKET = new MobBucketItem("tadpole_bucket",
        EntityTypes.TADPOLE, Fluids.Water, SoundEvents.BucketEmptyTadpole);

    //Projectile items: the dispenser spawns and shoots them via ProjectileItem, player throwing will use the same path
    public static readonly Item ARROW = new ArrowItem("arrow");

    public static readonly Item SNOWBALL = new SnowballItem("snowball");

    public static readonly Item EGG = new EggItem("egg");

    public static readonly Item ENDER_PEARL = new EnderpearlItem("ender_pearl");

    public static readonly Item FIRE_CHARGE = new FireChargeItem("fire_charge");

    //WIND_CHARGE wind charge, thrown as a WindCharge projectile and also fired by dispensers
    public static readonly Item WIND_CHARGE = new WindChargeItem("wind_charge");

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
        ["pufferfish_bucket"] = PUFFERFISH_BUCKET,
        ["salmon_bucket"] = SALMON_BUCKET,
        ["cod_bucket"] = COD_BUCKET,
        ["tropical_fish_bucket"] = TROPICAL_FISH_BUCKET,
        ["axolotl_bucket"] = AXOLOTL_BUCKET,
        ["sulfur_cube_bucket"] = SULFUR_CUBE_BUCKET,
        ["tadpole_bucket"] = TADPOLE_BUCKET,
        ["arrow"] = ARROW,
        ["snowball"] = SNOWBALL,
        ["egg"] = EGG,
        ["ender_pearl"] = ENDER_PEARL,
        ["fire_charge"] = FIRE_CHARGE,
        ["wind_charge"] = WIND_CHARGE,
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


    //_specializedRegistrationsAdded guards the lazy bind generation; Bootstrap runs once after Blocks and before EntityTypes freeze
    private static bool _specializedRegistrationsAdded;

    //EnsureSpecializedRegistrations connects every specialized behavior item class to its vanilla item id
    //Block items are resolved from the live block registry so wall variants and item-name/block-name splits use the real block instances
    private static void EnsureSpecializedRegistrations()
    {
        if (_specializedRegistrationsAdded) return;
        _specializedRegistrationsAdded = true;
        var map = Implemented;

        //Custom-named block items whose item id differs from the placed block id, maps to createBlockItemWithCustomItemName
        AddBlockItem(map, "string", "tripwire", static (name, block) => new BlockItem(name, block));
        AddBlockItem(map, "wheat_seeds", "wheat", static (name, block) => new BlockItem(name, block));
        AddBlockItem(map, "cocoa_beans", "cocoa", static (name, block) => new BlockItem(name, block));
        AddBlockItem(map, "pumpkin_seeds", "pumpkin_stem", static (name, block) => new BlockItem(name, block));
        AddBlockItem(map, "melon_seeds", "melon_stem", static (name, block) => new BlockItem(name, block));
        AddBlockItem(map, "carrot", "carrots", static (name, block) => new BlockItem(name, block));
        AddBlockItem(map, "potato", "potatoes", static (name, block) => new BlockItem(name, block));
        AddBlockItem(map, "torchflower_seeds", "torchflower_crop", static (name, block) => new BlockItem(name, block));
        AddBlockItem(map, "pitcher_pod", "pitcher_crop", static (name, block) => new BlockItem(name, block));
        AddBlockItem(map, "beetroot_seeds", "beetroots", static (name, block) => new BlockItem(name, block));
        AddBlockItem(map, "sweet_berries", "sweet_berry_bush", static (name, block) => new BlockItem(name, block));
        AddBlockItem(map, "glow_berries", "cave_vines", static (name, block) => new BlockItem(name, block));

        //Standing and wall block items (torches, coral fans, skulls)
        AddWallBlockItem(map, "torch", "torch", "wall_torch",
            static (name, standing, wall) => new StandingAndWallBlockItem(name, standing, wall));
        AddWallBlockItem(map, "soul_torch", "soul_torch", "soul_wall_torch",
            static (name, standing, wall) => new StandingAndWallBlockItem(name, standing, wall));
        AddWallBlockItem(map, "copper_torch", "copper_torch", "copper_wall_torch",
            static (name, standing, wall) => new StandingAndWallBlockItem(name, standing, wall));
        foreach (var color in new[] { "tube", "brain", "bubble", "fire", "horn" })
        {
            AddWallBlockItem(map, color + "_coral_fan", color + "_coral_fan", color + "_coral_wall_fan",
                static (name, standing, wall) => new StandingAndWallBlockItem(name, standing, wall));
            AddWallBlockItem(map, "dead_" + color + "_coral_fan", "dead_" + color + "_coral_fan",
                "dead_" + color + "_coral_wall_fan",
                static (name, standing, wall) => new StandingAndWallBlockItem(name, standing, wall));
        }
        AddWallBlockItem(map, "skeleton_skull", "skeleton_skull", "skeleton_wall_skull",
            static (name, standing, wall) => new StandingAndWallBlockItem(name, standing, wall));
        AddWallBlockItem(map, "wither_skeleton_skull", "wither_skeleton_skull", "wither_skeleton_wall_skull",
            static (name, standing, wall) => new StandingAndWallBlockItem(name, standing, wall));
        AddWallBlockItem(map, "zombie_head", "zombie_head", "zombie_wall_head",
            static (name, standing, wall) => new StandingAndWallBlockItem(name, standing, wall));
        AddWallBlockItem(map, "creeper_head", "creeper_head", "creeper_wall_head",
            static (name, standing, wall) => new StandingAndWallBlockItem(name, standing, wall));
        AddWallBlockItem(map, "dragon_head", "dragon_head", "dragon_wall_head",
            static (name, standing, wall) => new StandingAndWallBlockItem(name, standing, wall));
        AddWallBlockItem(map, "piglin_head", "piglin_head", "piglin_wall_head",
            static (name, standing, wall) => new StandingAndWallBlockItem(name, standing, wall));
        AddWallBlockItem(map, "player_head", "player_head", "player_wall_head",
            static (name, standing, wall) => new PlayerHeadItem(name, standing, wall));

        //Wooden and bamboo signs and hanging signs
        foreach (var wood in new[] { "oak", "spruce", "birch", "jungle", "acacia", "cherry", "dark_oak",
                     "pale_oak", "mangrove", "bamboo", "crimson", "warped" })
        {
            AddWallBlockItem(map, wood + "_sign", wood + "_sign", wood + "_wall_sign",
                static (name, standing, wall) => new SignItem(name, standing, wall));
            AddWallBlockItem(map, wood + "_hanging_sign", wood + "_hanging_sign", wood + "_wall_hanging_sign",
                static (name, standing, wall) => new HangingSignItem(name, standing, wall));
        }

        //Double-height block items: tall plants and doors
        foreach (var name in new[] { "small_dripleaf", "sunflower", "lilac", "rose_bush", "peony",
                     "tall_grass", "large_fern", "iron_door", "oak_door", "spruce_door", "birch_door",
                     "jungle_door", "acacia_door", "cherry_door", "dark_oak_door", "pale_oak_door",
                     "mangrove_door", "bamboo_door", "crimson_door", "warped_door", "copper_door",
                     "exposed_copper_door", "weathered_copper_door", "oxidized_copper_door",
                     "waxed_copper_door", "waxed_exposed_copper_door", "waxed_weathered_copper_door",
                     "waxed_oxidized_copper_door" })
            AddBlockItem(map, name, name, static (itemName, block) => new DoubleHighBlockItem(itemName, block));

        AddBlockItem(map, "scaffolding", "scaffolding",
            static (name, block) => new ScaffoldingBlockItem(name, block));
        AddBlockItem(map, "lily_pad", "lily_pad",
            static (name, block) => new PlaceOnWaterBlockItem(name, block));
        AddBlockItem(map, "frogspawn", "frogspawn",
            static (name, block) => new PlaceOnWaterBlockItem(name, block));

        //Game master blocks
        foreach (var name in new[] { "command_block", "repeating_command_block", "chain_command_block",
                     "structure_block", "jigsaw", "test_block", "test_instance_block" })
            AddBlockItem(map, name, name, static (itemName, block) => new GameMasterBlockItem(itemName, block));

        //Dyed beds, banners and dyes
        foreach (var color in DyeColor.Values)
        {
            var bed = color.Name + "_bed";
            AddBlockItem(map, bed, bed, static (name, block) => new BedItem(name, block));
            AddWallBlockItem(map, color.Name + "_banner", color.Name + "_banner", color.Name + "_wall_banner",
                static (name, standing, wall) => new BannerItem(name, standing, wall));
            map[color.Name + "_dye"] = new DyeItem(color.Name + "_dye", color);
        }

        //Tool families: axes, hoes and shovels for every tool material
        AddToolFamily(map, "wooden", ToolMaterial.Wood);
        AddToolFamily(map, "copper", ToolMaterial.Copper);
        AddToolFamily(map, "stone", ToolMaterial.Stone);
        AddToolFamily(map, "golden", ToolMaterial.Gold);
        AddToolFamily(map, "iron", ToolMaterial.Iron);
        AddToolFamily(map, "diamond", ToolMaterial.Diamond);
        AddToolFamily(map, "netherite", ToolMaterial.Netherite);

        //Projectile, throwable and weapon items
        map["bow"] = new BowItem("bow");
        map["crossbow"] = new CrossbowItem("crossbow");
        map["trident"] = new TridentItem("trident");
        map["spectral_arrow"] = new SpectralArrowItem("spectral_arrow");
        map["tipped_arrow"] = new TippedArrowItem("tipped_arrow");
        map["experience_bottle"] = new ExperienceBottleItem("experience_bottle");
        map["firework_rocket"] = new FireworkRocketItem("firework_rocket");
        map["splash_potion"] = new SplashPotionItem("splash_potion");
        map["lingering_potion"] = new LingeringPotionItem("lingering_potion");
        map["blue_egg"] = new EggItem("blue_egg");
        map["brown_egg"] = new EggItem("brown_egg");

        //Compasses, maps and simple-use items
        map["compass"] = new CompassItem("compass");
        map["recovery_compass"] = new CompassItem("recovery_compass");
        map["map"] = new EmptyMapItem("map");
        map["filled_map"] = new MapItem("filled_map");
        map["glass_bottle"] = new BottleItem("glass_bottle");
        map["potion"] = new PotionItem("potion");
        map["ender_eye"] = new EnderEyeItem("ender_eye");
        map["fishing_rod"] = new FishingRodItem("fishing_rod");
        map["carrot_on_a_stick"] = new FoodOnAStickItem("carrot_on_a_stick", EntityTypes.PIG, 7, 25);
        map["warped_fungus_on_a_stick"] = new FoodOnAStickItem("warped_fungus_on_a_stick", EntityTypes.STRIDER, 1, 100);
        map["saddle"] = new SaddleItem("saddle");
        map["ink_sac"] = new InkSacItem("ink_sac");
        map["glow_ink_sac"] = new GlowInkSacItem("glow_ink_sac");

        //Utility and special items
        map["bone_meal"] = new BoneMealItem("bone_meal");
        map["brush"] = new BrushItem("brush");
        map["honeycomb"] = new HoneycombItem("honeycomb");
        map["debug_stick"] = new DebugStickItem("debug_stick");
        map["goat_horn"] = new InstrumentItem("goat_horn");
        map["disc_fragment_5"] = new DiscFragmentItem("disc_fragment_5");
        map["end_crystal"] = new EndCrystalItem("end_crystal");
        map["mace"] = new MaceItem("mace");

        //Spawn eggs for entities that already have a real EntityTypes factory
        AddSpawnEgg(map, "chicken", EntityTypes.CHICKEN);
        AddSpawnEgg(map, "cow", EntityTypes.COW);
        AddSpawnEgg(map, "pig", EntityTypes.PIG);
        AddSpawnEgg(map, "sheep", EntityTypes.SHEEP);
        AddSpawnEgg(map, "bat", EntityTypes.BAT);
        AddSpawnEgg(map, "polar_bear", EntityTypes.POLAR_BEAR);
        AddSpawnEgg(map, "squid", EntityTypes.SQUID);
        AddSpawnEgg(map, "glow_squid", EntityTypes.GLOW_SQUID);
        AddSpawnEgg(map, "spider", EntityTypes.SPIDER);
        AddSpawnEgg(map, "cave_spider", EntityTypes.CAVE_SPIDER);
        AddSpawnEgg(map, "endermite", EntityTypes.ENDERMITE);
        AddSpawnEgg(map, "silverfish", EntityTypes.SILVERFISH);
        AddSpawnEgg(map, "zombie", EntityTypes.ZOMBIE);
        AddSpawnEgg(map, "husk", EntityTypes.HUSK);
        AddSpawnEgg(map, "drowned", EntityTypes.DROWNED);
        AddSpawnEgg(map, "villager", EntityTypes.VILLAGER);
        AddSpawnEgg(map, "wandering_trader", EntityTypes.WANDERING_TRADER);
        AddSpawnEgg(map, "trader_llama", EntityTypes.TRADER_LLAMA);
        AddSpawnEgg(map, "zombie_villager", EntityTypes.ZOMBIE_VILLAGER);
        AddSpawnEgg(map, "zombified_piglin", EntityTypes.ZOMBIFIED_PIGLIN);
        AddSpawnEgg(map, "creeper", EntityTypes.CREEPER);
        AddSpawnEgg(map, "skeleton", EntityTypes.SKELETON);
        AddSpawnEgg(map, "stray", EntityTypes.STRAY);
        AddSpawnEgg(map, "bogged", EntityTypes.BOGGED);
        AddSpawnEgg(map, "parched", EntityTypes.PARCHED);
        AddSpawnEgg(map, "wither_skeleton", EntityTypes.WITHER_SKELETON);
        AddSpawnEgg(map, "mooshroom", EntityTypes.MOOSHROOM);
        AddSpawnEgg(map, "blaze", EntityTypes.BLAZE);
        AddSpawnEgg(map, "evoker", EntityTypes.EVOKER);
        AddSpawnEgg(map, "pillager", EntityTypes.PILLAGER);
        AddSpawnEgg(map, "vindicator", EntityTypes.VINDICATOR);
        AddSpawnEgg(map, "elder_guardian", EntityTypes.ELDER_GUARDIAN);
        AddSpawnEgg(map, "guardian", EntityTypes.GUARDIAN);
        AddSpawnEgg(map, "enderman", EntityTypes.ENDERMAN);
        AddSpawnEgg(map, "ghast", EntityTypes.GHAST);
        AddSpawnEgg(map, "phantom", EntityTypes.PHANTOM);
        AddSpawnEgg(map, "ravager", EntityTypes.RAVAGER);
        AddSpawnEgg(map, "shulker", EntityTypes.SHULKER);
        AddSpawnEgg(map, "strider", EntityTypes.STRIDER);
        AddSpawnEgg(map, "vex", EntityTypes.VEX);
        AddSpawnEgg(map, "witch", EntityTypes.WITCH);
        AddSpawnEgg(map, "zoglin", EntityTypes.ZOGLIN);
        AddSpawnEgg(map, "axolotl", EntityTypes.AXOLOTL);
        AddSpawnEgg(map, "breeze", EntityTypes.BREEZE);
        AddSpawnEgg(map, "cod", EntityTypes.COD);
        AddSpawnEgg(map, "frog", EntityTypes.FROG);
        AddSpawnEgg(map, "magma_cube", EntityTypes.MAGMA_CUBE);
        AddSpawnEgg(map, "pufferfish", EntityTypes.PUFFERFISH);
        AddSpawnEgg(map, "salmon", EntityTypes.SALMON);
        AddSpawnEgg(map, "slime", EntityTypes.SLIME);
        AddSpawnEgg(map, "sulfur_cube", EntityTypes.SULFUR_CUBE);
        AddSpawnEgg(map, "tadpole", EntityTypes.TADPOLE);
        AddSpawnEgg(map, "tropical_fish", EntityTypes.TROPICAL_FISH);

        //Boats and rafts for every wood type
        map["oak_boat"] = new BoatItem("oak_boat", EntityTypes.OAK_BOAT);
        map["oak_chest_boat"] = new BoatItem("oak_chest_boat", EntityTypes.OAK_CHEST_BOAT);
        map["spruce_boat"] = new BoatItem("spruce_boat", EntityTypes.SPRUCE_BOAT);
        map["spruce_chest_boat"] = new BoatItem("spruce_chest_boat", EntityTypes.SPRUCE_CHEST_BOAT);
        map["birch_boat"] = new BoatItem("birch_boat", EntityTypes.BIRCH_BOAT);
        map["birch_chest_boat"] = new BoatItem("birch_chest_boat", EntityTypes.BIRCH_CHEST_BOAT);
        map["jungle_boat"] = new BoatItem("jungle_boat", EntityTypes.JUNGLE_BOAT);
        map["jungle_chest_boat"] = new BoatItem("jungle_chest_boat", EntityTypes.JUNGLE_CHEST_BOAT);
        map["acacia_boat"] = new BoatItem("acacia_boat", EntityTypes.ACACIA_BOAT);
        map["acacia_chest_boat"] = new BoatItem("acacia_chest_boat", EntityTypes.ACACIA_CHEST_BOAT);
        map["cherry_boat"] = new BoatItem("cherry_boat", EntityTypes.CHERRY_BOAT);
        map["cherry_chest_boat"] = new BoatItem("cherry_chest_boat", EntityTypes.CHERRY_CHEST_BOAT);
        map["dark_oak_boat"] = new BoatItem("dark_oak_boat", EntityTypes.DARK_OAK_BOAT);
        map["dark_oak_chest_boat"] = new BoatItem("dark_oak_chest_boat", EntityTypes.DARK_OAK_CHEST_BOAT);
        map["pale_oak_boat"] = new BoatItem("pale_oak_boat", EntityTypes.PALE_OAK_BOAT);
        map["pale_oak_chest_boat"] = new BoatItem("pale_oak_chest_boat", EntityTypes.PALE_OAK_CHEST_BOAT);
        map["mangrove_boat"] = new BoatItem("mangrove_boat", EntityTypes.MANGROVE_BOAT);
        map["mangrove_chest_boat"] = new BoatItem("mangrove_chest_boat", EntityTypes.MANGROVE_CHEST_BOAT);
        map["bamboo_raft"] = new BoatItem("bamboo_raft", EntityTypes.BAMBOO_RAFT);
        map["bamboo_chest_raft"] = new BoatItem("bamboo_chest_raft", EntityTypes.BAMBOO_CHEST_RAFT);

        //Minecarts, frames, armor stands and paintings
        map["minecart"] = new MinecartItem("minecart", EntityTypes.MINECART);
        map["chest_minecart"] = new MinecartItem("chest_minecart", EntityTypes.CHEST_MINECART);
        map["furnace_minecart"] = new MinecartItem("furnace_minecart", EntityTypes.FURNACE_MINECART);
        map["tnt_minecart"] = new MinecartItem("tnt_minecart", EntityTypes.TNT_MINECART);
        map["hopper_minecart"] = new MinecartItem("hopper_minecart", EntityTypes.HOPPER_MINECART);
        map["command_block_minecart"] = new MinecartItem("command_block_minecart", EntityTypes.COMMAND_BLOCK_MINECART);
        map["armor_stand"] = new ArmorStandItem("armor_stand", EntityTypes.ARMOR_STAND);
        map["item_frame"] = new ItemFrameItem("item_frame", EntityTypes.ITEM_FRAME);
        map["glow_item_frame"] = new ItemFrameItem("glow_item_frame", EntityTypes.GLOW_ITEM_FRAME);
        map["painting"] = new HangingEntityItem("painting", EntityTypes.PAINTING);

        //Smithing templates
        map["netherite_upgrade_smithing_template"] =
            SmithingTemplateItem.CreateNetheriteUpgradeTemplate("netherite_upgrade_smithing_template");
        foreach (var name in new[] { "sentry", "dune", "coast", "wild", "ward", "eye", "vex", "tide", "snout",
                     "rib", "spire", "wayfinder", "shaper", "silence", "raiser", "host", "flow", "bolt" })
        {
            var id = name + "_armor_trim_smithing_template";
            map[id] = SmithingTemplateItem.CreateArmorTrimTemplate(id);
        }
    }

    //AddToolFamily creates the axe, hoe and shovel entries for one tool tier
    private static void AddToolFamily(Dictionary<string, Item> map, string tier, ToolMaterial material)
    {
        map[tier + "_axe"] = new AxeItem(tier + "_axe", material);
        map[tier + "_hoe"] = new HoeItem(tier + "_hoe", material);
        map[tier + "_shovel"] = new ShovelItem(tier + "_shovel", material);
    }

    //AddSpawnEgg creates a spawn egg backed by one of the real EntityTypes factories
    private static void AddSpawnEgg(Dictionary<string, Item> map, string entityPath, EntityType<object> type)
        => map[entityPath + "_spawn_egg"] = new SpawnEggItem(entityPath + "_spawn_egg", type);

    //RequireBlock resolves a block by registry path and fails loudly when a wiring name is wrong
    private static Block RequireBlock(string path)
    {
        var id = Identifier.WithDefaultNamespace(path);
        if (!BuiltInRegistries.BLOCK.ContainsKey(id))
            throw new InvalidOperationException($"Block {path} is not registered");
        return BuiltInRegistries.BLOCK.GetValue(id)
               ?? throw new InvalidOperationException($"Block {path} is not registered");
    }

    //AddBlockItem constructs a block item with a matching registered block instance
    private static void AddBlockItem(Dictionary<string, Item> map, string itemName, string blockName,
        Func<string, Block, Item> factory)
        => map[itemName] = factory(itemName, RequireBlock(blockName));

    //AddWallBlockItem constructs a block item binding both standing and wall block variants
    private static void AddWallBlockItem(Dictionary<string, Item> map, string itemName,
        string standingBlockName, string wallBlockName, Func<string, Block, Block, Item> factory)
        => map[itemName] = factory(itemName, RequireBlock(standingBlockName), RequireBlock(wallBlockName));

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
        //Block items need registered block instances; Blocks.Bootstrap is idempotent and normally already ran
        if (!BuiltInRegistries.BLOCK.ContainsKey(Identifier.WithDefaultNamespace("air")))
            Blocks.Bootstrap();
        EnsureSpecializedRegistrations();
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
        //ItemStack reads components from the registry holder; subclasses overriding Components must have them bound here
        //Items that do not declare their own enchantability receive the vanilla material-based value through ENCHANTABLE
        var components = item.Components;
        if (components.Get<object>(DataComponents.ENCHANTABLE) is null
            && DefaultEnchantability(item.Id.Path) is { } enchantability)
            components = new DataComponentMapBuilder()
                .AddAll(components)
                .Set<object>(DataComponents.ENCHANTABLE, new NacreCraft.Game.World.Items.Enchanting.Enchantable(enchantability))
                .Build();
        item.BuiltInRegistryHolder.BindComponents(components);
        if (item is BlockItem blockItem)
        {
            ByBlock[blockItem.PlacedBlock] = item;
            if (blockItem.WallBlock is { } wallBlock) ByBlock[wallBlock] = item;
        }
    }

    //DefaultEnchantability vanilla enchantability for tool, armor and special enchantable items, null when not enchantable
    private static int? DefaultEnchantability(string name)
    {
        if (name is "book" or "bow" or "crossbow" or "trident" or "fishing_rod" or "shield" or "shears"
            or "flint_and_steel" or "brush" or "carrot_on_a_stick" or "warped_fungus_on_a_stick" or "elytra"
            or "compass" or "recovery_compass") return 1;
        if (name == "mace") return 15;
        if (name == "turtle_helmet") return 9;
        if (name == "wolf_armor") return 10;
        var armor = name.EndsWith("_helmet", StringComparison.Ordinal)
                    || name.EndsWith("_chestplate", StringComparison.Ordinal)
                    || name.EndsWith("_leggings", StringComparison.Ordinal)
                    || name.EndsWith("_boots", StringComparison.Ordinal)
                    || name.EndsWith("_body_armor", StringComparison.Ordinal);
        var tool = name.EndsWith("_axe", StringComparison.Ordinal)
                   || name.EndsWith("_hoe", StringComparison.Ordinal)
                   || name.EndsWith("_shovel", StringComparison.Ordinal)
                   || name.EndsWith("_pickaxe", StringComparison.Ordinal)
                   || name.EndsWith("_sword", StringComparison.Ordinal)
                   || name.EndsWith("_spear", StringComparison.Ordinal);
        if (!armor && !tool) return null;
        if (name.StartsWith("leather_", StringComparison.Ordinal)) return 15;
        if (name.StartsWith("chainmail_", StringComparison.Ordinal)) return 12;
        if (name.StartsWith("wooden_", StringComparison.Ordinal)) return 15;
        if (name.StartsWith("stone_", StringComparison.Ordinal)) return 5;
        if (name.StartsWith("copper_", StringComparison.Ordinal)) return armor ? 8 : 13;
        if (name.StartsWith("iron_", StringComparison.Ordinal)) return armor ? 9 : 14;
        if (name.StartsWith("golden_", StringComparison.Ordinal)) return armor ? 25 : 22;
        if (name.StartsWith("diamond_", StringComparison.Ordinal)) return 10;
        if (name.StartsWith("netherite_", StringComparison.Ordinal)) return 15;
        return null;
    }
}
