using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Game.World.References;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//VanillaItemTagsProvider generates the vanilla item tag set, maps to net.minecraft.data.tags.VanillaItemTagsProvider
public sealed class VanillaItemTagsProvider : TagsProvider<Item>
{
    public VanillaItemTagsProvider(PackOutput output, HolderLookupProvider lookupProvider)
        : base(output, Registries.ITEM, lookupProvider)
    {
    }

    private sealed class ItemIdAppender(TagAppender<Item> original) : BlockItemTagAppender<Item>(original)
    {
        protected override ResourceKey<Item> ConvertElement(BlockItemId item) => item.Item;
    }

    protected override BlockItemTagAppender<Item> Tag(TagKey<Item> tag) => new ItemIdAppender(base.Tag(tag));

    protected override void AddTags(HolderLookupProvider registries)
    {
        new VanillaBlockItemTagsProvider(tagId => BlockItemTagsProvider.WrapForItems(Tag(tagId.Item))).Execute();
        Tag(CreateTag("banners")).AddAll(BlockItemIds.Banner);
        Tag(CreateTag("boats")).Add(ItemIds.OakBoat, ItemIds.SpruceBoat, ItemIds.BirchBoat, ItemIds.JungleBoat, ItemIds.AcaciaBoat, ItemIds.DarkOakBoat, ItemIds.PaleOakBoat, ItemIds.MangroveBoat, ItemIds.BambooRaft, ItemIds.CherryBoat).AddTag( CreateTag("chest_boats"));
        Tag(CreateTag("bundles")).Add(ItemIds.Bundle).AddAll(ItemIds.DyedBundle);
        Tag(CreateTag("chest_boats")).Add(ItemIds.OakChestBoat, ItemIds.SpruceChestBoat, ItemIds.BirchChestBoat, ItemIds.JungleChestBoat, ItemIds.AcaciaChestBoat, ItemIds.DarkOakChestBoat, ItemIds.PaleOakChestBoat, ItemIds.MangroveChestBoat, ItemIds.BambooChestRaft, ItemIds.CherryChestBoat);
        Tag(CreateTag("eggs")).Add(ItemIds.Egg, ItemIds.BlueEgg, ItemIds.BrownEgg);
        Tag(CreateTag("fishes")).Add(ItemIds.Cod, ItemIds.CookedCod, ItemIds.Salmon, ItemIds.CookedSalmon, ItemIds.Pufferfish, ItemIds.TropicalFish);
        Tag(CreateTag("creeper_drop_music_discs")).Add(ItemIds.MusicDisc13, ItemIds.MusicDiscCat, ItemIds.MusicDiscBlocks, ItemIds.MusicDiscChirp, ItemIds.MusicDiscFar, ItemIds.MusicDiscMall, ItemIds.MusicDiscMellohi, ItemIds.MusicDiscStal, ItemIds.MusicDiscStrad, ItemIds.MusicDiscWard, ItemIds.MusicDisc11, ItemIds.MusicDiscWait);
        Tag(CreateTag("coals")).Add(ItemIds.Coal, ItemIds.Charcoal);
        Tag(CreateTag("arrows")).Add(ItemIds.Arrow, ItemIds.TippedArrow, ItemIds.SpectralArrow);
        Tag(CreateTag("lectern_books")).Add(ItemIds.WrittenBook, ItemIds.WritableBook);
        Tag(CreateTag("beacon_payment_items")).Add(ItemIds.NetheriteIngot, ItemIds.Emerald, ItemIds.Diamond, ItemIds.GoldIngot, ItemIds.IronIngot);
        Tag(CreateTag("piglin_repellents")).Add(BlockItemIds.SoulTorch).Add(BlockItemIds.SoulLantern).Add(BlockItemIds.SoulCampfire);
        Tag(CreateTag("piglin_loved")).AddTag(CreateTag("gold_ores")).Add(BlockItemIds.GoldBlock, BlockItemIds.GildedBlackstone, BlockItemIds.LightWeightedPressurePlate).Add( ItemIds.GoldIngot).Add(BlockItemIds.Bell).Add(ItemIds.Clock, ItemIds.GoldenCarrot, ItemIds.GlisteringMelonSlice, ItemIds.GoldenApple, ItemIds.EnchantedGoldenApple, ItemIds.GoldenHelmet, ItemIds.GoldenChestplate, ItemIds.GoldenLeggings, ItemIds.GoldenBoots, ItemIds.GoldenHorseArmor, ItemIds.GoldenNautilusArmor, ItemIds.GoldenSword, ItemIds.GoldenSpear, ItemIds.GoldenPickaxe, ItemIds.GoldenShovel, ItemIds.GoldenAxe, ItemIds.GoldenHoe, ItemIds.RawGold).Add(BlockItemIds.RawGoldBlock, BlockItemIds.GoldenDandelion);
        Tag(CreateTag("ignored_by_piglin_babies")).Add(ItemIds.Leather);
        Tag(CreateTag("piglin_food")).Add(ItemIds.Porkchop, ItemIds.CookedPorkchop);
        Tag(CreateTag("piglin_safe_armor")).Add(ItemIds.GoldenHelmet, ItemIds.GoldenChestplate, ItemIds.GoldenLeggings, ItemIds.GoldenBoots);
        Tag(CreateTag("fox_food")).Add(BlockItemIds.SweetBerryCrop, BlockItemIds.GlowBerryCrop);
        Tag(CreateTag("duplicates_allays")).Add(ItemIds.AmethystShard);
        Tag(CreateTag("brewing_fuel")).Add(ItemIds.BlazePowder);
        Tag(CreateTag("non_flammable_wood")).Add(BlockItemIds.WarpedStem, BlockItemIds.StrippedWarpedStem, BlockItemIds.WarpedHyphae, BlockItemIds.StrippedWarpedHyphae, BlockItemIds.CrimsonStem, BlockItemIds.StrippedCrimsonStem, BlockItemIds.CrimsonHyphae, BlockItemIds.StrippedCrimsonHyphae, BlockItemIds.CrimsonPlanks, BlockItemIds.WarpedPlanks, BlockItemIds.CrimsonSlab, BlockItemIds.WarpedSlab, BlockItemIds.CrimsonPressurePlate, BlockItemIds.WarpedPressurePlate, BlockItemIds.CrimsonFence, BlockItemIds.WarpedFence, BlockItemIds.CrimsonTrapdoor, BlockItemIds.WarpedTrapdoor, BlockItemIds.CrimsonFenceGate, BlockItemIds.WarpedFenceGate, BlockItemIds.CrimsonStairs, BlockItemIds.WarpedStairs, BlockItemIds.CrimsonButton, BlockItemIds.WarpedButton, BlockItemIds.CrimsonDoor, BlockItemIds.WarpedDoor, BlockItemIds.CrimsonSign, BlockItemIds.WarpedSign, BlockItemIds.WarpedHangingSign, BlockItemIds.CrimsonHangingSign, BlockItemIds.WarpedShelf, BlockItemIds.CrimsonShelf);
        Tag(CreateTag("wooden_tool_materials")).AddTag(CreateTag("planks"));
        Tag(CreateTag("stone_tool_materials")).Add(BlockItemIds.Cobblestone, BlockItemIds.Blackstone, BlockItemIds.CobbledDeepslate);
        Tag(CreateTag("copper_tool_materials")).Add(ItemIds.CopperIngot);
        Tag(CreateTag("iron_tool_materials")).Add(ItemIds.IronIngot);
        Tag(CreateTag("gold_tool_materials")).Add(ItemIds.GoldIngot);
        Tag(CreateTag("diamond_tool_materials")).Add(ItemIds.Diamond);
        Tag(CreateTag("netherite_tool_materials")).Add(ItemIds.NetheriteIngot);
        Tag(CreateTag("repairs_leather_armor")).Add(ItemIds.Leather);
        Tag(CreateTag("repairs_copper_armor")).Add(ItemIds.CopperIngot);
        Tag(CreateTag("repairs_chain_armor")).Add(ItemIds.IronIngot);
        Tag(CreateTag("repairs_iron_armor")).Add(ItemIds.IronIngot);
        Tag(CreateTag("repairs_gold_armor")).Add(ItemIds.GoldIngot);
        Tag(CreateTag("repairs_diamond_armor")).Add(ItemIds.Diamond);
        Tag(CreateTag("repairs_netherite_armor")).Add(ItemIds.NetheriteIngot);
        Tag(CreateTag("repairs_turtle_helmet")).Add(ItemIds.TurtleScute);
        Tag(CreateTag("repairs_wolf_armor")).Add(ItemIds.ArmadilloScute);
        Tag(CreateTag("stone_crafting_materials")).Add(BlockItemIds.Cobblestone, BlockItemIds.Blackstone, BlockItemIds.CobbledDeepslate);
        Tag(CreateTag("freeze_immune_wearables")).Add(ItemIds.LeatherBoots, ItemIds.LeatherLeggings, ItemIds.LeatherChestplate, ItemIds.LeatherHelmet, ItemIds.LeatherHorseArmor);
        Tag(CreateTag("axolotl_food")).Add(ItemIds.TropicalFishBucket);
        Tag(CreateTag("cluster_max_harvestables")).Add(ItemIds.DiamondPickaxe, ItemIds.GoldenPickaxe, ItemIds.IronPickaxe, ItemIds.NetheritePickaxe, ItemIds.StonePickaxe, ItemIds.WoodenPickaxe, ItemIds.CopperPickaxe);
        Tag(CreateTag("compasses")).Add(ItemIds.Compass).Add( ItemIds.RecoveryCompass);
        Tag(CreateTag("creeper_igniters")).Add(ItemIds.FlintAndSteel).Add( ItemIds.FireCharge);
        Tag(CreateTag("swords")).Add(ItemIds.DiamondSword).Add( ItemIds.StoneSword).Add( ItemIds.GoldenSword).Add( ItemIds.NetheriteSword).Add( ItemIds.WoodenSword).Add( ItemIds.IronSword).Add( ItemIds.CopperSword);
        Tag(CreateTag("axes")).Add(ItemIds.DiamondAxe).Add( ItemIds.StoneAxe).Add( ItemIds.GoldenAxe).Add( ItemIds.NetheriteAxe).Add( ItemIds.WoodenAxe).Add( ItemIds.IronAxe).Add( ItemIds.CopperAxe);
        Tag(CreateTag("pickaxes")).Add(ItemIds.DiamondPickaxe).Add( ItemIds.StonePickaxe).Add( ItemIds.GoldenPickaxe).Add( ItemIds.NetheritePickaxe).Add( ItemIds.WoodenPickaxe).Add( ItemIds.IronPickaxe).Add( ItemIds.CopperPickaxe);
        Tag(CreateTag("shovels")).Add(ItemIds.DiamondShovel).Add( ItemIds.StoneShovel).Add( ItemIds.GoldenShovel).Add( ItemIds.NetheriteShovel).Add( ItemIds.WoodenShovel).Add( ItemIds.IronShovel).Add( ItemIds.CopperShovel);
        Tag(CreateTag("hoes")).Add(ItemIds.DiamondHoe).Add( ItemIds.StoneHoe).Add( ItemIds.GoldenHoe).Add( ItemIds.NetheriteHoe).Add( ItemIds.WoodenHoe).Add( ItemIds.IronHoe).Add( ItemIds.CopperHoe);
        Tag(CreateTag("spears")).Add(ItemIds.DiamondSpear, ItemIds.StoneSpear, ItemIds.GoldenSpear, ItemIds.NetheriteSpear, ItemIds.WoodenSpear, ItemIds.IronSpear, ItemIds.CopperSpear);
        Tag(CreateTag("breaks_decorated_pots")).AddTag(CreateTag("swords")).AddTag( CreateTag("axes")).AddTag( CreateTag("pickaxes")).AddTag( CreateTag("shovels")).AddTag( CreateTag("hoes")).Add( ItemIds.Trident).Add( ItemIds.Mace);
        Tag(CreateTag("skeleton_preferred_weapons")).Add(ItemIds.Bow);
        Tag(CreateTag("drowned_preferred_weapons")).Add(ItemIds.Trident);
        Tag(CreateTag("piglin_preferred_weapons")).Add(ItemIds.Crossbow, ItemIds.GoldenSpear);
        Tag(CreateTag("pillager_preferred_weapons")).Add(ItemIds.Crossbow);
        Tag(CreateTag("wither_skeleton_disliked_weapons")).Add(ItemIds.Bow).Add( ItemIds.Crossbow);
        Tag(CreateTag("decorated_pot_sherds")).Add(ItemIds.AnglerPotterySherd, ItemIds.ArcherPotterySherd, ItemIds.ArmsUpPotterySherd, ItemIds.BladePotterySherd, ItemIds.BrewerPotterySherd, ItemIds.BurnPotterySherd, ItemIds.DangerPotterySherd, ItemIds.ExplorerPotterySherd, ItemIds.FriendPotterySherd, ItemIds.HeartPotterySherd, ItemIds.HeartbreakPotterySherd, ItemIds.HowlPotterySherd, ItemIds.MinerPotterySherd, ItemIds.MournerPotterySherd, ItemIds.PlentyPotterySherd, ItemIds.PrizePotterySherd, ItemIds.SheafPotterySherd, ItemIds.ShelterPotterySherd, ItemIds.SkullPotterySherd, ItemIds.SnortPotterySherd, ItemIds.FlowPotterySherd, ItemIds.GusterPotterySherd, ItemIds.ScrapePotterySherd);
        Tag(CreateTag("decorated_pot_ingredients")).Add(ItemIds.Brick).AddTag( CreateTag("decorated_pot_sherds"));
        Tag(CreateTag("foot_armor")).Add(ItemIds.LeatherBoots, ItemIds.CopperBoots, ItemIds.ChainmailBoots, ItemIds.GoldenBoots, ItemIds.IronBoots, ItemIds.DiamondBoots, ItemIds.NetheriteBoots);
        Tag(CreateTag("leg_armor")).Add(ItemIds.LeatherLeggings, ItemIds.CopperLeggings, ItemIds.ChainmailLeggings, ItemIds.GoldenLeggings, ItemIds.IronLeggings, ItemIds.DiamondLeggings, ItemIds.NetheriteLeggings);
        Tag(CreateTag("chest_armor")).Add(ItemIds.LeatherChestplate, ItemIds.CopperChestplate, ItemIds.ChainmailChestplate, ItemIds.GoldenChestplate, ItemIds.IronChestplate, ItemIds.DiamondChestplate, ItemIds.NetheriteChestplate);
        Tag(CreateTag("head_armor")).Add(ItemIds.LeatherHelmet, ItemIds.CopperHelmet, ItemIds.ChainmailHelmet, ItemIds.GoldenHelmet, ItemIds.IronHelmet, ItemIds.DiamondHelmet, ItemIds.NetheriteHelmet, ItemIds.TurtleHelmet);
        Tag(CreateTag("skulls")).Add(BlockItemIds.PlayerHead, BlockItemIds.CreeperHead, BlockItemIds.ZombieHead, BlockItemIds.SkeletonSkull, BlockItemIds.WitherSkeletonSkull, BlockItemIds.DragonHead, BlockItemIds.PiglinHead);
        Tag(CreateTag("trimmable_armor")).AddTag(CreateTag("foot_armor")).AddTag( CreateTag("leg_armor")).AddTag( CreateTag("chest_armor")).AddTag( CreateTag("head_armor"));
        Tag(CreateTag("trim_materials")).Add(ItemIds.AmethystShard, ItemIds.CopperIngot, ItemIds.Diamond, ItemIds.Emerald, ItemIds.GoldIngot, ItemIds.IronIngot, ItemIds.LapisLazuli, ItemIds.NetheriteIngot, ItemIds.Quartz).Add(BlockItemIds.RedstoneDust).Add( ItemIds.ResinBrick);
        Tag(CreateTag("bookshelf_books")).Add(ItemIds.Book, ItemIds.WrittenBook, ItemIds.EnchantedBook, ItemIds.WritableBook, ItemIds.KnowledgeBook);
        Tag(CreateTag("note_block_top_instruments")).Add(BlockItemIds.ZombieHead, BlockItemIds.SkeletonSkull, BlockItemIds.CreeperHead, BlockItemIds.DragonHead, BlockItemIds.WitherSkeletonSkull, BlockItemIds.PiglinHead, BlockItemIds.PlayerHead);
        Tag(CreateTag("sniffer_food")).Add(BlockItemIds.TorchflowerCrop);
        Tag(CreateTag("villager_plantable_seeds")).Add(BlockItemIds.WheatCrop, BlockItemIds.PotatoCrop, BlockItemIds.CarrotCrop, BlockItemIds.BeetrootCrop, BlockItemIds.TorchflowerCrop, BlockItemIds.PitcherCrop);
        Tag(CreateTag("villager_picks_up")).AddTag(CreateTag("villager_plantable_seeds")).Add(ItemIds.Bread, ItemIds.Wheat, ItemIds.Beetroot);
        Tag(CreateTag("book_cloning_target")).Add(ItemIds.WritableBook);
        Tag(CreateTag("foot_armor_enchantable")).AddTag(CreateTag("foot_armor"));
        Tag(CreateTag("leg_armor_enchantable")).AddTag(CreateTag("leg_armor"));
        Tag(CreateTag("chest_armor_enchantable")).AddTag(CreateTag("chest_armor"));
        Tag(CreateTag("head_armor_enchantable")).AddTag(CreateTag("head_armor"));
        Tag(CreateTag("armor_enchantable")).AddTag(CreateTag("foot_armor_enchantable")).AddTag( CreateTag("leg_armor_enchantable")).AddTag( CreateTag("chest_armor_enchantable")).AddTag( CreateTag("head_armor_enchantable"));
        Tag(CreateTag("sweeping_enchantable")).AddTag(CreateTag("swords"));
        Tag(CreateTag("melee_weapon_enchantable")).AddTag(CreateTag("swords")).AddTag( CreateTag("spears"));
        Tag(CreateTag("fire_aspect_enchantable")).AddTag(CreateTag("melee_weapon_enchantable")).Add( ItemIds.Mace);
        Tag(CreateTag("sharp_weapon_enchantable")).AddTag(CreateTag("melee_weapon_enchantable")).AddTag( CreateTag("axes"));
        Tag(CreateTag("weapon_enchantable")).AddTag(CreateTag("sharp_weapon_enchantable")).Add( ItemIds.Mace);
        Tag(CreateTag("mace_enchantable")).Add(ItemIds.Mace);
        Tag(CreateTag("mining_enchantable")).AddTag(CreateTag("axes")).AddTag( CreateTag("pickaxes")).AddTag( CreateTag("shovels")).AddTag( CreateTag("hoes")).Add( ItemIds.Shears);
        Tag(CreateTag("mining_loot_enchantable")).AddTag(CreateTag("axes")).AddTag( CreateTag("pickaxes")).AddTag( CreateTag("shovels")).AddTag( CreateTag("hoes"));
        Tag(CreateTag("fishing_enchantable")).Add(ItemIds.FishingRod);
        Tag(CreateTag("trident_enchantable")).Add(ItemIds.Trident);
        Tag(CreateTag("lunge_enchantable")).AddTag(CreateTag("spears"));
        Tag(CreateTag("durability_enchantable")).AddTag(CreateTag("foot_armor")).AddTag( CreateTag("leg_armor")).AddTag( CreateTag("chest_armor")).AddTag( CreateTag("head_armor")).Add( ItemIds.Elytra).Add( ItemIds.Shield).AddTag( CreateTag("swords")).AddTag( CreateTag("axes")).AddTag( CreateTag("pickaxes")).AddTag( CreateTag("shovels")).AddTag( CreateTag("hoes")).Add( ItemIds.Bow).Add( ItemIds.Crossbow).Add( ItemIds.Trident).Add( ItemIds.FlintAndSteel).Add( ItemIds.Shears).Add( ItemIds.Brush).Add( ItemIds.FishingRod).Add(ItemIds.CarrotOnAStick, ItemIds.WarpedFungusOnAStick).Add( ItemIds.Mace).AddTag( CreateTag("spears"));
        Tag(CreateTag("bow_enchantable")).Add(ItemIds.Bow);
        Tag(CreateTag("equippable_enchantable")).AddTag(CreateTag("foot_armor")).AddTag( CreateTag("leg_armor")).AddTag( CreateTag("chest_armor")).AddTag( CreateTag("head_armor")).Add( ItemIds.Elytra).AddTag( CreateTag("skulls")).Add(BlockItemIds.CarvedPumpkin);
        Tag(CreateTag("crossbow_enchantable")).Add(ItemIds.Crossbow);
        Tag(CreateTag("vanishing_enchantable")).AddTag(CreateTag("durability_enchantable")).Add( ItemIds.Compass).Add(BlockItemIds.CarvedPumpkin).AddTag( CreateTag("skulls"));
        Tag(CreateTag("dyes")).AddAll(ItemIds.Dye);
        Tag(CreateTag("cauldron_can_remove_dye")).Add(ItemIds.LeatherHelmet, ItemIds.LeatherChestplate, ItemIds.LeatherLeggings, ItemIds.LeatherBoots, ItemIds.LeatherHorseArmor, ItemIds.WolfArmor);
        Tag(CreateTag("furnace_minecart_fuel")).Add(ItemIds.Coal, ItemIds.Charcoal);
        Tag(CreateTag("meat")).Add(ItemIds.Beef, ItemIds.Chicken, ItemIds.CookedBeef, ItemIds.CookedChicken, ItemIds.CookedMutton, ItemIds.CookedPorkchop, ItemIds.CookedRabbit, ItemIds.Mutton, ItemIds.Porkchop, ItemIds.Rabbit, ItemIds.RottenFlesh);
        Tag(CreateTag("wolf_food")).AddTag(CreateTag("meat")).Add(ItemIds.Cod, ItemIds.CookedCod, ItemIds.Salmon, ItemIds.CookedSalmon, ItemIds.TropicalFish, ItemIds.Pufferfish, ItemIds.RabbitStew);
        Tag(CreateTag("ocelot_food")).Add(ItemIds.Cod, ItemIds.Salmon);
        Tag(CreateTag("cat_food")).Add(ItemIds.Cod, ItemIds.Salmon);
        Tag(CreateTag("horse_food")).Add(ItemIds.Wheat, ItemIds.Sugar).Add(BlockItemIds.HayBlock).Add( ItemIds.Apple).Add(BlockItemIds.CarrotCrop).Add(ItemIds.GoldenCarrot, ItemIds.GoldenApple, ItemIds.EnchantedGoldenApple);
        Tag(CreateTag("zombie_horse_food")).Add(BlockItemIds.RedMushroom);
        Tag(CreateTag("horse_tempt_items")).Add(ItemIds.GoldenCarrot, ItemIds.GoldenApple, ItemIds.EnchantedGoldenApple);
        Tag(CreateTag("harnesses")).AddAll(ItemIds.Harness);
        Tag(CreateTag("happy_ghast_food")).Add(ItemIds.Snowball);
        Tag(CreateTag("happy_ghast_tempt_items")).AddTag(CreateTag("happy_ghast_food")).AddTag( CreateTag("harnesses"));
        Tag(CreateTag("camel_food")).Add(BlockItemIds.Cactus);
        Tag(CreateTag("camel_husk_food")).Add(ItemIds.RabbitFoot);
        Tag(CreateTag("armadillo_food")).Add(ItemIds.SpiderEye);
        Tag(CreateTag("chicken_food")).Add(BlockItemIds.WheatCrop, BlockItemIds.MelonCrop, BlockItemIds.PumpkinCrop, BlockItemIds.BeetrootCrop, BlockItemIds.TorchflowerCrop, BlockItemIds.PitcherCrop);
        Tag(CreateTag("frog_food")).Add(ItemIds.SlimeBall);
        Tag(CreateTag("hoglin_food")).Add(BlockItemIds.CrimsonFungus);
        Tag(CreateTag("llama_food")).Add(ItemIds.Wheat).Add(BlockItemIds.HayBlock);
        Tag(CreateTag("llama_tempt_items")).Add(BlockItemIds.HayBlock);
        Tag(CreateTag("nautilus_taming_items")).Add(ItemIds.PufferfishBucket, ItemIds.Pufferfish);
        Tag(CreateTag("nautilus_bucket_food")).Add(ItemIds.PufferfishBucket, ItemIds.CodBucket, ItemIds.SalmonBucket, ItemIds.TropicalFishBucket);
        Tag(CreateTag("nautilus_food")).AddTag(CreateTag("fishes")).AddTag( CreateTag("nautilus_bucket_food"));
        Tag(CreateTag("panda_food")).Add(BlockItemIds.Bamboo);
        Tag(CreateTag("panda_eats_from_ground")).AddTag(CreateTag("panda_food")).Add(BlockItemIds.Cake);
        Tag(CreateTag("pig_food")).Add(BlockItemIds.CarrotCrop, BlockItemIds.PotatoCrop).Add( ItemIds.Beetroot);
        Tag(CreateTag("rabbit_food")).Add(BlockItemIds.CarrotCrop).Add( ItemIds.GoldenCarrot).Add(BlockItemIds.Dandelion);
        Tag(CreateTag("strider_food")).Add(BlockItemIds.WarpedFungus);
        Tag(CreateTag("strider_tempt_items")).AddTag(CreateTag("strider_food")).Add( ItemIds.WarpedFungusOnAStick);
        Tag(CreateTag("turtle_food")).Add(BlockItemIds.Seagrass);
        Tag(CreateTag("parrot_food")).Add(BlockItemIds.WheatCrop).Add(BlockItemIds.MelonCrop, BlockItemIds.PumpkinCrop, BlockItemIds.BeetrootCrop, BlockItemIds.TorchflowerCrop, BlockItemIds.PitcherCrop);
        Tag(CreateTag("parrot_poisonous_food")).Add(ItemIds.Cookie);
        Tag(CreateTag("cow_food")).Add(ItemIds.Wheat);
        Tag(CreateTag("sheep_food")).Add(ItemIds.Wheat);
        Tag(CreateTag("sulfur_cube_food")).Add(ItemIds.SlimeBall);
        Tag(CreateTag("goat_food")).Add(ItemIds.Wheat);
        Tag(CreateTag("map_invisibility_equipment")).Add(BlockItemIds.CarvedPumpkin);
        Tag(CreateTag("gaze_disguise_equipment")).Add(BlockItemIds.CarvedPumpkin);
        Tag(CreateTag("shearable_from_copper_golem")).Add(BlockItemIds.Poppy);
        Tag(CreateTag("metal_nuggets")).Add(ItemIds.CopperNugget, ItemIds.IronNugget, ItemIds.GoldNugget);
        Tag(CreateTag("sulfur_cube_archetype/bouncy")).AddTag(CreateTag("planks")).Add(BlockItemIds.BambooMosaic).AddTag( CreateTag("logs")).AddTag( CreateTag("bamboo_blocks"));
        Tag(CreateTag("sulfur_cube_archetype/slow_bouncy")).Add(BlockItemIds.AmethystBlock, BlockItemIds.Andesite, BlockItemIds.Basalt, BlockItemIds.Blackstone, BlockItemIds.Bricks, BlockItemIds.Calcite).Add(BlockItemIds.ChiseledCinnabar, BlockItemIds.ChiseledDeepslate, BlockItemIds.ChiseledNetherBricks, BlockItemIds.ChiseledPolishedBlackstone, BlockItemIds.ChiseledQuartzBlock, BlockItemIds.ChiseledRedSandstone, BlockItemIds.ChiseledSandstone, BlockItemIds.ChiseledStoneBricks, BlockItemIds.ChiseledSulfur, BlockItemIds.ChiseledTuff, BlockItemIds.ChiseledTuffBricks).Add(BlockItemIds.Cinnabar, BlockItemIds.CinnabarBricks, BlockItemIds.CobbledDeepslate, BlockItemIds.Cobblestone).Add(BlockItemIds.CrackedDeepslateBricks, BlockItemIds.CrackedDeepslateTiles, BlockItemIds.CrackedNetherBricks, BlockItemIds.CrackedPolishedBlackstoneBricks, BlockItemIds.CrackedStoneBricks).Add(BlockItemIds.CrimsonNylium, BlockItemIds.CryingObsidian, BlockItemIds.CutRedSandstone, BlockItemIds.CutSandstone, BlockItemIds.DarkPrismarine).Add(BlockItemIds.Deepslate, BlockItemIds.DeepslateBricks, BlockItemIds.DeepslateTiles).Add(BlockItemIds.DiamondBlock, BlockItemIds.Diorite, BlockItemIds.DripstoneBlock, BlockItemIds.EmeraldBlock, BlockItemIds.EndStone, BlockItemIds.EndStoneBricks, BlockItemIds.GildedBlackstone, BlockItemIds.Glowstone, BlockItemIds.Granite, BlockItemIds.LapisBlock).Add(BlockItemIds.MossyCobblestone, BlockItemIds.MossyStoneBricks, BlockItemIds.MudBricks, BlockItemIds.NetherBricks, BlockItemIds.Netherrack, BlockItemIds.Observer, BlockItemIds.Obsidian).Add(BlockItemIds.PolishedAndesite, BlockItemIds.PolishedBasalt, BlockItemIds.PolishedBlackstone, BlockItemIds.PolishedBlackstoneBricks, BlockItemIds.PolishedCinnabar, BlockItemIds.PolishedDeepslate, BlockItemIds.PolishedDiorite, BlockItemIds.PolishedGranite, BlockItemIds.PolishedSulfur, BlockItemIds.PolishedTuff).Add(BlockItemIds.Prismarine, BlockItemIds.PrismarineBricks, BlockItemIds.PurpurBlock, BlockItemIds.PurpurPillar, BlockItemIds.QuartzBlock, BlockItemIds.QuartzBricks, BlockItemIds.NetherQuartzOre, BlockItemIds.QuartzPillar).Add(BlockItemIds.RedNetherBricks, BlockItemIds.RedSandstone, BlockItemIds.RedstoneLamp, BlockItemIds.Sandstone, BlockItemIds.SeaLantern).Add(BlockItemIds.SmoothBasalt, BlockItemIds.SmoothQuartz, BlockItemIds.SmoothRedSandstone, BlockItemIds.SmoothSandstone, BlockItemIds.SmoothStone).Add(BlockItemIds.Stone, BlockItemIds.StoneBricks, BlockItemIds.Sulfur, BlockItemIds.SulfurBricks, BlockItemIds.Tuff, BlockItemIds.TuffBricks, BlockItemIds.WarpedNylium).AddTag( CreateTag("concrete")).AddTag( CreateTag("coal_ores")).AddTag( CreateTag("lapis_ores")).AddTag( CreateTag("redstone_ores")).AddTag( CreateTag("diamond_ores")).AddTag( CreateTag("emerald_ores")).AddTag( CreateTag("terracotta")).AddTag( CreateTag("glazed_terracotta"));
        Tag(CreateTag("sulfur_cube_archetype/regular")).AddTag(CreateTag("concrete_powders")).Add(BlockItemIds.Mud, BlockItemIds.MuddyMangroveRoots, BlockItemIds.PackedMud).Add(BlockItemIds.CoalBlock).Add(BlockItemIds.Dirt, BlockItemIds.CoarseDirt, BlockItemIds.RootedDirt, BlockItemIds.Podzol, BlockItemIds.GrassBlock, BlockItemIds.Clay).Add(BlockItemIds.BoneBlock);
        Tag(CreateTag("sulfur_cube_archetype/slow_flat")).Add(BlockItemIds.IronBlock, BlockItemIds.GoldBlock, BlockItemIds.RawCopperBlock, BlockItemIds.RawGoldBlock, BlockItemIds.RawIronBlock).AddTag( CreateTag("gold_ores")).AddTag( CreateTag("iron_ores")).AddTag( CreateTag("copper_ores")).Add(BlockItemIds.NetheriteBlock, BlockItemIds.AncientDebris).AddAll(BlockItemIds.CopperBlock).AddAll(BlockItemIds.CopperBulb).AddAll(BlockItemIds.CutCopper).AddAll(BlockItemIds.ChiseledCopper);
        Tag(CreateTag("sulfur_cube_archetype/fast_flat")).Add(BlockItemIds.TubeCoralBlock, BlockItemIds.BrainCoralBlock, BlockItemIds.BubbleCoralBlock, BlockItemIds.FireCoralBlock, BlockItemIds.HornCoralBlock).Add(BlockItemIds.DeadTubeCoralBlock, BlockItemIds.DeadBrainCoralBlock, BlockItemIds.DeadBubbleCoralBlock, BlockItemIds.DeadFireCoralBlock, BlockItemIds.DeadHornCoralBlock).Add(BlockItemIds.Sponge, BlockItemIds.WetSponge, BlockItemIds.DriedKelpBlock).AddTag( CreateTag("moss_blocks")).Add(BlockItemIds.ResinBlock, BlockItemIds.ResinBricks, BlockItemIds.ChiseledResinBricks).Add(BlockItemIds.Melon, BlockItemIds.HayBlock, BlockItemIds.Pumpkin, BlockItemIds.CarvedPumpkin, BlockItemIds.JackOLantern).Add(BlockItemIds.OchreFroglight, BlockItemIds.PearlescentFroglight, BlockItemIds.VerdantFroglight);
        Tag(CreateTag("sulfur_cube_archetype/light")).AddTag(CreateTag("wool"));
        Tag(CreateTag("sulfur_cube_archetype/fast_sliding")).Add(BlockItemIds.BlueIce, BlockItemIds.PackedIce, BlockItemIds.SnowBlock);
        Tag(CreateTag("sulfur_cube_archetype/slow_sliding")).Add(BlockItemIds.BrownMushroomBlock, BlockItemIds.RedMushroomBlock, BlockItemIds.MushroomStem, BlockItemIds.Mycelium).AddTag( CreateTag("wart_blocks")).Add(BlockItemIds.Shroomlight);
        Tag(CreateTag("sulfur_cube_archetype/sticky")).Add(BlockItemIds.HoneycombBlock);
        Tag(CreateTag("sulfur_cube_archetype/high_resistance")).Add(BlockItemIds.SoulSand, BlockItemIds.SoulSoil);
        Tag(CreateTag("sulfur_cube_archetype/explosive")).Add(BlockItemIds.Tnt);
        Tag(CreateTag("sulfur_cube_archetype/hot")).Add(BlockItemIds.MagmaBlock);
        Tag(CreateTag("sulfur_cube_swallowable")).AddTag(CreateTag("sulfur_cube_archetype/bouncy")).AddTag( CreateTag("sulfur_cube_archetype/regular")).AddTag( CreateTag("sulfur_cube_archetype/slow_flat")).AddTag( CreateTag("sulfur_cube_archetype/fast_flat")).AddTag( CreateTag("sulfur_cube_archetype/light")).AddTag( CreateTag("sulfur_cube_archetype/fast_sliding")).AddTag( CreateTag("sulfur_cube_archetype/slow_sliding")).AddTag( CreateTag("sulfur_cube_archetype/sticky")).AddTag( CreateTag("sulfur_cube_archetype/high_resistance")).AddTag( CreateTag("sulfur_cube_archetype/explosive")).AddTag( CreateTag("sulfur_cube_archetype/hot")).AddTag( CreateTag("sulfur_cube_archetype/slow_bouncy"));
        Tag(CreateTag("loom_dyes")).AddTag(CreateTag("dyes"));
        Tag(CreateTag("loom_patterns")).Add(ItemIds.FlowerBannerPattern, ItemIds.CreeperBannerPattern, ItemIds.SkullBannerPattern, ItemIds.MojangBannerPattern, ItemIds.GlobeBannerPattern, ItemIds.PiglinBannerPattern, ItemIds.FlowBannerPattern, ItemIds.GusterBannerPattern, ItemIds.FieldMasonedBannerPattern, ItemIds.BordureIndentedBannerPattern);
        Tag(CreateTag("cat_collar_dyes")).AddTag(CreateTag("dyes"));
        Tag(CreateTag("wolf_collar_dyes")).AddTag(CreateTag("dyes"));
    }
}
