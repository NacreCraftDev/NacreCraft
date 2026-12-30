namespace NacreCraft.Registry;

//SoundEvents built-in sound constants, maps to vanilla net.minecraft.sounds.SoundEvents
//Values are the vanilla sound ids; the server uses these constants directly when sending inline holders
public static class SoundEvents
{
    //PlayerAttackStrong player strong attack hit
    public static readonly SoundEvent PlayerAttackStrong = Create("entity.player.attack.strong");

    //PlayerAttackWeak player weak attack hit
    public static readonly SoundEvent PlayerAttackWeak = Create("entity.player.attack.weak");

    //PlayerAttackCrit player critical hit
    public static readonly SoundEvent PlayerAttackCrit = Create("entity.player.attack.crit");

    //PlayerAttackKnockback player knockback attack hit
    public static readonly SoundEvent PlayerAttackKnockback = Create("entity.player.attack.knockback");

    //PlayerAttackSweep player sweep attack
    public static readonly SoundEvent PlayerAttackSweep = Create("entity.player.attack.sweep");

    //PlayerAttackNodamage player attack dealt no damage
    public static readonly SoundEvent PlayerAttackNodamage = Create("entity.player.attack.nodamage");

    //PlayerHurt player hurt
    public static readonly SoundEvent PlayerHurt = Create("entity.player.hurt");

    //PlayerHurtDrowning player drowning hurt
    public static readonly SoundEvent PlayerHurtDrowning = Create("entity.player.hurt_drowning");

    //PlayerDeath player death
    public static readonly SoundEvent PlayerDeath = Create("entity.player.death");

    //PlayerLevelup player level up
    public static readonly SoundEvent PlayerLevelup = Create("entity.player.levelup");

    //PlayerBurp player finished eating
    public static readonly SoundEvent PlayerBurp = Create("entity.player.burp");

    //Consumable sounds used by the consumable component and default food/drink presets
    public static readonly SoundEvent GenericEat = Create("entity.generic.eat");
    public static readonly SoundEvent GenericDrink = Create("entity.generic.drink");
    public static readonly SoundEvent HoneyDrink = Create("item.honey_bottle.drink");
    public static readonly SoundEvent OminousBottleDispose = Create("item.ominous_bottle.dispose");

    //ItemPickup item picked up
    public static readonly SoundEvent ItemPickup = Create("entity.item.pickup");

    //ItemBreak item broken
    public static readonly SoundEvent ItemBreak = Create("entity.item.break");

    //GenericHurt generic hurt
    public static readonly SoundEvent GenericHurt = Create("entity.generic.hurt");

    //GenericDeath generic death
    public static readonly SoundEvent GenericDeath = Create("entity.generic.death");

    //Generic land fall sounds for entities without their own fall sound pair
    public static readonly SoundEvent GenericSmallFall = Create("entity.generic.small_fall");
    public static readonly SoundEvent GenericBigFall = Create("entity.generic.big_fall");

    //PistonExtend piston extend
    public static readonly SoundEvent PistonExtend = Create("block.piston.extend");

    //PistonContract piston contract
    public static readonly SoundEvent PistonContract = Create("block.piston.contract");

    //LeverClick lever toggle; powered and unpowered have different pitches
    public static readonly SoundEvent LeverClick = Create("block.lever.click");

    //Note block: twenty base instruments plus six mob-head imitations; the last one is the custom-head fallback
    public static readonly SoundEvent NoteBlockHarp = Create("block.note_block.harp");
    public static readonly SoundEvent NoteBlockBasedrum = Create("block.note_block.basedrum");
    public static readonly SoundEvent NoteBlockSnare = Create("block.note_block.snare");
    public static readonly SoundEvent NoteBlockHat = Create("block.note_block.hat");
    public static readonly SoundEvent NoteBlockBass = Create("block.note_block.bass");
    public static readonly SoundEvent NoteBlockFlute = Create("block.note_block.flute");
    public static readonly SoundEvent NoteBlockBell = Create("block.note_block.bell");
    public static readonly SoundEvent NoteBlockGuitar = Create("block.note_block.guitar");
    public static readonly SoundEvent NoteBlockChime = Create("block.note_block.chime");
    public static readonly SoundEvent NoteBlockXylophone = Create("block.note_block.xylophone");
    public static readonly SoundEvent NoteBlockIronXylophone = Create("block.note_block.iron_xylophone");
    public static readonly SoundEvent NoteBlockCowBell = Create("block.note_block.cow_bell");
    public static readonly SoundEvent NoteBlockDidgeridoo = Create("block.note_block.didgeridoo");
    public static readonly SoundEvent NoteBlockBit = Create("block.note_block.bit");
    public static readonly SoundEvent NoteBlockBanjo = Create("block.note_block.banjo");
    public static readonly SoundEvent NoteBlockPling = Create("block.note_block.pling");
    public static readonly SoundEvent NoteBlockTrumpet = Create("block.note_block.trumpet");
    public static readonly SoundEvent NoteBlockTrumpetExposed = Create("block.note_block.trumpet_exposed");
    public static readonly SoundEvent NoteBlockTrumpetOxidized = Create("block.note_block.trumpet_oxidized");
    public static readonly SoundEvent NoteBlockTrumpetWeathered = Create("block.note_block.trumpet_weathered");
    public static readonly SoundEvent NoteBlockImitateZombie = Create("block.note_block.imitate.zombie");
    public static readonly SoundEvent NoteBlockImitateSkeleton = Create("block.note_block.imitate.skeleton");
    public static readonly SoundEvent NoteBlockImitateCreeper = Create("block.note_block.imitate.creeper");
    public static readonly SoundEvent NoteBlockImitateEnderDragon = Create("block.note_block.imitate.ender_dragon");
    public static readonly SoundEvent NoteBlockImitateWitherSkeleton = Create("block.note_block.imitate.wither_skeleton");
    public static readonly SoundEvent NoteBlockImitatePiglin = Create("block.note_block.imitate.piglin");

    //UiButtonClick used when a custom head has no dedicated sound, maps to vanilla CUSTOM_HEAD's sound
    public static readonly SoundEvent UiButtonClick = Create("ui.button.click");

    //UiCartographyTableTakeResult empty map taken from cartography table, maps to vanilla UI_CARTOGRAPHY_TABLE_TAKE_RESULT
    public static readonly SoundEvent UiCartographyTableTakeResult = Create("ui.cartography_table.take_result");

    //Trapdoor open/close; wood is split into six groups by material, maps to trapdoorOpen/trapdoorClose for each vanilla BlockSetType
    public static readonly SoundEvent WoodenTrapdoorOpen = Create("block.wooden_trapdoor.open");
    public static readonly SoundEvent WoodenTrapdoorClose = Create("block.wooden_trapdoor.close");
    public static readonly SoundEvent IronTrapdoorOpen = Create("block.iron_trapdoor.open");
    public static readonly SoundEvent IronTrapdoorClose = Create("block.iron_trapdoor.close");
    public static readonly SoundEvent CopperTrapdoorOpen = Create("block.copper_trapdoor.open");
    public static readonly SoundEvent CopperTrapdoorClose = Create("block.copper_trapdoor.close");
    public static readonly SoundEvent CherryWoodTrapdoorOpen = Create("block.cherry_wood_trapdoor.open");
    public static readonly SoundEvent CherryWoodTrapdoorClose = Create("block.cherry_wood_trapdoor.close");
    public static readonly SoundEvent BambooWoodTrapdoorOpen = Create("block.bamboo_wood_trapdoor.open");
    public static readonly SoundEvent BambooWoodTrapdoorClose = Create("block.bamboo_wood_trapdoor.close");
    public static readonly SoundEvent NetherWoodTrapdoorOpen = Create("block.nether_wood_trapdoor.open");
    public static readonly SoundEvent NetherWoodTrapdoorClose = Create("block.nether_wood_trapdoor.close");

    //Fence gate open/close; default wood is one group with cherry, bamboo and nether wood each their own, maps to fenceGateOpen/fenceGateClose of vanilla WoodType
    public static readonly SoundEvent FenceGateOpen = Create("block.fence_gate.open");
    public static readonly SoundEvent FenceGateClose = Create("block.fence_gate.close");
    public static readonly SoundEvent CherryWoodFenceGateOpen = Create("block.cherry_wood_fence_gate.open");
    public static readonly SoundEvent CherryWoodFenceGateClose = Create("block.cherry_wood_fence_gate.close");
    public static readonly SoundEvent BambooWoodFenceGateOpen = Create("block.bamboo_wood_fence_gate.open");
    public static readonly SoundEvent BambooWoodFenceGateClose = Create("block.bamboo_wood_fence_gate.close");
    public static readonly SoundEvent NetherWoodFenceGateOpen = Create("block.nether_wood_fence_gate.open");
    public static readonly SoundEvent NetherWoodFenceGateClose = Create("block.nether_wood_fence_gate.close");

    //Door open/close; materials split the same as trapdoors, maps to doorOpen/doorClose for each vanilla BlockSetType
    public static readonly SoundEvent WoodenDoorOpen = Create("block.wooden_door.open");
    public static readonly SoundEvent WoodenDoorClose = Create("block.wooden_door.close");
    public static readonly SoundEvent IronDoorOpen = Create("block.iron_door.open");
    public static readonly SoundEvent IronDoorClose = Create("block.iron_door.close");
    public static readonly SoundEvent CopperDoorOpen = Create("block.copper_door.open");
    public static readonly SoundEvent CopperDoorClose = Create("block.copper_door.close");
    public static readonly SoundEvent CherryWoodDoorOpen = Create("block.cherry_wood_door.open");
    public static readonly SoundEvent CherryWoodDoorClose = Create("block.cherry_wood_door.close");
    public static readonly SoundEvent BambooWoodDoorOpen = Create("block.bamboo_wood_door.open");
    public static readonly SoundEvent BambooWoodDoorClose = Create("block.bamboo_wood_door.close");
    public static readonly SoundEvent NetherWoodDoorOpen = Create("block.nether_wood_door.open");
    public static readonly SoundEvent NetherWoodDoorClose = Create("block.nether_wood_door.close");

    //Mob effect application sounds, maps to the vanilla APPLY_EFFECT_* events
    public static readonly SoundEvent ApplyEffectBadOmen = Create("event.mob_effect.bad_omen");
    public static readonly SoundEvent ApplyEffectTrialOmen = Create("event.mob_effect.trial_omen");
    public static readonly SoundEvent ApplyEffectRaidOmen = Create("event.mob_effect.raid_omen");

    //Silverfish hurt, played when the infested effect spawns a silverfish, maps to vanilla SILVERFISH_HURT
    public static readonly SoundEvent SilverfishHurt = Create("entity.silverfish.hurt");

    //Chorus fruit teleport, played by the teleport_randomly consume effect, maps to vanilla CHORUS_FRUIT_TELEPORT
    public static readonly SoundEvent ChorusFruitTeleport = Create("item.chorus_fruit.teleport");

    //Fox teleport, the fox branch of the teleport_randomly consume effect, maps to vanilla FOX_TELEPORT
    public static readonly SoundEvent FoxTeleport = Create("entity.fox.teleport");

    //Armor equip sounds, one per material, maps to the vanilla ARMOR_EQUIP_* events
    public static readonly SoundEvent ArmorEquipGeneric = Create("item.armor.equip_generic");
    public static readonly SoundEvent ArmorEquipLeather = Create("item.armor.equip_leather");
    public static readonly SoundEvent ArmorEquipCopper = Create("item.armor.equip_copper");
    public static readonly SoundEvent ArmorEquipChain = Create("item.armor.equip_chain");
    public static readonly SoundEvent ArmorEquipIron = Create("item.armor.equip_iron");
    public static readonly SoundEvent ArmorEquipGold = Create("item.armor.equip_gold");
    public static readonly SoundEvent ArmorEquipDiamond = Create("item.armor.equip_diamond");
    public static readonly SoundEvent ArmorEquipTurtle = Create("item.armor.equip_turtle");
    public static readonly SoundEvent ArmorEquipNetherite = Create("item.armor.equip_netherite");
    public static readonly SoundEvent ArmorEquipWolf = Create("item.armor.equip_wolf");

    //Shears snip, the default shearing sound of the equippable component, maps to vanilla SHEARS_SNIP
    public static readonly SoundEvent ShearsSnip = Create("entity.shears.snip");

    //Common mob sounds used by the monster package, maps to the vanilla entity.* constants
    public static readonly SoundEvent SkeletonAmbient = Create("entity.skeleton.ambient");
    public static readonly SoundEvent SkeletonHurt = Create("entity.skeleton.hurt");
    public static readonly SoundEvent SkeletonDeath = Create("entity.skeleton.death");
    public static readonly SoundEvent SkeletonStep = Create("entity.skeleton.step");
    public static readonly SoundEvent SkeletonShoot = Create("entity.skeleton.shoot");
    public static readonly SoundEvent StrayAmbient = Create("entity.stray.ambient");
    public static readonly SoundEvent StrayHurt = Create("entity.stray.hurt");
    public static readonly SoundEvent StrayDeath = Create("entity.stray.death");
    public static readonly SoundEvent StrayStep = Create("entity.stray.step");
    public static readonly SoundEvent BoggedAmbient = Create("entity.bogged.ambient");
    public static readonly SoundEvent BoggedHurt = Create("entity.bogged.hurt");
    public static readonly SoundEvent BoggedDeath = Create("entity.bogged.death");
    public static readonly SoundEvent BoggedStep = Create("entity.bogged.step");
    public static readonly SoundEvent BoggedShear = Create("entity.bogged.shear");
    public static readonly SoundEvent MooshroomShear = Create("entity.mooshroom.shear");
    public static readonly SoundEvent CreeperPrimed = Create("entity.creeper.primed");
    public static readonly SoundEvent GenericExplode = Create("entity.generic.explode");
    public static readonly SoundEvent ParchedAmbient = Create("entity.parched.ambient");
    public static readonly SoundEvent ParchedHurt = Create("entity.parched.hurt");
    public static readonly SoundEvent ParchedDeath = Create("entity.parched.death");
    public static readonly SoundEvent ParchedStep = Create("entity.parched.step");
    public static readonly SoundEvent WitherSkeletonAmbient = Create("entity.wither_skeleton.ambient");
    public static readonly SoundEvent WitherSkeletonHurt = Create("entity.wither_skeleton.hurt");
    public static readonly SoundEvent WitherSkeletonDeath = Create("entity.wither_skeleton.death");
    public static readonly SoundEvent WitherSkeletonStep = Create("entity.wither_skeleton.step");
    public static readonly SoundEvent ZombieAmbient = Create("entity.zombie.ambient");
    public static readonly SoundEvent ZombieHurt = Create("entity.zombie.hurt");
    public static readonly SoundEvent ZombieDeath = Create("entity.zombie.death");
    public static readonly SoundEvent ZombieStep = Create("entity.zombie.step");
    public static readonly SoundEvent HuskAmbient = Create("entity.husk.ambient");
    public static readonly SoundEvent HuskHurt = Create("entity.husk.hurt");
    public static readonly SoundEvent HuskDeath = Create("entity.husk.death");
    public static readonly SoundEvent HuskStep = Create("entity.husk.step");
    public static readonly SoundEvent DrownedAmbient = Create("entity.drowned.ambient");
    public static readonly SoundEvent DrownedHurt = Create("entity.drowned.hurt");
    public static readonly SoundEvent DrownedDeath = Create("entity.drowned.death");
    public static readonly SoundEvent DrownedStep = Create("entity.drowned.step");
    public static readonly SoundEvent ZombieVillagerAmbient = Create("entity.zombie_villager.ambient");
    public static readonly SoundEvent ZombieVillagerHurt = Create("entity.zombie_villager.hurt");
    public static readonly SoundEvent ZombieVillagerDeath = Create("entity.zombie_villager.death");
    public static readonly SoundEvent ZombifiedPiglinAmbient = Create("entity.zombified_piglin.ambient");
    public static readonly SoundEvent ZombifiedPiglinHurt = Create("entity.zombified_piglin.hurt");
    public static readonly SoundEvent ZombifiedPiglinDeath = Create("entity.zombified_piglin.death");
    public static readonly SoundEvent CreeperHurt = Create("entity.creeper.hurt");
    public static readonly SoundEvent CreeperDeath = Create("entity.creeper.death");
    public static readonly SoundEvent SpiderAmbient = Create("entity.spider.ambient");
    public static readonly SoundEvent SpiderHurt = Create("entity.spider.hurt");
    public static readonly SoundEvent SpiderDeath = Create("entity.spider.death");
    public static readonly SoundEvent SpiderStep = Create("entity.spider.step");
    public static readonly SoundEvent CaveSpiderAmbient = Create("entity.cave_spider.ambient");
    public static readonly SoundEvent CaveSpiderHurt = Create("entity.cave_spider.hurt");
    public static readonly SoundEvent CaveSpiderDeath = Create("entity.cave_spider.death");
    public static readonly SoundEvent SilverfishAmbient = Create("entity.silverfish.ambient");
    public static readonly SoundEvent SilverfishDeath = Create("entity.silverfish.death");
    public static readonly SoundEvent SilverfishStep = Create("entity.silverfish.step");
    public static readonly SoundEvent EndermiteAmbient = Create("entity.endermite.ambient");
    public static readonly SoundEvent EndermiteHurt = Create("entity.endermite.hurt");
    public static readonly SoundEvent EndermiteDeath = Create("entity.endermite.death");
    public static readonly SoundEvent EndermiteStep = Create("entity.endermite.step");
    public static readonly SoundEvent ComposterEmpty = Create("block.composter.empty");
    public static readonly SoundEvent ComposterFill = Create("block.composter.fill");
    public static readonly SoundEvent ComposterFillSuccess = Create("block.composter.fill_success");
    public static readonly SoundEvent ComposterReady = Create("block.composter.ready");
    public static readonly SoundEvent VillagerAmbient = Create("entity.villager.ambient");
    public static readonly SoundEvent VillagerHurt = Create("entity.villager.hurt");
    public static readonly SoundEvent VillagerDeath = Create("entity.villager.death");
    public static readonly SoundEvent VillagerYes = Create("entity.villager.yes");
    public static readonly SoundEvent VillagerNo = Create("entity.villager.no");
    public static readonly SoundEvent VillagerTrade = Create("entity.villager.trade");
    public static readonly SoundEvent VillagerCelebrate = Create("entity.villager.celebrate");
    public static readonly SoundEvent VillagerWorkArmorer = Create("entity.villager.work_armorer");
    public static readonly SoundEvent VillagerWorkButcher = Create("entity.villager.work_butcher");
    public static readonly SoundEvent VillagerWorkCartographer = Create("entity.villager.work_cartographer");
    public static readonly SoundEvent VillagerWorkCleric = Create("entity.villager.work_cleric");
    public static readonly SoundEvent VillagerWorkFarmer = Create("entity.villager.work_farmer");
    public static readonly SoundEvent VillagerWorkFisherman = Create("entity.villager.work_fisherman");
    public static readonly SoundEvent VillagerWorkFletcher = Create("entity.villager.work_fletcher");
    public static readonly SoundEvent VillagerWorkLeatherworker = Create("entity.villager.work_leatherworker");
    public static readonly SoundEvent VillagerWorkLibrarian = Create("entity.villager.work_librarian");
    public static readonly SoundEvent VillagerWorkMason = Create("entity.villager.work_mason");
    public static readonly SoundEvent VillagerWorkShepherd = Create("entity.villager.work_shepherd");
    public static readonly SoundEvent VillagerWorkToolsmith = Create("entity.villager.work_toolsmith");
    public static readonly SoundEvent VillagerWorkWeaponsmith = Create("entity.villager.work_weaponsmith");
    public static readonly SoundEvent WanderingTraderAmbient = Create("entity.wandering_trader.ambient");
    public static readonly SoundEvent WanderingTraderHurt = Create("entity.wandering_trader.hurt");
    public static readonly SoundEvent WanderingTraderDeath = Create("entity.wandering_trader.death");
    public static readonly SoundEvent WanderingTraderYes = Create("entity.wandering_trader.yes");
    public static readonly SoundEvent WanderingTraderNo = Create("entity.wandering_trader.no");    public static readonly SoundEvent WanderingTraderTrade = Create("entity.wandering_trader.trade");
    public static readonly SoundEvent WanderingTraderDisappeared = Create("entity.wandering_trader.disappeared");
    public static readonly SoundEvent WanderingTraderReappeared = Create("entity.wandering_trader.reappeared");
    public static readonly SoundEvent WanderingTraderDrinkMilk = Create("entity.wandering_trader.drink_milk");
    public static readonly SoundEvent WanderingTraderDrinkPotion = Create("entity.wandering_trader.drink_potion");
    public static readonly SoundEvent LlamaAmbient = Create("entity.llama.ambient");
    public static readonly SoundEvent LlamaAngry = Create("entity.llama.angry");
    public static readonly SoundEvent LlamaChest = Create("entity.llama.chest");
    public static readonly SoundEvent LlamaDeath = Create("entity.llama.death");
    public static readonly SoundEvent LlamaEat = Create("entity.llama.eat");
    public static readonly SoundEvent LlamaHurt = Create("entity.llama.hurt");
    public static readonly SoundEvent LlamaSpit = Create("entity.llama.spit");
    public static readonly SoundEvent LlamaSwag = Create("entity.llama.swag");
    public static readonly SoundEvent ZombieVillagerStep = Create("entity.zombie_villager.step");
    public static readonly SoundEvent ZombieVillagerCure = Create("entity.zombie_villager.cure");
    public static readonly SoundEvent ZombieVillagerConverted = Create("entity.zombie_villager.converted");
    public static readonly SoundEvent ZombieInfect = Create("entity.zombie.infect");
    public static readonly SoundEvent ZombieConvertedToDrowned = Create("entity.zombie.converted_to_drowned");
    public static readonly SoundEvent HuskConvertedToZombie = Create("entity.husk.converted_to_zombie");
    public static readonly SoundEvent SkeletonConvertedToStray = Create("entity.skeleton.converted_to_stray");
    public static readonly SoundEvent BatAmbient = Create("entity.bat.ambient");
    public static readonly SoundEvent BatHurt = Create("entity.bat.hurt");
    public static readonly SoundEvent BatDeath = Create("entity.bat.death");
    public static readonly SoundEvent BatTakeoff = Create("entity.bat.takeoff");
    public static readonly SoundEvent BottleEmpty = Create("item.bottle.empty");
    public static readonly SoundEvent BottleFill = Create("item.bottle.fill");
    public static readonly SoundEvent BucketEmpty = Create("item.bucket.empty");
    public static readonly SoundEvent BucketEmptyLava = Create("item.bucket.empty_lava");
    public static readonly SoundEvent BucketEmptyPowderSnow = Create("item.bucket.empty_powder_snow");
    public static readonly SoundEvent BucketFill = Create("item.bucket.fill");
    public static readonly SoundEvent BucketFillLava = Create("item.bucket.fill_lava");
    public static readonly SoundEvent BucketFillPowderSnow = Create("item.bucket.fill_powder_snow");
    public static readonly SoundEvent ItemFrameAddItem = Create("entity.item_frame.add_item");
    public static readonly SoundEvent ItemFrameRemoveItem = Create("entity.item_frame.remove_item");
    public static readonly SoundEvent ItemFrameRotateItem = Create("entity.item_frame.rotate_item");
    public static readonly SoundEvent ItemFrameBreak = Create("entity.item_frame.break");
    public static readonly SoundEvent ItemFramePlace = Create("entity.item_frame.place");
    public static readonly SoundEvent GlowItemFrameAddItem = Create("entity.glow_item_frame.add_item");
    public static readonly SoundEvent GlowItemFrameRemoveItem = Create("entity.glow_item_frame.remove_item");
    public static readonly SoundEvent GlowItemFrameRotateItem = Create("entity.glow_item_frame.rotate_item");
    public static readonly SoundEvent GlowItemFrameBreak = Create("entity.glow_item_frame.break");
    public static readonly SoundEvent GlowItemFramePlace = Create("entity.glow_item_frame.place");
    public static readonly SoundEvent ArmorStandBreak = Create("entity.armor_stand.break");
    public static readonly SoundEvent ArmorStandFall = Create("entity.armor_stand.fall");
    public static readonly SoundEvent ArmorStandHit = Create("entity.armor_stand.hit");
    public static readonly SoundEvent ArmorStandPlace = Create("entity.armor_stand.place");
    public static readonly SoundEvent LeadTied = Create("item.lead.tied");
    public static readonly SoundEvent LeadUntied = Create("item.lead.untied");
    public static readonly SoundEvent LeashKnotPlace = Create("entity.leash_knot.place");
    public static readonly SoundEvent LeashKnotBreak = Create("entity.leash_knot.break");

    //Farm animal and water creature sounds, maps to the vanilla entity.* constants
    public static readonly SoundEvent PigAmbient = Create("entity.pig.ambient");
    public static readonly SoundEvent PigHurt = Create("entity.pig.hurt");
    public static readonly SoundEvent PigDeath = Create("entity.pig.death");
    public static readonly SoundEvent PigStep = Create("entity.pig.step");
    public static readonly SoundEvent PigEat = Create("entity.pig.eat");
    public static readonly SoundEvent CowAmbient = Create("entity.cow.ambient");
    public static readonly SoundEvent CowHurt = Create("entity.cow.hurt");
    public static readonly SoundEvent CowDeath = Create("entity.cow.death");
    public static readonly SoundEvent CowStep = Create("entity.cow.step");
    public static readonly SoundEvent SheepAmbient = Create("entity.sheep.ambient");
    public static readonly SoundEvent SheepHurt = Create("entity.sheep.hurt");
    public static readonly SoundEvent SheepDeath = Create("entity.sheep.death");
    public static readonly SoundEvent SheepStep = Create("entity.sheep.step");
    public static readonly SoundEvent SheepShear = Create("entity.sheep.shear");
    public static readonly SoundEvent ChickenAmbient = Create("entity.chicken.ambient");
    public static readonly SoundEvent ChickenHurt = Create("entity.chicken.hurt");
    public static readonly SoundEvent ChickenDeath = Create("entity.chicken.death");
    public static readonly SoundEvent ChickenStep = Create("entity.chicken.step");
    public static readonly SoundEvent ChickenEgg = Create("entity.chicken.egg");
    public static readonly SoundEvent SquidAmbient = Create("entity.squid.ambient");
    public static readonly SoundEvent SquidHurt = Create("entity.squid.hurt");
    public static readonly SoundEvent SquidDeath = Create("entity.squid.death");
    public static readonly SoundEvent SquidSquirt = Create("entity.squid.squirt");
    public static readonly SoundEvent GlowSquidAmbient = Create("entity.glow_squid.ambient");
    public static readonly SoundEvent GlowSquidHurt = Create("entity.glow_squid.hurt");
    public static readonly SoundEvent GlowSquidDeath = Create("entity.glow_squid.death");
    public static readonly SoundEvent PolarBearAmbient = Create("entity.polar_bear.ambient");
    public static readonly SoundEvent PolarBearHurt = Create("entity.polar_bear.hurt");
    public static readonly SoundEvent PolarBearDeath = Create("entity.polar_bear.death");
    public static readonly SoundEvent PolarBearStep = Create("entity.polar_bear.step");
    public static readonly SoundEvent PolarBearWarning = Create("entity.polar_bear.warning");

    //Monster sounds for the remaining monster package mobs
    public static readonly SoundEvent BlazeAmbient = Create("entity.blaze.ambient");
    public static readonly SoundEvent BlazeBurn = Create("entity.blaze.burn");
    public static readonly SoundEvent BlazeShoot = Create("entity.blaze.shoot");
    public static readonly SoundEvent BlazeDeath = Create("entity.blaze.death");
    public static readonly SoundEvent BlazeHurt = Create("entity.blaze.hurt");
    public static readonly SoundEvent ElderGuardianAmbient = Create("entity.elder_guardian.ambient");
    public static readonly SoundEvent ElderGuardianAmbientLand = Create("entity.elder_guardian.ambient_land");
    public static readonly SoundEvent ElderGuardianDeath = Create("entity.elder_guardian.death");
    public static readonly SoundEvent ElderGuardianDeathLand = Create("entity.elder_guardian.death_land");
    public static readonly SoundEvent ElderGuardianFlop = Create("entity.elder_guardian.flop");
    public static readonly SoundEvent ElderGuardianHurt = Create("entity.elder_guardian.hurt");
    public static readonly SoundEvent ElderGuardianHurtLand = Create("entity.elder_guardian.hurt_land");
    public static readonly SoundEvent EndermanAmbient = Create("entity.enderman.ambient");
    public static readonly SoundEvent EndermanDeath = Create("entity.enderman.death");
    public static readonly SoundEvent EndermanHurt = Create("entity.enderman.hurt");
    public static readonly SoundEvent EndermanScream = Create("entity.enderman.scream");
    public static readonly SoundEvent EndermanStare = Create("entity.enderman.stare");
    public static readonly SoundEvent EndermanTeleport = Create("entity.enderman.teleport");
    public static readonly SoundEvent GhastAmbient = Create("entity.ghast.ambient");
    public static readonly SoundEvent GhastDeath = Create("entity.ghast.death");
    public static readonly SoundEvent GhastHurt = Create("entity.ghast.hurt");
    public static readonly SoundEvent GhastShoot = Create("entity.ghast.shoot");
    public static readonly SoundEvent GhastWarn = Create("entity.ghast.warn");
    public static readonly SoundEvent GuardianAttack = Create("entity.guardian.attack");
    public static readonly SoundEvent GuardianAmbient = Create("entity.guardian.ambient");
    public static readonly SoundEvent GuardianAmbientLand = Create("entity.guardian.ambient_land");
    public static readonly SoundEvent GuardianDeath = Create("entity.guardian.death");
    public static readonly SoundEvent GuardianDeathLand = Create("entity.guardian.death_land");
    public static readonly SoundEvent GuardianFlop = Create("entity.guardian.flop");
    public static readonly SoundEvent GuardianHurt = Create("entity.guardian.hurt");
    public static readonly SoundEvent GuardianHurtLand = Create("entity.guardian.hurt_land");
    public static readonly SoundEvent PhantomAmbient = Create("entity.phantom.ambient");
    public static readonly SoundEvent PhantomDeath = Create("entity.phantom.death");
    public static readonly SoundEvent PhantomFlap = Create("entity.phantom.flap");
    public static readonly SoundEvent PhantomHurt = Create("entity.phantom.hurt");
    public static readonly SoundEvent PhantomSwoop = Create("entity.phantom.swoop");
    public static readonly SoundEvent PhantomBite = Create("entity.phantom.bite");
    public static readonly SoundEvent RavagerAmbient = Create("entity.ravager.ambient");
    public static readonly SoundEvent RavagerAttack = Create("entity.ravager.attack");
    public static readonly SoundEvent RavagerCelebrate = Create("entity.ravager.celebrate");
    public static readonly SoundEvent RavagerDeath = Create("entity.ravager.death");
    public static readonly SoundEvent RavagerHurt = Create("entity.ravager.hurt");
    public static readonly SoundEvent RavagerRoar = Create("entity.ravager.roar");
    public static readonly SoundEvent RavagerStep = Create("entity.ravager.step");
    public static readonly SoundEvent RavagerStunned = Create("entity.ravager.stunned");
    public static readonly SoundEvent ShulkerAmbient = Create("entity.shulker.ambient");
    public static readonly SoundEvent ShulkerClose = Create("entity.shulker.close");
    public static readonly SoundEvent ShulkerDeath = Create("entity.shulker.death");
    public static readonly SoundEvent ShulkerHurt = Create("entity.shulker.hurt");
    public static readonly SoundEvent ShulkerHurtClosed = Create("entity.shulker.hurt_closed");
    public static readonly SoundEvent ShulkerOpen = Create("entity.shulker.open");
    public static readonly SoundEvent ShulkerShoot = Create("entity.shulker.shoot");
    public static readonly SoundEvent ShulkerTeleport = Create("entity.shulker.teleport");
    public static readonly SoundEvent StriderAmbient = Create("entity.strider.ambient");
    public static readonly SoundEvent StriderDeath = Create("entity.strider.death");
    public static readonly SoundEvent StriderEat = Create("entity.strider.eat");
    public static readonly SoundEvent StriderHappy = Create("entity.strider.happy");
    public static readonly SoundEvent StriderHurt = Create("entity.strider.hurt");
    public static readonly SoundEvent StriderRetreat = Create("entity.strider.retreat");
    public static readonly SoundEvent StriderSaddle = Create("entity.strider.saddle");
    public static readonly SoundEvent HorseSaddle = Create("entity.horse.saddle");
    public static readonly SoundEvent SaddleUnequip = Create("item.saddle.unequip");
    public static readonly SoundEvent StriderStep = Create("entity.strider.step");
    public static readonly SoundEvent StriderStepLava = Create("entity.strider.step_lava");
    public static readonly SoundEvent VexAmbient = Create("entity.vex.ambient");
    public static readonly SoundEvent VexCharge = Create("entity.vex.charge");
    public static readonly SoundEvent VexDeath = Create("entity.vex.death");
    public static readonly SoundEvent VexHurt = Create("entity.vex.hurt");
    public static readonly SoundEvent WitchAmbient = Create("entity.witch.ambient");
    public static readonly SoundEvent WitchCelebrate = Create("entity.witch.celebrate");
    public static readonly SoundEvent WitchDeath = Create("entity.witch.death");
    public static readonly SoundEvent WitchDrink = Create("entity.witch.drink");
    public static readonly SoundEvent WitchHurt = Create("entity.witch.hurt");
    public static readonly SoundEvent WitchThrow = Create("entity.witch.throw");
    public static readonly SoundEvent ZoglinAmbient = Create("entity.zoglin.ambient");
    public static readonly SoundEvent ZoglinAngry = Create("entity.zoglin.angry");
    public static readonly SoundEvent ZoglinAttack = Create("entity.zoglin.attack");
    public static readonly SoundEvent ZoglinDeath = Create("entity.zoglin.death");
    public static readonly SoundEvent ZoglinHurt = Create("entity.zoglin.hurt");
    public static readonly SoundEvent ZoglinStep = Create("entity.zoglin.step");
    public static readonly SoundEvent RaidHorn = Create("event.raid.horn");
    public static readonly SoundEvent EvokerAmbient = Create("entity.evoker.ambient");
    public static readonly SoundEvent EvokerCastSpell = Create("entity.evoker.cast_spell");
    public static readonly SoundEvent EvokerCelebrate = Create("entity.evoker.celebrate");
    public static readonly SoundEvent EvokerDeath = Create("entity.evoker.death");
    public static readonly SoundEvent EvokerFangsAttack = Create("entity.evoker_fangs.attack");
    public static readonly SoundEvent EvokerHurt = Create("entity.evoker.hurt");
    public static readonly SoundEvent EvokerPrepareAttack = Create("entity.evoker.prepare_attack");
    public static readonly SoundEvent EvokerPrepareSummon = Create("entity.evoker.prepare_summon");
    public static readonly SoundEvent EvokerPrepareWololo = Create("entity.evoker.prepare_wololo");
    public static readonly SoundEvent PillagerAmbient = Create("entity.pillager.ambient");
    public static readonly SoundEvent PillagerCelebrate = Create("entity.pillager.celebrate");
    public static readonly SoundEvent PillagerDeath = Create("entity.pillager.death");
    public static readonly SoundEvent PillagerHurt = Create("entity.pillager.hurt");
    public static readonly SoundEvent VindicatorAmbient = Create("entity.vindicator.ambient");
    public static readonly SoundEvent VindicatorCelebrate = Create("entity.vindicator.celebrate");
    public static readonly SoundEvent VindicatorDeath = Create("entity.vindicator.death");
    public static readonly SoundEvent VindicatorHurt = Create("entity.vindicator.hurt");
    public static readonly SoundEvent IllusionerAmbient = Create("entity.illusioner.ambient");
    public static readonly SoundEvent IllusionerCastSpell = Create("entity.illusioner.cast_spell");
    public static readonly SoundEvent IllusionerDeath = Create("entity.illusioner.death");
    public static readonly SoundEvent IllusionerHurt = Create("entity.illusioner.hurt");
    public static readonly SoundEvent IllusionerMirrorMove = Create("entity.illusioner.mirror_move");
    public static readonly SoundEvent IllusionerPrepareBlindness = Create("entity.illusioner.prepare_blindness");
    public static readonly SoundEvent IllusionerPrepareMirror = Create("entity.illusioner.prepare_mirror");

    //SulfurCubeRegularHit regular sulfur cube hit sound, maps to vanilla SULFUR_CUBE_REGULAR_HIT
    public static readonly SoundEvent SulfurCubeRegularHit = Create("entity.sulfur_cube.regular.hit");

    //SulfurCubeRegularPush regular sulfur cube push sound, maps to vanilla SULFUR_CUBE_REGULAR_PUSH
    public static readonly SoundEvent SulfurCubeRegularPush = Create("entity.sulfur_cube.regular.push");


    //AMETHYST_BLOCK_BREAK block.amethyst_block.break
    public static readonly SoundEvent AmethystBlockBreak = Create("block.amethyst_block.break");
    //AMETHYST_BLOCK_FALL block.amethyst_block.fall
    public static readonly SoundEvent AmethystBlockFall = Create("block.amethyst_block.fall");
    //AMETHYST_BLOCK_HIT block.amethyst_block.hit
    public static readonly SoundEvent AmethystBlockHit = Create("block.amethyst_block.hit");
    //AMETHYST_BLOCK_PLACE block.amethyst_block.place
    public static readonly SoundEvent AmethystBlockPlace = Create("block.amethyst_block.place");
    //AMETHYST_BLOCK_STEP block.amethyst_block.step
    public static readonly SoundEvent AmethystBlockStep = Create("block.amethyst_block.step");
    //AMETHYST_CLUSTER_BREAK block.amethyst_cluster.break
    public static readonly SoundEvent AmethystClusterBreak = Create("block.amethyst_cluster.break");
    //AMETHYST_CLUSTER_FALL block.amethyst_cluster.fall
    public static readonly SoundEvent AmethystClusterFall = Create("block.amethyst_cluster.fall");
    //AMETHYST_CLUSTER_HIT block.amethyst_cluster.hit
    public static readonly SoundEvent AmethystClusterHit = Create("block.amethyst_cluster.hit");
    //AMETHYST_CLUSTER_PLACE block.amethyst_cluster.place
    public static readonly SoundEvent AmethystClusterPlace = Create("block.amethyst_cluster.place");
    //AMETHYST_CLUSTER_STEP block.amethyst_cluster.step
    public static readonly SoundEvent AmethystClusterStep = Create("block.amethyst_cluster.step");
    //ANCIENT_DEBRIS_BREAK block.ancient_debris.break
    public static readonly SoundEvent AncientDebrisBreak = Create("block.ancient_debris.break");
    //ANCIENT_DEBRIS_FALL block.ancient_debris.fall
    public static readonly SoundEvent AncientDebrisFall = Create("block.ancient_debris.fall");
    //ANCIENT_DEBRIS_HIT block.ancient_debris.hit
    public static readonly SoundEvent AncientDebrisHit = Create("block.ancient_debris.hit");
    //ANCIENT_DEBRIS_PLACE block.ancient_debris.place
    public static readonly SoundEvent AncientDebrisPlace = Create("block.ancient_debris.place");
    //ANCIENT_DEBRIS_STEP block.ancient_debris.step
    public static readonly SoundEvent AncientDebrisStep = Create("block.ancient_debris.step");
    //ANVIL_BREAK block.anvil.break
    public static readonly SoundEvent AnvilBreak = Create("block.anvil.break");
    //ANVIL_FALL block.anvil.fall
    public static readonly SoundEvent AnvilFall = Create("block.anvil.fall");
    //ANVIL_HIT block.anvil.hit
    public static readonly SoundEvent AnvilHit = Create("block.anvil.hit");
    //ANVIL_PLACE block.anvil.place
    public static readonly SoundEvent AnvilPlace = Create("block.anvil.place");
    //ANVIL_STEP block.anvil.step
    public static readonly SoundEvent AnvilStep = Create("block.anvil.step");
    //AZALEA_BREAK block.azalea.break
    public static readonly SoundEvent AzaleaBreak = Create("block.azalea.break");
    //AZALEA_FALL block.azalea.fall
    public static readonly SoundEvent AzaleaFall = Create("block.azalea.fall");
    //AZALEA_HIT block.azalea.hit
    public static readonly SoundEvent AzaleaHit = Create("block.azalea.hit");
    //AZALEA_LEAVES_BREAK block.azalea_leaves.break
    public static readonly SoundEvent AzaleaLeavesBreak = Create("block.azalea_leaves.break");
    //AZALEA_LEAVES_FALL block.azalea_leaves.fall
    public static readonly SoundEvent AzaleaLeavesFall = Create("block.azalea_leaves.fall");
    //AZALEA_LEAVES_HIT block.azalea_leaves.hit
    public static readonly SoundEvent AzaleaLeavesHit = Create("block.azalea_leaves.hit");
    //AZALEA_LEAVES_PLACE block.azalea_leaves.place
    public static readonly SoundEvent AzaleaLeavesPlace = Create("block.azalea_leaves.place");
    //AZALEA_LEAVES_STEP block.azalea_leaves.step
    public static readonly SoundEvent AzaleaLeavesStep = Create("block.azalea_leaves.step");
    //AZALEA_PLACE block.azalea.place
    public static readonly SoundEvent AzaleaPlace = Create("block.azalea.place");
    //AZALEA_STEP block.azalea.step
    public static readonly SoundEvent AzaleaStep = Create("block.azalea.step");
    //BAMBOO_BREAK block.bamboo.break
    public static readonly SoundEvent BambooBreak = Create("block.bamboo.break");
    //BAMBOO_FALL block.bamboo.fall
    public static readonly SoundEvent BambooFall = Create("block.bamboo.fall");
    //BAMBOO_HIT block.bamboo.hit
    public static readonly SoundEvent BambooHit = Create("block.bamboo.hit");
    //BAMBOO_PLACE block.bamboo.place
    public static readonly SoundEvent BambooPlace = Create("block.bamboo.place");
    //BAMBOO_SAPLING_BREAK block.bamboo_sapling.break
    public static readonly SoundEvent BambooSaplingBreak = Create("block.bamboo_sapling.break");
    //BAMBOO_SAPLING_HIT block.bamboo_sapling.hit
    public static readonly SoundEvent BambooSaplingHit = Create("block.bamboo_sapling.hit");
    //BAMBOO_SAPLING_PLACE block.bamboo_sapling.place
    public static readonly SoundEvent BambooSaplingPlace = Create("block.bamboo_sapling.place");
    //BAMBOO_STEP block.bamboo.step
    public static readonly SoundEvent BambooStep = Create("block.bamboo.step");
    //BAMBOO_WOOD_BREAK block.bamboo_wood.break
    public static readonly SoundEvent BambooWoodBreak = Create("block.bamboo_wood.break");
    //BAMBOO_WOOD_FALL block.bamboo_wood.fall
    public static readonly SoundEvent BambooWoodFall = Create("block.bamboo_wood.fall");
    //BAMBOO_WOOD_HANGING_SIGN_BREAK block.bamboo_wood_hanging_sign.break
    public static readonly SoundEvent BambooWoodHangingSignBreak = Create("block.bamboo_wood_hanging_sign.break");
    //BAMBOO_WOOD_HANGING_SIGN_FALL block.bamboo_wood_hanging_sign.fall
    public static readonly SoundEvent BambooWoodHangingSignFall = Create("block.bamboo_wood_hanging_sign.fall");
    //BAMBOO_WOOD_HANGING_SIGN_HIT block.bamboo_wood_hanging_sign.hit
    public static readonly SoundEvent BambooWoodHangingSignHit = Create("block.bamboo_wood_hanging_sign.hit");
    //BAMBOO_WOOD_HANGING_SIGN_PLACE block.bamboo_wood_hanging_sign.place
    public static readonly SoundEvent BambooWoodHangingSignPlace = Create("block.bamboo_wood_hanging_sign.place");
    //BAMBOO_WOOD_HANGING_SIGN_STEP block.bamboo_wood_hanging_sign.step
    public static readonly SoundEvent BambooWoodHangingSignStep = Create("block.bamboo_wood_hanging_sign.step");
    //BAMBOO_WOOD_HIT block.bamboo_wood.hit
    public static readonly SoundEvent BambooWoodHit = Create("block.bamboo_wood.hit");
    //BAMBOO_WOOD_PLACE block.bamboo_wood.place
    public static readonly SoundEvent BambooWoodPlace = Create("block.bamboo_wood.place");
    //BAMBOO_WOOD_STEP block.bamboo_wood.step
    public static readonly SoundEvent BambooWoodStep = Create("block.bamboo_wood.step");
    //BASALT_BREAK block.basalt.break
    public static readonly SoundEvent BasaltBreak = Create("block.basalt.break");
    //BASALT_FALL block.basalt.fall
    public static readonly SoundEvent BasaltFall = Create("block.basalt.fall");
    //BASALT_HIT block.basalt.hit
    public static readonly SoundEvent BasaltHit = Create("block.basalt.hit");
    //BASALT_PLACE block.basalt.place
    public static readonly SoundEvent BasaltPlace = Create("block.basalt.place");
    //BASALT_STEP block.basalt.step
    public static readonly SoundEvent BasaltStep = Create("block.basalt.step");
    //BIG_DRIPLEAF_BREAK block.big_dripleaf.break
    public static readonly SoundEvent BigDripleafBreak = Create("block.big_dripleaf.break");
    //BIG_DRIPLEAF_FALL block.big_dripleaf.fall
    public static readonly SoundEvent BigDripleafFall = Create("block.big_dripleaf.fall");
    //BIG_DRIPLEAF_HIT block.big_dripleaf.hit
    public static readonly SoundEvent BigDripleafHit = Create("block.big_dripleaf.hit");
    //BIG_DRIPLEAF_PLACE block.big_dripleaf.place
    public static readonly SoundEvent BigDripleafPlace = Create("block.big_dripleaf.place");
    //BIG_DRIPLEAF_STEP block.big_dripleaf.step
    public static readonly SoundEvent BigDripleafStep = Create("block.big_dripleaf.step");
    //BONE_BLOCK_BREAK block.bone_block.break
    public static readonly SoundEvent BoneBlockBreak = Create("block.bone_block.break");
    //BONE_BLOCK_FALL block.bone_block.fall
    public static readonly SoundEvent BoneBlockFall = Create("block.bone_block.fall");
    //BONE_BLOCK_HIT block.bone_block.hit
    public static readonly SoundEvent BoneBlockHit = Create("block.bone_block.hit");
    //BONE_BLOCK_PLACE block.bone_block.place
    public static readonly SoundEvent BoneBlockPlace = Create("block.bone_block.place");
    //BONE_BLOCK_STEP block.bone_block.step
    public static readonly SoundEvent BoneBlockStep = Create("block.bone_block.step");
    //CACTUS_FLOWER_BREAK block.cactus_flower.break
    public static readonly SoundEvent CactusFlowerBreak = Create("block.cactus_flower.break");
    //CACTUS_FLOWER_PLACE block.cactus_flower.place
    public static readonly SoundEvent CactusFlowerPlace = Create("block.cactus_flower.place");
    //CALCITE_BREAK block.calcite.break
    public static readonly SoundEvent CalciteBreak = Create("block.calcite.break");
    //CALCITE_FALL block.calcite.fall
    public static readonly SoundEvent CalciteFall = Create("block.calcite.fall");
    //CALCITE_HIT block.calcite.hit
    public static readonly SoundEvent CalciteHit = Create("block.calcite.hit");
    //CALCITE_PLACE block.calcite.place
    public static readonly SoundEvent CalcitePlace = Create("block.calcite.place");
    //CALCITE_STEP block.calcite.step
    public static readonly SoundEvent CalciteStep = Create("block.calcite.step");
    //CANDLE_BREAK block.candle.break
    public static readonly SoundEvent CandleBreak = Create("block.candle.break");
    //CANDLE_FALL block.candle.fall
    public static readonly SoundEvent CandleFall = Create("block.candle.fall");
    //CANDLE_HIT block.candle.hit
    public static readonly SoundEvent CandleHit = Create("block.candle.hit");
    //CANDLE_PLACE block.candle.place
    public static readonly SoundEvent CandlePlace = Create("block.candle.place");
    //CANDLE_STEP block.candle.step
    public static readonly SoundEvent CandleStep = Create("block.candle.step");
    //CAVE_VINES_BREAK block.cave_vines.break
    public static readonly SoundEvent CaveVinesBreak = Create("block.cave_vines.break");
    //CAVE_VINES_FALL block.cave_vines.fall
    public static readonly SoundEvent CaveVinesFall = Create("block.cave_vines.fall");
    //CAVE_VINES_HIT block.cave_vines.hit
    public static readonly SoundEvent CaveVinesHit = Create("block.cave_vines.hit");
    //CAVE_VINES_PLACE block.cave_vines.place
    public static readonly SoundEvent CaveVinesPlace = Create("block.cave_vines.place");
    //CAVE_VINES_STEP block.cave_vines.step
    public static readonly SoundEvent CaveVinesStep = Create("block.cave_vines.step");
    //CHAIN_BREAK block.chain.break
    public static readonly SoundEvent ChainBreak = Create("block.chain.break");
    //CHAIN_FALL block.chain.fall
    public static readonly SoundEvent ChainFall = Create("block.chain.fall");
    //CHAIN_HIT block.chain.hit
    public static readonly SoundEvent ChainHit = Create("block.chain.hit");
    //CHAIN_PLACE block.chain.place
    public static readonly SoundEvent ChainPlace = Create("block.chain.place");
    //CHAIN_STEP block.chain.step
    public static readonly SoundEvent ChainStep = Create("block.chain.step");
    //CHERRY_LEAVES_BREAK block.cherry_leaves.break
    public static readonly SoundEvent CherryLeavesBreak = Create("block.cherry_leaves.break");
    //CHERRY_LEAVES_FALL block.cherry_leaves.fall
    public static readonly SoundEvent CherryLeavesFall = Create("block.cherry_leaves.fall");
    //CHERRY_LEAVES_HIT block.cherry_leaves.hit
    public static readonly SoundEvent CherryLeavesHit = Create("block.cherry_leaves.hit");
    //CHERRY_LEAVES_PLACE block.cherry_leaves.place
    public static readonly SoundEvent CherryLeavesPlace = Create("block.cherry_leaves.place");
    //CHERRY_LEAVES_STEP block.cherry_leaves.step
    public static readonly SoundEvent CherryLeavesStep = Create("block.cherry_leaves.step");
    //CHERRY_SAPLING_BREAK block.cherry_sapling.break
    public static readonly SoundEvent CherrySaplingBreak = Create("block.cherry_sapling.break");
    //CHERRY_SAPLING_FALL block.cherry_sapling.fall
    public static readonly SoundEvent CherrySaplingFall = Create("block.cherry_sapling.fall");
    //CHERRY_SAPLING_HIT block.cherry_sapling.hit
    public static readonly SoundEvent CherrySaplingHit = Create("block.cherry_sapling.hit");
    //CHERRY_SAPLING_PLACE block.cherry_sapling.place
    public static readonly SoundEvent CherrySaplingPlace = Create("block.cherry_sapling.place");
    //CHERRY_SAPLING_STEP block.cherry_sapling.step
    public static readonly SoundEvent CherrySaplingStep = Create("block.cherry_sapling.step");
    //CHERRY_WOOD_BREAK block.cherry_wood.break
    public static readonly SoundEvent CherryWoodBreak = Create("block.cherry_wood.break");
    //CHERRY_WOOD_FALL block.cherry_wood.fall
    public static readonly SoundEvent CherryWoodFall = Create("block.cherry_wood.fall");
    //CHERRY_WOOD_HANGING_SIGN_BREAK block.cherry_wood_hanging_sign.break
    public static readonly SoundEvent CherryWoodHangingSignBreak = Create("block.cherry_wood_hanging_sign.break");
    //CHERRY_WOOD_HANGING_SIGN_FALL block.cherry_wood_hanging_sign.fall
    public static readonly SoundEvent CherryWoodHangingSignFall = Create("block.cherry_wood_hanging_sign.fall");
    //CHERRY_WOOD_HANGING_SIGN_HIT block.cherry_wood_hanging_sign.hit
    public static readonly SoundEvent CherryWoodHangingSignHit = Create("block.cherry_wood_hanging_sign.hit");
    //CHERRY_WOOD_HANGING_SIGN_PLACE block.cherry_wood_hanging_sign.place
    public static readonly SoundEvent CherryWoodHangingSignPlace = Create("block.cherry_wood_hanging_sign.place");
    //CHERRY_WOOD_HANGING_SIGN_STEP block.cherry_wood_hanging_sign.step
    public static readonly SoundEvent CherryWoodHangingSignStep = Create("block.cherry_wood_hanging_sign.step");
    //CHERRY_WOOD_HIT block.cherry_wood.hit
    public static readonly SoundEvent CherryWoodHit = Create("block.cherry_wood.hit");
    //CHERRY_WOOD_PLACE block.cherry_wood.place
    public static readonly SoundEvent CherryWoodPlace = Create("block.cherry_wood.place");
    //CHERRY_WOOD_STEP block.cherry_wood.step
    public static readonly SoundEvent CherryWoodStep = Create("block.cherry_wood.step");
    //CHISELED_BOOKSHELF_BREAK block.chiseled_bookshelf.break
    public static readonly SoundEvent ChiseledBookshelfBreak = Create("block.chiseled_bookshelf.break");
    //CHISELED_BOOKSHELF_FALL block.chiseled_bookshelf.fall
    public static readonly SoundEvent ChiseledBookshelfFall = Create("block.chiseled_bookshelf.fall");
    //CHISELED_BOOKSHELF_HIT block.chiseled_bookshelf.hit
    public static readonly SoundEvent ChiseledBookshelfHit = Create("block.chiseled_bookshelf.hit");
    //CHISELED_BOOKSHELF_PLACE block.chiseled_bookshelf.place
    public static readonly SoundEvent ChiseledBookshelfPlace = Create("block.chiseled_bookshelf.place");
    //CHISELED_BOOKSHELF_STEP block.chiseled_bookshelf.step
    public static readonly SoundEvent ChiseledBookshelfStep = Create("block.chiseled_bookshelf.step");
    //CINNABAR_BREAK block.cinnabar.break
    public static readonly SoundEvent CinnabarBreak = Create("block.cinnabar.break");
    //CINNABAR_FALL block.cinnabar.fall
    public static readonly SoundEvent CinnabarFall = Create("block.cinnabar.fall");
    //CINNABAR_HIT block.cinnabar.hit
    public static readonly SoundEvent CinnabarHit = Create("block.cinnabar.hit");
    //CINNABAR_PLACE block.cinnabar.place
    public static readonly SoundEvent CinnabarPlace = Create("block.cinnabar.place");
    //CINNABAR_STEP block.cinnabar.step
    public static readonly SoundEvent CinnabarStep = Create("block.cinnabar.step");
    //COBWEB_BREAK block.cobweb.break
    public static readonly SoundEvent CobwebBreak = Create("block.cobweb.break");
    //COBWEB_FALL block.cobweb.fall
    public static readonly SoundEvent CobwebFall = Create("block.cobweb.fall");
    //COBWEB_HIT block.cobweb.hit
    public static readonly SoundEvent CobwebHit = Create("block.cobweb.hit");
    //COBWEB_PLACE block.cobweb.place
    public static readonly SoundEvent CobwebPlace = Create("block.cobweb.place");
    //COBWEB_STEP block.cobweb.step
    public static readonly SoundEvent CobwebStep = Create("block.cobweb.step");
    //COPPER_BREAK block.copper.break
    public static readonly SoundEvent CopperBreak = Create("block.copper.break");
    //COPPER_BULB_BREAK block.copper_bulb.break
    public static readonly SoundEvent CopperBulbBreak = Create("block.copper_bulb.break");
    //COPPER_BULB_FALL block.copper_bulb.fall
    public static readonly SoundEvent CopperBulbFall = Create("block.copper_bulb.fall");
    //COPPER_BULB_HIT block.copper_bulb.hit
    public static readonly SoundEvent CopperBulbHit = Create("block.copper_bulb.hit");
    //COPPER_BULB_PLACE block.copper_bulb.place
    public static readonly SoundEvent CopperBulbPlace = Create("block.copper_bulb.place");
    //COPPER_BULB_STEP block.copper_bulb.step
    public static readonly SoundEvent CopperBulbStep = Create("block.copper_bulb.step");
    //COPPER_FALL block.copper.fall
    public static readonly SoundEvent CopperFall = Create("block.copper.fall");
    //COPPER_GOLEM_STATUE_BREAK block.copper_golem_statue.break
    public static readonly SoundEvent CopperGolemStatueBreak = Create("block.copper_golem_statue.break");
    //COPPER_GOLEM_STATUE_FALL block.copper_golem_statue.fall
    public static readonly SoundEvent CopperGolemStatueFall = Create("block.copper_golem_statue.fall");
    //COPPER_GOLEM_STATUE_HIT block.copper_golem_statue.hit
    public static readonly SoundEvent CopperGolemStatueHit = Create("block.copper_golem_statue.hit");
    //COPPER_GOLEM_STATUE_PLACE block.copper_golem_statue.place
    public static readonly SoundEvent CopperGolemStatuePlace = Create("block.copper_golem_statue.place");
    //COPPER_GOLEM_STATUE_STEP block.copper_golem_statue.step
    public static readonly SoundEvent CopperGolemStatueStep = Create("block.copper_golem_statue.step");
    //COPPER_GRATE_BREAK block.copper_grate.break
    public static readonly SoundEvent CopperGrateBreak = Create("block.copper_grate.break");
    //COPPER_GRATE_FALL block.copper_grate.fall
    public static readonly SoundEvent CopperGrateFall = Create("block.copper_grate.fall");
    //COPPER_GRATE_HIT block.copper_grate.hit
    public static readonly SoundEvent CopperGrateHit = Create("block.copper_grate.hit");
    //COPPER_GRATE_PLACE block.copper_grate.place
    public static readonly SoundEvent CopperGratePlace = Create("block.copper_grate.place");
    //COPPER_GRATE_STEP block.copper_grate.step
    public static readonly SoundEvent CopperGrateStep = Create("block.copper_grate.step");
    //COPPER_HIT block.copper.hit
    public static readonly SoundEvent CopperHit = Create("block.copper.hit");
    //COPPER_PLACE block.copper.place
    public static readonly SoundEvent CopperPlace = Create("block.copper.place");
    //COPPER_STEP block.copper.step
    public static readonly SoundEvent CopperStep = Create("block.copper.step");
    //CORAL_BLOCK_BREAK block.coral_block.break
    public static readonly SoundEvent CoralBlockBreak = Create("block.coral_block.break");
    //CORAL_BLOCK_FALL block.coral_block.fall
    public static readonly SoundEvent CoralBlockFall = Create("block.coral_block.fall");
    //CORAL_BLOCK_HIT block.coral_block.hit
    public static readonly SoundEvent CoralBlockHit = Create("block.coral_block.hit");
    //CORAL_BLOCK_PLACE block.coral_block.place
    public static readonly SoundEvent CoralBlockPlace = Create("block.coral_block.place");
    //CORAL_BLOCK_STEP block.coral_block.step
    public static readonly SoundEvent CoralBlockStep = Create("block.coral_block.step");
    //CREAKING_HEART_BREAK block.creaking_heart.break
    public static readonly SoundEvent CreakingHeartBreak = Create("block.creaking_heart.break");
    //CREAKING_HEART_FALL block.creaking_heart.fall
    public static readonly SoundEvent CreakingHeartFall = Create("block.creaking_heart.fall");
    //CREAKING_HEART_HIT block.creaking_heart.hit
    public static readonly SoundEvent CreakingHeartHit = Create("block.creaking_heart.hit");
    //CREAKING_HEART_PLACE block.creaking_heart.place
    public static readonly SoundEvent CreakingHeartPlace = Create("block.creaking_heart.place");
    //CREAKING_HEART_STEP block.creaking_heart.step
    public static readonly SoundEvent CreakingHeartStep = Create("block.creaking_heart.step");
    //CROP_BREAK block.crop.break
    public static readonly SoundEvent CropBreak = Create("block.crop.break");
    //CROP_PLANTED item.crop.plant
    public static readonly SoundEvent CropPlanted = Create("item.crop.plant");
    //CONDUIT_ACTIVATE block.conduit.activate
    public static readonly SoundEvent ConduitActivate = Create("block.conduit.activate");
    //CONDUIT_AMBIENT block.conduit.ambient
    public static readonly SoundEvent ConduitAmbient = Create("block.conduit.ambient");
    //CONDUIT_AMBIENT_SHORT block.conduit.ambient.short
    public static readonly SoundEvent ConduitAmbientShort = Create("block.conduit.ambient.short");
    //CONDUIT_ATTACK_TARGET block.conduit.attack.target
    public static readonly SoundEvent ConduitAttackTarget = Create("block.conduit.attack.target");
    //CONDUIT_DEACTIVATE block.conduit.deactivate
    public static readonly SoundEvent ConduitDeactivate = Create("block.conduit.deactivate");
    //DECORATED_POT_BREAK block.decorated_pot.break
    public static readonly SoundEvent DecoratedPotBreak = Create("block.decorated_pot.break");
    //DECORATED_POT_INSERT block.decorated_pot.insert
    public static readonly SoundEvent DecoratedPotInsert = Create("block.decorated_pot.insert");
    //DECORATED_POT_INSERT_FAIL block.decorated_pot.insert_fail
    public static readonly SoundEvent DecoratedPotInsertFail = Create("block.decorated_pot.insert_fail");
    //DECORATED_POT_FALL block.decorated_pot.fall
    public static readonly SoundEvent DecoratedPotFall = Create("block.decorated_pot.fall");
    //DECORATED_POT_HIT block.decorated_pot.hit
    public static readonly SoundEvent DecoratedPotHit = Create("block.decorated_pot.hit");
    //DECORATED_POT_PLACE block.decorated_pot.place
    public static readonly SoundEvent DecoratedPotPlace = Create("block.decorated_pot.place");
    //DECORATED_POT_SHATTER block.decorated_pot.shatter
    public static readonly SoundEvent DecoratedPotShatter = Create("block.decorated_pot.shatter");
    //DECORATED_POT_STEP block.decorated_pot.step
    public static readonly SoundEvent DecoratedPotStep = Create("block.decorated_pot.step");
    //DEEPSLATE_BREAK block.deepslate.break
    public static readonly SoundEvent DeepslateBreak = Create("block.deepslate.break");
    //DEEPSLATE_BRICKS_BREAK block.deepslate_bricks.break
    public static readonly SoundEvent DeepslateBricksBreak = Create("block.deepslate_bricks.break");
    //DEEPSLATE_BRICKS_FALL block.deepslate_bricks.fall
    public static readonly SoundEvent DeepslateBricksFall = Create("block.deepslate_bricks.fall");
    //DEEPSLATE_BRICKS_HIT block.deepslate_bricks.hit
    public static readonly SoundEvent DeepslateBricksHit = Create("block.deepslate_bricks.hit");
    //DEEPSLATE_BRICKS_PLACE block.deepslate_bricks.place
    public static readonly SoundEvent DeepslateBricksPlace = Create("block.deepslate_bricks.place");
    //DEEPSLATE_BRICKS_STEP block.deepslate_bricks.step
    public static readonly SoundEvent DeepslateBricksStep = Create("block.deepslate_bricks.step");
    //DEEPSLATE_FALL block.deepslate.fall
    public static readonly SoundEvent DeepslateFall = Create("block.deepslate.fall");
    //DEEPSLATE_HIT block.deepslate.hit
    public static readonly SoundEvent DeepslateHit = Create("block.deepslate.hit");
    //DEEPSLATE_PLACE block.deepslate.place
    public static readonly SoundEvent DeepslatePlace = Create("block.deepslate.place");
    //DEEPSLATE_STEP block.deepslate.step
    public static readonly SoundEvent DeepslateStep = Create("block.deepslate.step");
    //DEEPSLATE_TILES_BREAK block.deepslate_tiles.break
    public static readonly SoundEvent DeepslateTilesBreak = Create("block.deepslate_tiles.break");
    //DEEPSLATE_TILES_FALL block.deepslate_tiles.fall
    public static readonly SoundEvent DeepslateTilesFall = Create("block.deepslate_tiles.fall");
    //DEEPSLATE_TILES_HIT block.deepslate_tiles.hit
    public static readonly SoundEvent DeepslateTilesHit = Create("block.deepslate_tiles.hit");
    //DEEPSLATE_TILES_PLACE block.deepslate_tiles.place
    public static readonly SoundEvent DeepslateTilesPlace = Create("block.deepslate_tiles.place");
    //DEEPSLATE_TILES_STEP block.deepslate_tiles.step
    public static readonly SoundEvent DeepslateTilesStep = Create("block.deepslate_tiles.step");
    //DRIED_GHAST_BREAK block.dried_ghast.break
    public static readonly SoundEvent DriedGhastBreak = Create("block.dried_ghast.break");
    //DRIED_GHAST_FALL block.dried_ghast.fall
    public static readonly SoundEvent DriedGhastFall = Create("block.dried_ghast.fall");
    //DRIED_GHAST_STEP block.dried_ghast.step
    public static readonly SoundEvent DriedGhastStep = Create("block.dried_ghast.step");
    //DRIPSTONE_BLOCK_BREAK block.dripstone_block.break
    public static readonly SoundEvent DripstoneBlockBreak = Create("block.dripstone_block.break");
    //DRIPSTONE_BLOCK_FALL block.dripstone_block.fall
    public static readonly SoundEvent DripstoneBlockFall = Create("block.dripstone_block.fall");
    //DRIPSTONE_BLOCK_HIT block.dripstone_block.hit
    public static readonly SoundEvent DripstoneBlockHit = Create("block.dripstone_block.hit");
    //DRIPSTONE_BLOCK_PLACE block.dripstone_block.place
    public static readonly SoundEvent DripstoneBlockPlace = Create("block.dripstone_block.place");
    //DRIPSTONE_BLOCK_STEP block.dripstone_block.step
    public static readonly SoundEvent DripstoneBlockStep = Create("block.dripstone_block.step");
    //EMPTY intentionally_empty
    public static readonly SoundEvent Empty = Create("intentionally_empty");
    //FLOWERING_AZALEA_BREAK block.flowering_azalea.break
    public static readonly SoundEvent FloweringAzaleaBreak = Create("block.flowering_azalea.break");
    //FLOWERING_AZALEA_FALL block.flowering_azalea.fall
    public static readonly SoundEvent FloweringAzaleaFall = Create("block.flowering_azalea.fall");
    //FLOWERING_AZALEA_HIT block.flowering_azalea.hit
    public static readonly SoundEvent FloweringAzaleaHit = Create("block.flowering_azalea.hit");
    //FLOWERING_AZALEA_PLACE block.flowering_azalea.place
    public static readonly SoundEvent FloweringAzaleaPlace = Create("block.flowering_azalea.place");
    //FLOWERING_AZALEA_STEP block.flowering_azalea.step
    public static readonly SoundEvent FloweringAzaleaStep = Create("block.flowering_azalea.step");
    //FROGLIGHT_BREAK block.froglight.break
    public static readonly SoundEvent FroglightBreak = Create("block.froglight.break");
    //FROGLIGHT_FALL block.froglight.fall
    public static readonly SoundEvent FroglightFall = Create("block.froglight.fall");
    //FROGLIGHT_HIT block.froglight.hit
    public static readonly SoundEvent FroglightHit = Create("block.froglight.hit");
    //FROGLIGHT_PLACE block.froglight.place
    public static readonly SoundEvent FroglightPlace = Create("block.froglight.place");
    //FROGLIGHT_STEP block.froglight.step
    public static readonly SoundEvent FroglightStep = Create("block.froglight.step");
    //FROGSPAWNSTEP block.frogspawn.step
    public static readonly SoundEvent Frogspawnstep = Create("block.frogspawn.step");
    //FROGSPAWN_BREAK block.frogspawn.break
    public static readonly SoundEvent FrogspawnBreak = Create("block.frogspawn.break");
    //FROGSPAWN_FALL block.frogspawn.fall
    public static readonly SoundEvent FrogspawnFall = Create("block.frogspawn.fall");
    //FROGSPAWN_HIT block.frogspawn.hit
    public static readonly SoundEvent FrogspawnHit = Create("block.frogspawn.hit");
    //FROGSPAWN_PLACE block.frogspawn.place
    public static readonly SoundEvent FrogspawnPlace = Create("block.frogspawn.place");
    //FUNGUS_BREAK block.fungus.break
    public static readonly SoundEvent FungusBreak = Create("block.fungus.break");
    //FUNGUS_FALL block.fungus.fall
    public static readonly SoundEvent FungusFall = Create("block.fungus.fall");
    //FUNGUS_HIT block.fungus.hit
    public static readonly SoundEvent FungusHit = Create("block.fungus.hit");
    //FUNGUS_PLACE block.fungus.place
    public static readonly SoundEvent FungusPlace = Create("block.fungus.place");
    //FUNGUS_STEP block.fungus.step
    public static readonly SoundEvent FungusStep = Create("block.fungus.step");
    //GILDED_BLACKSTONE_BREAK block.gilded_blackstone.break
    public static readonly SoundEvent GildedBlackstoneBreak = Create("block.gilded_blackstone.break");
    //GILDED_BLACKSTONE_FALL block.gilded_blackstone.fall
    public static readonly SoundEvent GildedBlackstoneFall = Create("block.gilded_blackstone.fall");
    //GILDED_BLACKSTONE_HIT block.gilded_blackstone.hit
    public static readonly SoundEvent GildedBlackstoneHit = Create("block.gilded_blackstone.hit");
    //GILDED_BLACKSTONE_PLACE block.gilded_blackstone.place
    public static readonly SoundEvent GildedBlackstonePlace = Create("block.gilded_blackstone.place");
    //GILDED_BLACKSTONE_STEP block.gilded_blackstone.step
    public static readonly SoundEvent GildedBlackstoneStep = Create("block.gilded_blackstone.step");
    //GLASS_BREAK block.glass.break
    public static readonly SoundEvent GlassBreak = Create("block.glass.break");
    //GLASS_FALL block.glass.fall
    public static readonly SoundEvent GlassFall = Create("block.glass.fall");
    //GLASS_HIT block.glass.hit
    public static readonly SoundEvent GlassHit = Create("block.glass.hit");
    //GLASS_PLACE block.glass.place
    public static readonly SoundEvent GlassPlace = Create("block.glass.place");
    //GLASS_STEP block.glass.step
    public static readonly SoundEvent GlassStep = Create("block.glass.step");
    //GRASS_BREAK block.grass.break
    public static readonly SoundEvent GrassBreak = Create("block.grass.break");
    //GRASS_FALL block.grass.fall
    public static readonly SoundEvent GrassFall = Create("block.grass.fall");
    //GRASS_HIT block.grass.hit
    public static readonly SoundEvent GrassHit = Create("block.grass.hit");
    //GRASS_PLACE block.grass.place
    public static readonly SoundEvent GrassPlace = Create("block.grass.place");
    //GRASS_STEP block.grass.step
    public static readonly SoundEvent GrassStep = Create("block.grass.step");
    //GRAVEL_BREAK block.gravel.break
    public static readonly SoundEvent GravelBreak = Create("block.gravel.break");
    //GRAVEL_FALL block.gravel.fall
    public static readonly SoundEvent GravelFall = Create("block.gravel.fall");
    //GRAVEL_HIT block.gravel.hit
    public static readonly SoundEvent GravelHit = Create("block.gravel.hit");
    //GRAVEL_PLACE block.gravel.place
    public static readonly SoundEvent GravelPlace = Create("block.gravel.place");
    //GRAVEL_STEP block.gravel.step
    public static readonly SoundEvent GravelStep = Create("block.gravel.step");
    //HANGING_ROOTS_BREAK block.hanging_roots.break
    public static readonly SoundEvent HangingRootsBreak = Create("block.hanging_roots.break");
    //HANGING_ROOTS_FALL block.hanging_roots.fall
    public static readonly SoundEvent HangingRootsFall = Create("block.hanging_roots.fall");
    //HANGING_ROOTS_HIT block.hanging_roots.hit
    public static readonly SoundEvent HangingRootsHit = Create("block.hanging_roots.hit");
    //HANGING_ROOTS_PLACE block.hanging_roots.place
    public static readonly SoundEvent HangingRootsPlace = Create("block.hanging_roots.place");
    //HANGING_ROOTS_STEP block.hanging_roots.step
    public static readonly SoundEvent HangingRootsStep = Create("block.hanging_roots.step");
    //HANGING_SIGN_BREAK block.hanging_sign.break
    public static readonly SoundEvent HangingSignBreak = Create("block.hanging_sign.break");
    //HANGING_SIGN_FALL block.hanging_sign.fall
    public static readonly SoundEvent HangingSignFall = Create("block.hanging_sign.fall");
    //HANGING_SIGN_HIT block.hanging_sign.hit
    public static readonly SoundEvent HangingSignHit = Create("block.hanging_sign.hit");
    //HANGING_SIGN_PLACE block.hanging_sign.place
    public static readonly SoundEvent HangingSignPlace = Create("block.hanging_sign.place");
    //HANGING_SIGN_STEP block.hanging_sign.step
    public static readonly SoundEvent HangingSignStep = Create("block.hanging_sign.step");
    //HEAVY_CORE_BREAK block.heavy_core.break
    public static readonly SoundEvent HeavyCoreBreak = Create("block.heavy_core.break");
    //HEAVY_CORE_FALL block.heavy_core.fall
    public static readonly SoundEvent HeavyCoreFall = Create("block.heavy_core.fall");
    //HEAVY_CORE_HIT block.heavy_core.hit
    public static readonly SoundEvent HeavyCoreHit = Create("block.heavy_core.hit");
    //HEAVY_CORE_PLACE block.heavy_core.place
    public static readonly SoundEvent HeavyCorePlace = Create("block.heavy_core.place");
    //HEAVY_CORE_STEP block.heavy_core.step
    public static readonly SoundEvent HeavyCoreStep = Create("block.heavy_core.step");
    //HONEY_BLOCK_BREAK block.honey_block.break
    public static readonly SoundEvent HoneyBlockBreak = Create("block.honey_block.break");
    //HONEY_BLOCK_FALL block.honey_block.fall
    public static readonly SoundEvent HoneyBlockFall = Create("block.honey_block.fall");
    //HONEY_BLOCK_HIT block.honey_block.hit
    public static readonly SoundEvent HoneyBlockHit = Create("block.honey_block.hit");
    //HONEY_BLOCK_PLACE block.honey_block.place
    public static readonly SoundEvent HoneyBlockPlace = Create("block.honey_block.place");
    //HONEY_BLOCK_STEP block.honey_block.step
    public static readonly SoundEvent HoneyBlockStep = Create("block.honey_block.step");
    //IRON_BREAK block.iron.break
    public static readonly SoundEvent IronBreak = Create("block.iron.break");
    //IRON_FALL block.iron.fall
    public static readonly SoundEvent IronFall = Create("block.iron.fall");
    //IRON_HIT block.iron.hit
    public static readonly SoundEvent IronHit = Create("block.iron.hit");
    //IRON_PLACE block.iron.place
    public static readonly SoundEvent IronPlace = Create("block.iron.place");
    //IRON_STEP block.iron.step
    public static readonly SoundEvent IronStep = Create("block.iron.step");
    //LADDER_BREAK block.ladder.break
    public static readonly SoundEvent LadderBreak = Create("block.ladder.break");
    //LADDER_FALL block.ladder.fall
    public static readonly SoundEvent LadderFall = Create("block.ladder.fall");
    //LADDER_HIT block.ladder.hit
    public static readonly SoundEvent LadderHit = Create("block.ladder.hit");
    //LADDER_PLACE block.ladder.place
    public static readonly SoundEvent LadderPlace = Create("block.ladder.place");
    //LADDER_STEP block.ladder.step
    public static readonly SoundEvent LadderStep = Create("block.ladder.step");
    //LANTERN_BREAK block.lantern.break
    public static readonly SoundEvent LanternBreak = Create("block.lantern.break");
    //LANTERN_FALL block.lantern.fall
    public static readonly SoundEvent LanternFall = Create("block.lantern.fall");
    //LANTERN_HIT block.lantern.hit
    public static readonly SoundEvent LanternHit = Create("block.lantern.hit");
    //LANTERN_PLACE block.lantern.place
    public static readonly SoundEvent LanternPlace = Create("block.lantern.place");
    //LANTERN_STEP block.lantern.step
    public static readonly SoundEvent LanternStep = Create("block.lantern.step");
    //LARGE_AMETHYST_BUD_BREAK block.large_amethyst_bud.break
    public static readonly SoundEvent LargeAmethystBudBreak = Create("block.large_amethyst_bud.break");
    //LARGE_AMETHYST_BUD_PLACE block.large_amethyst_bud.place
    public static readonly SoundEvent LargeAmethystBudPlace = Create("block.large_amethyst_bud.place");
    //LEAF_LITTER_BREAK block.leaf_litter.break
    public static readonly SoundEvent LeafLitterBreak = Create("block.leaf_litter.break");
    //LEAF_LITTER_FALL block.leaf_litter.fall
    public static readonly SoundEvent LeafLitterFall = Create("block.leaf_litter.fall");
    //LEAF_LITTER_HIT block.leaf_litter.hit
    public static readonly SoundEvent LeafLitterHit = Create("block.leaf_litter.hit");
    //LEAF_LITTER_PLACE block.leaf_litter.place
    public static readonly SoundEvent LeafLitterPlace = Create("block.leaf_litter.place");
    //LEAF_LITTER_STEP block.leaf_litter.step
    public static readonly SoundEvent LeafLitterStep = Create("block.leaf_litter.step");
    //LILY_PAD_PLACE block.lily_pad.place
    public static readonly SoundEvent LilyPadPlace = Create("block.lily_pad.place");
    //LODESTONE_BREAK block.lodestone.break
    public static readonly SoundEvent LodestoneBreak = Create("block.lodestone.break");
    //LODESTONE_FALL block.lodestone.fall
    public static readonly SoundEvent LodestoneFall = Create("block.lodestone.fall");
    //LODESTONE_HIT block.lodestone.hit
    public static readonly SoundEvent LodestoneHit = Create("block.lodestone.hit");
    //LODESTONE_PLACE block.lodestone.place
    public static readonly SoundEvent LodestonePlace = Create("block.lodestone.place");
    //LODESTONE_STEP block.lodestone.step
    public static readonly SoundEvent LodestoneStep = Create("block.lodestone.step");
    //MANGROVE_ROOTS_BREAK block.mangrove_roots.break
    public static readonly SoundEvent MangroveRootsBreak = Create("block.mangrove_roots.break");
    //MANGROVE_ROOTS_FALL block.mangrove_roots.fall
    public static readonly SoundEvent MangroveRootsFall = Create("block.mangrove_roots.fall");
    //MANGROVE_ROOTS_HIT block.mangrove_roots.hit
    public static readonly SoundEvent MangroveRootsHit = Create("block.mangrove_roots.hit");
    //MANGROVE_ROOTS_PLACE block.mangrove_roots.place
    public static readonly SoundEvent MangroveRootsPlace = Create("block.mangrove_roots.place");
    //MANGROVE_ROOTS_STEP block.mangrove_roots.step
    public static readonly SoundEvent MangroveRootsStep = Create("block.mangrove_roots.step");
    //MEDIUM_AMETHYST_BUD_BREAK block.medium_amethyst_bud.break
    public static readonly SoundEvent MediumAmethystBudBreak = Create("block.medium_amethyst_bud.break");
    //MEDIUM_AMETHYST_BUD_PLACE block.medium_amethyst_bud.place
    public static readonly SoundEvent MediumAmethystBudPlace = Create("block.medium_amethyst_bud.place");
    //METAL_BREAK block.metal.break
    public static readonly SoundEvent MetalBreak = Create("block.metal.break");
    //METAL_FALL block.metal.fall
    public static readonly SoundEvent MetalFall = Create("block.metal.fall");
    //METAL_HIT block.metal.hit
    public static readonly SoundEvent MetalHit = Create("block.metal.hit");
    //METAL_PLACE block.metal.place
    public static readonly SoundEvent MetalPlace = Create("block.metal.place");
    //METAL_STEP block.metal.step
    public static readonly SoundEvent MetalStep = Create("block.metal.step");
    //MOSS_BREAK block.moss.break
    public static readonly SoundEvent MossBreak = Create("block.moss.break");
    //MOSS_CARPET_BREAK block.moss_carpet.break
    public static readonly SoundEvent MossCarpetBreak = Create("block.moss_carpet.break");
    //MOSS_CARPET_FALL block.moss_carpet.fall
    public static readonly SoundEvent MossCarpetFall = Create("block.moss_carpet.fall");
    //MOSS_CARPET_HIT block.moss_carpet.hit
    public static readonly SoundEvent MossCarpetHit = Create("block.moss_carpet.hit");
    //MOSS_CARPET_PLACE block.moss_carpet.place
    public static readonly SoundEvent MossCarpetPlace = Create("block.moss_carpet.place");
    //MOSS_CARPET_STEP block.moss_carpet.step
    public static readonly SoundEvent MossCarpetStep = Create("block.moss_carpet.step");
    //MOSS_FALL block.moss.fall
    public static readonly SoundEvent MossFall = Create("block.moss.fall");
    //MOSS_HIT block.moss.hit
    public static readonly SoundEvent MossHit = Create("block.moss.hit");
    //MOSS_PLACE block.moss.place
    public static readonly SoundEvent MossPlace = Create("block.moss.place");
    //MOSS_STEP block.moss.step
    public static readonly SoundEvent MossStep = Create("block.moss.step");
    //MUDDY_MANGROVE_ROOTS_BREAK block.muddy_mangrove_roots.break
    public static readonly SoundEvent MuddyMangroveRootsBreak = Create("block.muddy_mangrove_roots.break");
    //MUDDY_MANGROVE_ROOTS_FALL block.muddy_mangrove_roots.fall
    public static readonly SoundEvent MuddyMangroveRootsFall = Create("block.muddy_mangrove_roots.fall");
    //MUDDY_MANGROVE_ROOTS_HIT block.muddy_mangrove_roots.hit
    public static readonly SoundEvent MuddyMangroveRootsHit = Create("block.muddy_mangrove_roots.hit");
    //MUDDY_MANGROVE_ROOTS_PLACE block.muddy_mangrove_roots.place
    public static readonly SoundEvent MuddyMangroveRootsPlace = Create("block.muddy_mangrove_roots.place");
    //MUDDY_MANGROVE_ROOTS_STEP block.muddy_mangrove_roots.step
    public static readonly SoundEvent MuddyMangroveRootsStep = Create("block.muddy_mangrove_roots.step");
    //MUD_BREAK block.mud.break
    public static readonly SoundEvent MudBreak = Create("block.mud.break");
    //MUD_BRICKS_BREAK block.mud_bricks.break
    public static readonly SoundEvent MudBricksBreak = Create("block.mud_bricks.break");
    //MUD_BRICKS_FALL block.mud_bricks.fall
    public static readonly SoundEvent MudBricksFall = Create("block.mud_bricks.fall");
    //MUD_BRICKS_HIT block.mud_bricks.hit
    public static readonly SoundEvent MudBricksHit = Create("block.mud_bricks.hit");
    //MUD_BRICKS_PLACE block.mud_bricks.place
    public static readonly SoundEvent MudBricksPlace = Create("block.mud_bricks.place");
    //MUD_BRICKS_STEP block.mud_bricks.step
    public static readonly SoundEvent MudBricksStep = Create("block.mud_bricks.step");
    //MUD_FALL block.mud.fall
    public static readonly SoundEvent MudFall = Create("block.mud.fall");
    //MUD_HIT block.mud.hit
    public static readonly SoundEvent MudHit = Create("block.mud.hit");
    //MUD_PLACE block.mud.place
    public static readonly SoundEvent MudPlace = Create("block.mud.place");
    //MUD_STEP block.mud.step
    public static readonly SoundEvent MudStep = Create("block.mud.step");
    //NETHERITE_BLOCK_BREAK block.netherite_block.break
    public static readonly SoundEvent NetheriteBlockBreak = Create("block.netherite_block.break");
    //NETHERITE_BLOCK_FALL block.netherite_block.fall
    public static readonly SoundEvent NetheriteBlockFall = Create("block.netherite_block.fall");
    //NETHERITE_BLOCK_HIT block.netherite_block.hit
    public static readonly SoundEvent NetheriteBlockHit = Create("block.netherite_block.hit");
    //NETHERITE_BLOCK_PLACE block.netherite_block.place
    public static readonly SoundEvent NetheriteBlockPlace = Create("block.netherite_block.place");
    //NETHERITE_BLOCK_STEP block.netherite_block.step
    public static readonly SoundEvent NetheriteBlockStep = Create("block.netherite_block.step");
    //NETHERRACK_BREAK block.netherrack.break
    public static readonly SoundEvent NetherrackBreak = Create("block.netherrack.break");
    //NETHERRACK_FALL block.netherrack.fall
    public static readonly SoundEvent NetherrackFall = Create("block.netherrack.fall");
    //NETHERRACK_HIT block.netherrack.hit
    public static readonly SoundEvent NetherrackHit = Create("block.netherrack.hit");
    //NETHERRACK_PLACE block.netherrack.place
    public static readonly SoundEvent NetherrackPlace = Create("block.netherrack.place");
    //NETHERRACK_STEP block.netherrack.step
    public static readonly SoundEvent NetherrackStep = Create("block.netherrack.step");
    //NETHER_BRICKS_BREAK block.nether_bricks.break
    public static readonly SoundEvent NetherBricksBreak = Create("block.nether_bricks.break");
    //NETHER_BRICKS_FALL block.nether_bricks.fall
    public static readonly SoundEvent NetherBricksFall = Create("block.nether_bricks.fall");
    //NETHER_BRICKS_HIT block.nether_bricks.hit
    public static readonly SoundEvent NetherBricksHit = Create("block.nether_bricks.hit");
    //NETHER_BRICKS_PLACE block.nether_bricks.place
    public static readonly SoundEvent NetherBricksPlace = Create("block.nether_bricks.place");
    //NETHER_BRICKS_STEP block.nether_bricks.step
    public static readonly SoundEvent NetherBricksStep = Create("block.nether_bricks.step");
    //NETHER_GOLD_ORE_BREAK block.nether_gold_ore.break
    public static readonly SoundEvent NetherGoldOreBreak = Create("block.nether_gold_ore.break");
    //NETHER_GOLD_ORE_FALL block.nether_gold_ore.fall
    public static readonly SoundEvent NetherGoldOreFall = Create("block.nether_gold_ore.fall");
    //NETHER_GOLD_ORE_HIT block.nether_gold_ore.hit
    public static readonly SoundEvent NetherGoldOreHit = Create("block.nether_gold_ore.hit");
    //NETHER_GOLD_ORE_PLACE block.nether_gold_ore.place
    public static readonly SoundEvent NetherGoldOrePlace = Create("block.nether_gold_ore.place");
    //NETHER_GOLD_ORE_STEP block.nether_gold_ore.step
    public static readonly SoundEvent NetherGoldOreStep = Create("block.nether_gold_ore.step");
    //NETHER_ORE_BREAK block.nether_ore.break
    public static readonly SoundEvent NetherOreBreak = Create("block.nether_ore.break");
    //NETHER_ORE_FALL block.nether_ore.fall
    public static readonly SoundEvent NetherOreFall = Create("block.nether_ore.fall");
    //NETHER_ORE_HIT block.nether_ore.hit
    public static readonly SoundEvent NetherOreHit = Create("block.nether_ore.hit");
    //NETHER_ORE_PLACE block.nether_ore.place
    public static readonly SoundEvent NetherOrePlace = Create("block.nether_ore.place");
    //NETHER_ORE_STEP block.nether_ore.step
    public static readonly SoundEvent NetherOreStep = Create("block.nether_ore.step");
    //NETHER_SPROUTS_BREAK block.nether_sprouts.break
    public static readonly SoundEvent NetherSproutsBreak = Create("block.nether_sprouts.break");
    //NETHER_SPROUTS_FALL block.nether_sprouts.fall
    public static readonly SoundEvent NetherSproutsFall = Create("block.nether_sprouts.fall");
    //NETHER_SPROUTS_HIT block.nether_sprouts.hit
    public static readonly SoundEvent NetherSproutsHit = Create("block.nether_sprouts.hit");
    //NETHER_SPROUTS_PLACE block.nether_sprouts.place
    public static readonly SoundEvent NetherSproutsPlace = Create("block.nether_sprouts.place");
    //NETHER_SPROUTS_STEP block.nether_sprouts.step
    public static readonly SoundEvent NetherSproutsStep = Create("block.nether_sprouts.step");
    //NETHER_WART_BREAK block.nether_wart.break
    public static readonly SoundEvent NetherWartBreak = Create("block.nether_wart.break");
    //NETHER_WART_PLANTED item.nether_wart.plant
    public static readonly SoundEvent NetherWartPlanted = Create("item.nether_wart.plant");
    //NETHER_WOOD_BREAK block.nether_wood.break
    public static readonly SoundEvent NetherWoodBreak = Create("block.nether_wood.break");
    //NETHER_WOOD_FALL block.nether_wood.fall
    public static readonly SoundEvent NetherWoodFall = Create("block.nether_wood.fall");
    //NETHER_WOOD_HANGING_SIGN_BREAK block.nether_wood_hanging_sign.break
    public static readonly SoundEvent NetherWoodHangingSignBreak = Create("block.nether_wood_hanging_sign.break");
    //NETHER_WOOD_HANGING_SIGN_FALL block.nether_wood_hanging_sign.fall
    public static readonly SoundEvent NetherWoodHangingSignFall = Create("block.nether_wood_hanging_sign.fall");
    //NETHER_WOOD_HANGING_SIGN_HIT block.nether_wood_hanging_sign.hit
    public static readonly SoundEvent NetherWoodHangingSignHit = Create("block.nether_wood_hanging_sign.hit");
    //NETHER_WOOD_HANGING_SIGN_PLACE block.nether_wood_hanging_sign.place
    public static readonly SoundEvent NetherWoodHangingSignPlace = Create("block.nether_wood_hanging_sign.place");
    //NETHER_WOOD_HANGING_SIGN_STEP block.nether_wood_hanging_sign.step
    public static readonly SoundEvent NetherWoodHangingSignStep = Create("block.nether_wood_hanging_sign.step");
    //NETHER_WOOD_HIT block.nether_wood.hit
    public static readonly SoundEvent NetherWoodHit = Create("block.nether_wood.hit");
    //NETHER_WOOD_PLACE block.nether_wood.place
    public static readonly SoundEvent NetherWoodPlace = Create("block.nether_wood.place");
    //NETHER_WOOD_STEP block.nether_wood.step
    public static readonly SoundEvent NetherWoodStep = Create("block.nether_wood.step");
    //NYLIUM_BREAK block.nylium.break
    public static readonly SoundEvent NyliumBreak = Create("block.nylium.break");
    //NYLIUM_FALL block.nylium.fall
    public static readonly SoundEvent NyliumFall = Create("block.nylium.fall");
    //NYLIUM_HIT block.nylium.hit
    public static readonly SoundEvent NyliumHit = Create("block.nylium.hit");
    //NYLIUM_PLACE block.nylium.place
    public static readonly SoundEvent NyliumPlace = Create("block.nylium.place");
    //NYLIUM_STEP block.nylium.step
    public static readonly SoundEvent NyliumStep = Create("block.nylium.step");
    //PACKED_MUD_BREAK block.packed_mud.break
    public static readonly SoundEvent PackedMudBreak = Create("block.packed_mud.break");
    //PACKED_MUD_FALL block.packed_mud.fall
    public static readonly SoundEvent PackedMudFall = Create("block.packed_mud.fall");
    //PACKED_MUD_HIT block.packed_mud.hit
    public static readonly SoundEvent PackedMudHit = Create("block.packed_mud.hit");
    //PACKED_MUD_PLACE block.packed_mud.place
    public static readonly SoundEvent PackedMudPlace = Create("block.packed_mud.place");
    //PACKED_MUD_STEP block.packed_mud.step
    public static readonly SoundEvent PackedMudStep = Create("block.packed_mud.step");
    //PINK_PETALS_BREAK block.pink_petals.break
    public static readonly SoundEvent PinkPetalsBreak = Create("block.pink_petals.break");
    //PINK_PETALS_FALL block.pink_petals.fall
    public static readonly SoundEvent PinkPetalsFall = Create("block.pink_petals.fall");
    //PINK_PETALS_HIT block.pink_petals.hit
    public static readonly SoundEvent PinkPetalsHit = Create("block.pink_petals.hit");
    //PINK_PETALS_PLACE block.pink_petals.place
    public static readonly SoundEvent PinkPetalsPlace = Create("block.pink_petals.place");
    //PINK_PETALS_STEP block.pink_petals.step
    public static readonly SoundEvent PinkPetalsStep = Create("block.pink_petals.step");
    //POINTED_DRIPSTONE_BREAK block.pointed_dripstone.break
    public static readonly SoundEvent PointedDripstoneBreak = Create("block.pointed_dripstone.break");
    //POINTED_DRIPSTONE_FALL block.pointed_dripstone.fall
    public static readonly SoundEvent PointedDripstoneFall = Create("block.pointed_dripstone.fall");
    //POINTED_DRIPSTONE_HIT block.pointed_dripstone.hit
    public static readonly SoundEvent PointedDripstoneHit = Create("block.pointed_dripstone.hit");
    //POINTED_DRIPSTONE_PLACE block.pointed_dripstone.place
    public static readonly SoundEvent PointedDripstonePlace = Create("block.pointed_dripstone.place");
    //POINTED_DRIPSTONE_STEP block.pointed_dripstone.step
    public static readonly SoundEvent PointedDripstoneStep = Create("block.pointed_dripstone.step");
    //POLISHED_DEEPSLATE_BREAK block.polished_deepslate.break
    public static readonly SoundEvent PolishedDeepslateBreak = Create("block.polished_deepslate.break");
    //POLISHED_DEEPSLATE_FALL block.polished_deepslate.fall
    public static readonly SoundEvent PolishedDeepslateFall = Create("block.polished_deepslate.fall");
    //POLISHED_DEEPSLATE_HIT block.polished_deepslate.hit
    public static readonly SoundEvent PolishedDeepslateHit = Create("block.polished_deepslate.hit");
    //POLISHED_DEEPSLATE_PLACE block.polished_deepslate.place
    public static readonly SoundEvent PolishedDeepslatePlace = Create("block.polished_deepslate.place");
    //POLISHED_DEEPSLATE_STEP block.polished_deepslate.step
    public static readonly SoundEvent PolishedDeepslateStep = Create("block.polished_deepslate.step");
    //POLISHED_TUFF_BREAK block.polished_tuff.break
    public static readonly SoundEvent PolishedTuffBreak = Create("block.polished_tuff.break");
    //POLISHED_TUFF_FALL block.polished_tuff.fall
    public static readonly SoundEvent PolishedTuffFall = Create("block.polished_tuff.fall");
    //POLISHED_TUFF_HIT block.polished_tuff.hit
    public static readonly SoundEvent PolishedTuffHit = Create("block.polished_tuff.hit");
    //POLISHED_TUFF_PLACE block.polished_tuff.place
    public static readonly SoundEvent PolishedTuffPlace = Create("block.polished_tuff.place");
    //POLISHED_TUFF_STEP block.polished_tuff.step
    public static readonly SoundEvent PolishedTuffStep = Create("block.polished_tuff.step");
    //POTENT_SULFUR_BREAK block.potent_sulfur.break
    public static readonly SoundEvent PotentSulfurBreak = Create("block.potent_sulfur.break");
    //POTENT_SULFUR_FALL block.potent_sulfur.fall
    public static readonly SoundEvent PotentSulfurFall = Create("block.potent_sulfur.fall");
    //POTENT_SULFUR_HIT block.potent_sulfur.hit
    public static readonly SoundEvent PotentSulfurHit = Create("block.potent_sulfur.hit");
    //POTENT_SULFUR_PLACE block.potent_sulfur.place
    public static readonly SoundEvent PotentSulfurPlace = Create("block.potent_sulfur.place");
    //POTENT_SULFUR_STEP block.potent_sulfur.step
    public static readonly SoundEvent PotentSulfurStep = Create("block.potent_sulfur.step");
    //POWDER_SNOW_BREAK block.powder_snow.break
    public static readonly SoundEvent PowderSnowBreak = Create("block.powder_snow.break");
    //POWDER_SNOW_FALL block.powder_snow.fall
    public static readonly SoundEvent PowderSnowFall = Create("block.powder_snow.fall");
    //POWDER_SNOW_HIT block.powder_snow.hit
    public static readonly SoundEvent PowderSnowHit = Create("block.powder_snow.hit");
    //POWDER_SNOW_PLACE block.powder_snow.place
    public static readonly SoundEvent PowderSnowPlace = Create("block.powder_snow.place");
    //POWDER_SNOW_STEP block.powder_snow.step
    public static readonly SoundEvent PowderSnowStep = Create("block.powder_snow.step");
    //RESIN_BREAK block.resin.break
    public static readonly SoundEvent ResinBreak = Create("block.resin.break");
    //RESIN_BRICKS_BREAK block.resin_bricks.break
    public static readonly SoundEvent ResinBricksBreak = Create("block.resin_bricks.break");
    //RESIN_BRICKS_FALL block.resin_bricks.fall
    public static readonly SoundEvent ResinBricksFall = Create("block.resin_bricks.fall");
    //RESIN_BRICKS_HIT block.resin_bricks.hit
    public static readonly SoundEvent ResinBricksHit = Create("block.resin_bricks.hit");
    //RESIN_BRICKS_PLACE block.resin_bricks.place
    public static readonly SoundEvent ResinBricksPlace = Create("block.resin_bricks.place");
    //RESIN_BRICKS_STEP block.resin_bricks.step
    public static readonly SoundEvent ResinBricksStep = Create("block.resin_bricks.step");
    //RESIN_FALL block.resin.fall
    public static readonly SoundEvent ResinFall = Create("block.resin.fall");
    //RESIN_PLACE block.resin.place
    public static readonly SoundEvent ResinPlace = Create("block.resin.place");
    //RESIN_STEP block.resin.step
    public static readonly SoundEvent ResinStep = Create("block.resin.step");
    //ROOTED_DIRT_BREAK block.rooted_dirt.break
    public static readonly SoundEvent RootedDirtBreak = Create("block.rooted_dirt.break");
    //ROOTED_DIRT_FALL block.rooted_dirt.fall
    public static readonly SoundEvent RootedDirtFall = Create("block.rooted_dirt.fall");
    //ROOTED_DIRT_HIT block.rooted_dirt.hit
    public static readonly SoundEvent RootedDirtHit = Create("block.rooted_dirt.hit");
    //ROOTED_DIRT_PLACE block.rooted_dirt.place
    public static readonly SoundEvent RootedDirtPlace = Create("block.rooted_dirt.place");
    //ROOTED_DIRT_STEP block.rooted_dirt.step
    public static readonly SoundEvent RootedDirtStep = Create("block.rooted_dirt.step");
    //ROOTS_BREAK block.roots.break
    public static readonly SoundEvent RootsBreak = Create("block.roots.break");
    //ROOTS_FALL block.roots.fall
    public static readonly SoundEvent RootsFall = Create("block.roots.fall");
    //ROOTS_HIT block.roots.hit
    public static readonly SoundEvent RootsHit = Create("block.roots.hit");
    //ROOTS_PLACE block.roots.place
    public static readonly SoundEvent RootsPlace = Create("block.roots.place");
    //ROOTS_STEP block.roots.step
    public static readonly SoundEvent RootsStep = Create("block.roots.step");
    //SAND_BREAK block.sand.break
    public static readonly SoundEvent SandBreak = Create("block.sand.break");
    //SAND_FALL block.sand.fall
    public static readonly SoundEvent SandFall = Create("block.sand.fall");
    //SAND_HIT block.sand.hit
    public static readonly SoundEvent SandHit = Create("block.sand.hit");
    //SAND_PLACE block.sand.place
    public static readonly SoundEvent SandPlace = Create("block.sand.place");
    //SAND_STEP block.sand.step
    public static readonly SoundEvent SandStep = Create("block.sand.step");
    //SCAFFOLDING_BREAK block.scaffolding.break
    public static readonly SoundEvent ScaffoldingBreak = Create("block.scaffolding.break");
    //SCAFFOLDING_FALL block.scaffolding.fall
    public static readonly SoundEvent ScaffoldingFall = Create("block.scaffolding.fall");
    //SCAFFOLDING_HIT block.scaffolding.hit
    public static readonly SoundEvent ScaffoldingHit = Create("block.scaffolding.hit");
    //SCAFFOLDING_PLACE block.scaffolding.place
    public static readonly SoundEvent ScaffoldingPlace = Create("block.scaffolding.place");
    //SCAFFOLDING_STEP block.scaffolding.step
    public static readonly SoundEvent ScaffoldingStep = Create("block.scaffolding.step");
    //SCULK_BLOCK_BREAK block.sculk.break
    public static readonly SoundEvent SculkBlockBreak = Create("block.sculk.break");
    //SCULK_BLOCK_FALL block.sculk.fall
    public static readonly SoundEvent SculkBlockFall = Create("block.sculk.fall");
    //SCULK_BLOCK_HIT block.sculk.hit
    public static readonly SoundEvent SculkBlockHit = Create("block.sculk.hit");
    //SCULK_BLOCK_PLACE block.sculk.place
    public static readonly SoundEvent SculkBlockPlace = Create("block.sculk.place");
    //SCULK_BLOCK_STEP block.sculk.step
    public static readonly SoundEvent SculkBlockStep = Create("block.sculk.step");
    //SCULK_CATALYST_BREAK block.sculk_catalyst.break
    public static readonly SoundEvent SculkCatalystBreak = Create("block.sculk_catalyst.break");
    //SCULK_CATALYST_FALL block.sculk_catalyst.fall
    public static readonly SoundEvent SculkCatalystFall = Create("block.sculk_catalyst.fall");
    //SCULK_CATALYST_HIT block.sculk_catalyst.hit
    public static readonly SoundEvent SculkCatalystHit = Create("block.sculk_catalyst.hit");
    //SCULK_CATALYST_PLACE block.sculk_catalyst.place
    public static readonly SoundEvent SculkCatalystPlace = Create("block.sculk_catalyst.place");
    //SCULK_CATALYST_STEP block.sculk_catalyst.step
    public static readonly SoundEvent SculkCatalystStep = Create("block.sculk_catalyst.step");
    //SCULK_SENSOR_BREAK block.sculk_sensor.break
    public static readonly SoundEvent SculkSensorBreak = Create("block.sculk_sensor.break");
    //SCULK_SENSOR_FALL block.sculk_sensor.fall
    public static readonly SoundEvent SculkSensorFall = Create("block.sculk_sensor.fall");
    //SCULK_SENSOR_HIT block.sculk_sensor.hit
    public static readonly SoundEvent SculkSensorHit = Create("block.sculk_sensor.hit");
    //SCULK_SENSOR_PLACE block.sculk_sensor.place
    public static readonly SoundEvent SculkSensorPlace = Create("block.sculk_sensor.place");
    //SCULK_SENSOR_STEP block.sculk_sensor.step
    public static readonly SoundEvent SculkSensorStep = Create("block.sculk_sensor.step");
    //SCULK_SHRIEKER_BREAK block.sculk_shrieker.break
    public static readonly SoundEvent SculkShriekerBreak = Create("block.sculk_shrieker.break");
    //SCULK_SHRIEKER_FALL block.sculk_shrieker.fall
    public static readonly SoundEvent SculkShriekerFall = Create("block.sculk_shrieker.fall");
    //SCULK_SHRIEKER_HIT block.sculk_shrieker.hit
    public static readonly SoundEvent SculkShriekerHit = Create("block.sculk_shrieker.hit");
    //SCULK_SHRIEKER_PLACE block.sculk_shrieker.place
    public static readonly SoundEvent SculkShriekerPlace = Create("block.sculk_shrieker.place");
    //SCULK_SHRIEKER_STEP block.sculk_shrieker.step
    public static readonly SoundEvent SculkShriekerStep = Create("block.sculk_shrieker.step");
    //SCULK_VEIN_BREAK block.sculk_vein.break
    public static readonly SoundEvent SculkVeinBreak = Create("block.sculk_vein.break");
    //SCULK_VEIN_FALL block.sculk_vein.fall
    public static readonly SoundEvent SculkVeinFall = Create("block.sculk_vein.fall");
    //SCULK_VEIN_HIT block.sculk_vein.hit
    public static readonly SoundEvent SculkVeinHit = Create("block.sculk_vein.hit");
    //SCULK_VEIN_PLACE block.sculk_vein.place
    public static readonly SoundEvent SculkVeinPlace = Create("block.sculk_vein.place");
    //SCULK_VEIN_STEP block.sculk_vein.step
    public static readonly SoundEvent SculkVeinStep = Create("block.sculk_vein.step");
    //SHELF_BREAK block.shelf.break
    public static readonly SoundEvent ShelfBreak = Create("block.shelf.break");
    //SHELF_FALL block.shelf.fall
    public static readonly SoundEvent ShelfFall = Create("block.shelf.fall");
    //SHELF_HIT block.shelf.hit
    public static readonly SoundEvent ShelfHit = Create("block.shelf.hit");
    //SHELF_PLACE block.shelf.place
    public static readonly SoundEvent ShelfPlace = Create("block.shelf.place");
    //SHELF_STEP block.shelf.step
    public static readonly SoundEvent ShelfStep = Create("block.shelf.step");
    //SHROOMLIGHT_BREAK block.shroomlight.break
    public static readonly SoundEvent ShroomlightBreak = Create("block.shroomlight.break");
    //SHROOMLIGHT_FALL block.shroomlight.fall
    public static readonly SoundEvent ShroomlightFall = Create("block.shroomlight.fall");
    //SHROOMLIGHT_HIT block.shroomlight.hit
    public static readonly SoundEvent ShroomlightHit = Create("block.shroomlight.hit");
    //SHROOMLIGHT_PLACE block.shroomlight.place
    public static readonly SoundEvent ShroomlightPlace = Create("block.shroomlight.place");
    //SHROOMLIGHT_STEP block.shroomlight.step
    public static readonly SoundEvent ShroomlightStep = Create("block.shroomlight.step");
    //SLIME_BLOCK_BREAK block.slime_block.break
    public static readonly SoundEvent SlimeBlockBreak = Create("block.slime_block.break");
    //SLIME_BLOCK_FALL block.slime_block.fall
    public static readonly SoundEvent SlimeBlockFall = Create("block.slime_block.fall");
    //SLIME_BLOCK_HIT block.slime_block.hit
    public static readonly SoundEvent SlimeBlockHit = Create("block.slime_block.hit");
    //SLIME_BLOCK_PLACE block.slime_block.place
    public static readonly SoundEvent SlimeBlockPlace = Create("block.slime_block.place");
    //SLIME_BLOCK_STEP block.slime_block.step
    public static readonly SoundEvent SlimeBlockStep = Create("block.slime_block.step");
    //SMALL_AMETHYST_BUD_BREAK block.small_amethyst_bud.break
    public static readonly SoundEvent SmallAmethystBudBreak = Create("block.small_amethyst_bud.break");
    //SMALL_AMETHYST_BUD_PLACE block.small_amethyst_bud.place
    public static readonly SoundEvent SmallAmethystBudPlace = Create("block.small_amethyst_bud.place");
    //SMALL_DRIPLEAF_BREAK block.small_dripleaf.break
    public static readonly SoundEvent SmallDripleafBreak = Create("block.small_dripleaf.break");
    //SMALL_DRIPLEAF_FALL block.small_dripleaf.fall
    public static readonly SoundEvent SmallDripleafFall = Create("block.small_dripleaf.fall");
    //SMALL_DRIPLEAF_HIT block.small_dripleaf.hit
    public static readonly SoundEvent SmallDripleafHit = Create("block.small_dripleaf.hit");
    //SMALL_DRIPLEAF_PLACE block.small_dripleaf.place
    public static readonly SoundEvent SmallDripleafPlace = Create("block.small_dripleaf.place");
    //SMALL_DRIPLEAF_STEP block.small_dripleaf.step
    public static readonly SoundEvent SmallDripleafStep = Create("block.small_dripleaf.step");
    //SNOW_BREAK block.snow.break
    public static readonly SoundEvent SnowBreak = Create("block.snow.break");
    //SNOW_FALL block.snow.fall
    public static readonly SoundEvent SnowFall = Create("block.snow.fall");
    //SNOW_HIT block.snow.hit
    public static readonly SoundEvent SnowHit = Create("block.snow.hit");
    //SNOW_PLACE block.snow.place
    public static readonly SoundEvent SnowPlace = Create("block.snow.place");
    //SNOW_STEP block.snow.step
    public static readonly SoundEvent SnowStep = Create("block.snow.step");
    //SOUL_SAND_BREAK block.soul_sand.break
    public static readonly SoundEvent SoulSandBreak = Create("block.soul_sand.break");
    //SOUL_SAND_FALL block.soul_sand.fall
    public static readonly SoundEvent SoulSandFall = Create("block.soul_sand.fall");
    //SOUL_SAND_HIT block.soul_sand.hit
    public static readonly SoundEvent SoulSandHit = Create("block.soul_sand.hit");
    //SOUL_SAND_PLACE block.soul_sand.place
    public static readonly SoundEvent SoulSandPlace = Create("block.soul_sand.place");
    //SOUL_SAND_STEP block.soul_sand.step
    public static readonly SoundEvent SoulSandStep = Create("block.soul_sand.step");
    //SOUL_SOIL_BREAK block.soul_soil.break
    public static readonly SoundEvent SoulSoilBreak = Create("block.soul_soil.break");
    //SOUL_SOIL_FALL block.soul_soil.fall
    public static readonly SoundEvent SoulSoilFall = Create("block.soul_soil.fall");
    //SOUL_SOIL_HIT block.soul_soil.hit
    public static readonly SoundEvent SoulSoilHit = Create("block.soul_soil.hit");
    //SOUL_SOIL_PLACE block.soul_soil.place
    public static readonly SoundEvent SoulSoilPlace = Create("block.soul_soil.place");
    //SOUL_SOIL_STEP block.soul_soil.step
    public static readonly SoundEvent SoulSoilStep = Create("block.soul_soil.step");
    //SPAWNER_BREAK block.spawner.break
    public static readonly SoundEvent SpawnerBreak = Create("block.spawner.break");
    //SPAWNER_FALL block.spawner.fall
    public static readonly SoundEvent SpawnerFall = Create("block.spawner.fall");
    //SPAWNER_HIT block.spawner.hit
    public static readonly SoundEvent SpawnerHit = Create("block.spawner.hit");
    //SPAWNER_PLACE block.spawner.place
    public static readonly SoundEvent SpawnerPlace = Create("block.spawner.place");
    //SPAWNER_STEP block.spawner.step
    public static readonly SoundEvent SpawnerStep = Create("block.spawner.step");
    //SPONGE_BREAK block.sponge.break
    public static readonly SoundEvent SpongeBreak = Create("block.sponge.break");
    //SPONGE_FALL block.sponge.fall
    public static readonly SoundEvent SpongeFall = Create("block.sponge.fall");
    //SPONGE_HIT block.sponge.hit
    public static readonly SoundEvent SpongeHit = Create("block.sponge.hit");
    //SPONGE_PLACE block.sponge.place
    public static readonly SoundEvent SpongePlace = Create("block.sponge.place");
    //SPONGE_STEP block.sponge.step
    public static readonly SoundEvent SpongeStep = Create("block.sponge.step");
    //SPORE_BLOSSOM_BREAK block.spore_blossom.break
    public static readonly SoundEvent SporeBlossomBreak = Create("block.spore_blossom.break");
    //SPORE_BLOSSOM_FALL block.spore_blossom.fall
    public static readonly SoundEvent SporeBlossomFall = Create("block.spore_blossom.fall");
    //SPORE_BLOSSOM_HIT block.spore_blossom.hit
    public static readonly SoundEvent SporeBlossomHit = Create("block.spore_blossom.hit");
    //SPORE_BLOSSOM_PLACE block.spore_blossom.place
    public static readonly SoundEvent SporeBlossomPlace = Create("block.spore_blossom.place");
    //SPORE_BLOSSOM_STEP block.spore_blossom.step
    public static readonly SoundEvent SporeBlossomStep = Create("block.spore_blossom.step");
    //STEM_BREAK block.stem.break
    public static readonly SoundEvent StemBreak = Create("block.stem.break");
    //STEM_FALL block.stem.fall
    public static readonly SoundEvent StemFall = Create("block.stem.fall");
    //STEM_HIT block.stem.hit
    public static readonly SoundEvent StemHit = Create("block.stem.hit");
    //STEM_PLACE block.stem.place
    public static readonly SoundEvent StemPlace = Create("block.stem.place");
    //STEM_STEP block.stem.step
    public static readonly SoundEvent StemStep = Create("block.stem.step");
    //STONE_BREAK block.stone.break
    public static readonly SoundEvent StoneBreak = Create("block.stone.break");
    //STONE_FALL block.stone.fall
    public static readonly SoundEvent StoneFall = Create("block.stone.fall");
    //STONE_HIT block.stone.hit
    public static readonly SoundEvent StoneHit = Create("block.stone.hit");
    //STONE_PLACE block.stone.place
    public static readonly SoundEvent StonePlace = Create("block.stone.place");
    //STONE_STEP block.stone.step
    public static readonly SoundEvent StoneStep = Create("block.stone.step");
    //SULFUR_BREAK block.sulfur.break
    public static readonly SoundEvent SulfurBreak = Create("block.sulfur.break");
    //SULFUR_FALL block.sulfur.fall
    public static readonly SoundEvent SulfurFall = Create("block.sulfur.fall");
    //SULFUR_HIT block.sulfur.hit
    public static readonly SoundEvent SulfurHit = Create("block.sulfur.hit");
    //SULFUR_PLACE block.sulfur.place
    public static readonly SoundEvent SulfurPlace = Create("block.sulfur.place");
    //SULFUR_SPIKE_BREAK block.sulfur_spike.break
    public static readonly SoundEvent SulfurSpikeBreak = Create("block.sulfur_spike.break");
    //SULFUR_SPIKE_FALL block.sulfur_spike.fall
    public static readonly SoundEvent SulfurSpikeFall = Create("block.sulfur_spike.fall");
    //SULFUR_SPIKE_HIT block.sulfur_spike.hit
    public static readonly SoundEvent SulfurSpikeHit = Create("block.sulfur_spike.hit");
    //SULFUR_SPIKE_PLACE block.sulfur_spike.place
    public static readonly SoundEvent SulfurSpikePlace = Create("block.sulfur_spike.place");
    //SULFUR_SPIKE_STEP block.sulfur_spike.step
    public static readonly SoundEvent SulfurSpikeStep = Create("block.sulfur_spike.step");
    //SULFUR_STEP block.sulfur.step
    public static readonly SoundEvent SulfurStep = Create("block.sulfur.step");
    //SUSPICIOUS_GRAVEL_BREAK block.suspicious_gravel.break
    public static readonly SoundEvent SuspiciousGravelBreak = Create("block.suspicious_gravel.break");
    //SUSPICIOUS_GRAVEL_FALL block.suspicious_gravel.fall
    public static readonly SoundEvent SuspiciousGravelFall = Create("block.suspicious_gravel.fall");
    //SUSPICIOUS_GRAVEL_HIT block.suspicious_gravel.hit
    public static readonly SoundEvent SuspiciousGravelHit = Create("block.suspicious_gravel.hit");
    //SUSPICIOUS_GRAVEL_PLACE block.suspicious_gravel.place
    public static readonly SoundEvent SuspiciousGravelPlace = Create("block.suspicious_gravel.place");
    //SUSPICIOUS_GRAVEL_STEP block.suspicious_gravel.step
    public static readonly SoundEvent SuspiciousGravelStep = Create("block.suspicious_gravel.step");
    //SUSPICIOUS_SAND_BREAK block.suspicious_sand.break
    public static readonly SoundEvent SuspiciousSandBreak = Create("block.suspicious_sand.break");
    //SUSPICIOUS_SAND_FALL block.suspicious_sand.fall
    public static readonly SoundEvent SuspiciousSandFall = Create("block.suspicious_sand.fall");
    //SUSPICIOUS_SAND_HIT block.suspicious_sand.hit
    public static readonly SoundEvent SuspiciousSandHit = Create("block.suspicious_sand.hit");
    //SUSPICIOUS_SAND_PLACE block.suspicious_sand.place
    public static readonly SoundEvent SuspiciousSandPlace = Create("block.suspicious_sand.place");
    //SUSPICIOUS_SAND_STEP block.suspicious_sand.step
    public static readonly SoundEvent SuspiciousSandStep = Create("block.suspicious_sand.step");
    //SWEET_BERRY_BUSH_BREAK block.sweet_berry_bush.break
    public static readonly SoundEvent SweetBerryBushBreak = Create("block.sweet_berry_bush.break");
    //SWEET_BERRY_BUSH_PLACE block.sweet_berry_bush.place
    public static readonly SoundEvent SweetBerryBushPlace = Create("block.sweet_berry_bush.place");
    //TRIAL_SPAWNER_BREAK block.trial_spawner.break
    public static readonly SoundEvent TrialSpawnerBreak = Create("block.trial_spawner.break");
    //TRIAL_SPAWNER_FALL block.trial_spawner.fall
    public static readonly SoundEvent TrialSpawnerFall = Create("block.trial_spawner.fall");
    //TRIAL_SPAWNER_HIT block.trial_spawner.hit
    public static readonly SoundEvent TrialSpawnerHit = Create("block.trial_spawner.hit");
    //TRIAL_SPAWNER_PLACE block.trial_spawner.place
    public static readonly SoundEvent TrialSpawnerPlace = Create("block.trial_spawner.place");
    //TRIAL_SPAWNER_STEP block.trial_spawner.step
    public static readonly SoundEvent TrialSpawnerStep = Create("block.trial_spawner.step");
    //TRIAL_SPAWNER_SPAWN_MOB block.trial_spawner.spawn_mob
    public static readonly SoundEvent TrialSpawnerSpawnMob = Create("block.trial_spawner.spawn_mob");
    //TRIAL_SPAWNER_ABOUT_TO_SPAWN_ITEM block.trial_spawner.about_to_spawn_item
    public static readonly SoundEvent TrialSpawnerAboutToSpawnItem = Create("block.trial_spawner.about_to_spawn_item");
    //TRIAL_SPAWNER_SPAWN_ITEM block.trial_spawner.spawn_item
    public static readonly SoundEvent TrialSpawnerSpawnItem = Create("block.trial_spawner.spawn_item");
    //TRIAL_SPAWNER_SPAWN_ITEM_BEGIN block.trial_spawner.spawn_item_begin
    public static readonly SoundEvent TrialSpawnerSpawnItemBegin = Create("block.trial_spawner.spawn_item_begin");
    //TRIAL_SPAWNER_DETECT_PLAYER block.trial_spawner.detect_player
    public static readonly SoundEvent TrialSpawnerDetectPlayer = Create("block.trial_spawner.detect_player");
    //TRIAL_SPAWNER_OMINOUS_ACTIVATE block.trial_spawner.ominous_activate
    public static readonly SoundEvent TrialSpawnerOminousActivate = Create("block.trial_spawner.ominous_activate");
    //TRIAL_SPAWNER_AMBIENT block.trial_spawner.ambient
    public static readonly SoundEvent TrialSpawnerAmbient = Create("block.trial_spawner.ambient");
    //TRIAL_SPAWNER_AMBIENT_OMINOUS block.trial_spawner.ambient_ominous
    public static readonly SoundEvent TrialSpawnerAmbientOminous = Create("block.trial_spawner.ambient_ominous");
    //TRIAL_SPAWNER_OPEN_SHUTTER block.trial_spawner.open_shutter
    public static readonly SoundEvent TrialSpawnerOpenShutter = Create("block.trial_spawner.open_shutter");
    //TRIAL_SPAWNER_CLOSE_SHUTTER block.trial_spawner.close_shutter
    public static readonly SoundEvent TrialSpawnerCloseShutter = Create("block.trial_spawner.close_shutter");
    //TRIAL_SPAWNER_EJECT_ITEM block.trial_spawner.eject_item
    public static readonly SoundEvent TrialSpawnerEjectItem = Create("block.trial_spawner.eject_item");
    //TUFF_BREAK block.tuff.break
    public static readonly SoundEvent TuffBreak = Create("block.tuff.break");
    //TUFF_BRICKS_BREAK block.tuff_bricks.break
    public static readonly SoundEvent TuffBricksBreak = Create("block.tuff_bricks.break");
    //TUFF_BRICKS_FALL block.tuff_bricks.fall
    public static readonly SoundEvent TuffBricksFall = Create("block.tuff_bricks.fall");
    //TUFF_BRICKS_HIT block.tuff_bricks.hit
    public static readonly SoundEvent TuffBricksHit = Create("block.tuff_bricks.hit");
    //TUFF_BRICKS_PLACE block.tuff_bricks.place
    public static readonly SoundEvent TuffBricksPlace = Create("block.tuff_bricks.place");
    //TUFF_BRICKS_STEP block.tuff_bricks.step
    public static readonly SoundEvent TuffBricksStep = Create("block.tuff_bricks.step");
    //TUFF_FALL block.tuff.fall
    public static readonly SoundEvent TuffFall = Create("block.tuff.fall");
    //TUFF_HIT block.tuff.hit
    public static readonly SoundEvent TuffHit = Create("block.tuff.hit");
    //TUFF_PLACE block.tuff.place
    public static readonly SoundEvent TuffPlace = Create("block.tuff.place");
    //TUFF_STEP block.tuff.step
    public static readonly SoundEvent TuffStep = Create("block.tuff.step");
    //VAULT_BREAK block.vault.break
    public static readonly SoundEvent VaultBreak = Create("block.vault.break");
    //VAULT_FALL block.vault.fall
    public static readonly SoundEvent VaultFall = Create("block.vault.fall");
    //VAULT_HIT block.vault.hit
    public static readonly SoundEvent VaultHit = Create("block.vault.hit");
    //VAULT_PLACE block.vault.place
    public static readonly SoundEvent VaultPlace = Create("block.vault.place");
    //VAULT_STEP block.vault.step
    public static readonly SoundEvent VaultStep = Create("block.vault.step");
    //VAULT_ACTIVATE block.vault.activate
    public static readonly SoundEvent VaultActivate = Create("block.vault.activate");
    //VAULT_AMBIENT block.vault.ambient
    public static readonly SoundEvent VaultAmbient = Create("block.vault.ambient");
    //VAULT_CLOSE_SHUTTER block.vault.close_shutter
    public static readonly SoundEvent VaultCloseShutter = Create("block.vault.close_shutter");
    //VAULT_DEACTIVATE block.vault.deactivate
    public static readonly SoundEvent VaultDeactivate = Create("block.vault.deactivate");
    //VAULT_EJECT_ITEM block.vault.eject_item
    public static readonly SoundEvent VaultEjectItem = Create("block.vault.eject_item");
    //VAULT_REJECT_REWARDED_PLAYER block.vault.reject_rewarded_player
    public static readonly SoundEvent VaultRejectRewardedPlayer = Create("block.vault.reject_rewarded_player");
    //VAULT_INSERT_ITEM block.vault.insert_item
    public static readonly SoundEvent VaultInsertItem = Create("block.vault.insert_item");
    //VAULT_INSERT_ITEM_FAIL block.vault.insert_item_fail
    public static readonly SoundEvent VaultInsertItemFail = Create("block.vault.insert_item_fail");
    //VAULT_OPEN_SHUTTER block.vault.open_shutter
    public static readonly SoundEvent VaultOpenShutter = Create("block.vault.open_shutter");
    //VINE_BREAK block.vine.break
    public static readonly SoundEvent VineBreak = Create("block.vine.break");
    //VINE_FALL block.vine.fall
    public static readonly SoundEvent VineFall = Create("block.vine.fall");
    //VINE_HIT block.vine.hit
    public static readonly SoundEvent VineHit = Create("block.vine.hit");
    //VINE_PLACE block.vine.place
    public static readonly SoundEvent VinePlace = Create("block.vine.place");
    //VINE_STEP block.vine.step
    public static readonly SoundEvent VineStep = Create("block.vine.step");
    //WART_BLOCK_BREAK block.wart_block.break
    public static readonly SoundEvent WartBlockBreak = Create("block.wart_block.break");
    //WART_BLOCK_FALL block.wart_block.fall
    public static readonly SoundEvent WartBlockFall = Create("block.wart_block.fall");
    //WART_BLOCK_HIT block.wart_block.hit
    public static readonly SoundEvent WartBlockHit = Create("block.wart_block.hit");
    //WART_BLOCK_PLACE block.wart_block.place
    public static readonly SoundEvent WartBlockPlace = Create("block.wart_block.place");
    //WART_BLOCK_STEP block.wart_block.step
    public static readonly SoundEvent WartBlockStep = Create("block.wart_block.step");
    //WEEPING_VINES_BREAK block.weeping_vines.break
    public static readonly SoundEvent WeepingVinesBreak = Create("block.weeping_vines.break");
    //WEEPING_VINES_FALL block.weeping_vines.fall
    public static readonly SoundEvent WeepingVinesFall = Create("block.weeping_vines.fall");
    //WEEPING_VINES_HIT block.weeping_vines.hit
    public static readonly SoundEvent WeepingVinesHit = Create("block.weeping_vines.hit");
    //WEEPING_VINES_PLACE block.weeping_vines.place
    public static readonly SoundEvent WeepingVinesPlace = Create("block.weeping_vines.place");
    //WEEPING_VINES_STEP block.weeping_vines.step
    public static readonly SoundEvent WeepingVinesStep = Create("block.weeping_vines.step");
    //WET_GRASS_BREAK block.wet_grass.break
    public static readonly SoundEvent WetGrassBreak = Create("block.wet_grass.break");
    //WET_GRASS_FALL block.wet_grass.fall
    public static readonly SoundEvent WetGrassFall = Create("block.wet_grass.fall");
    //WET_GRASS_HIT block.wet_grass.hit
    public static readonly SoundEvent WetGrassHit = Create("block.wet_grass.hit");
    //WET_GRASS_PLACE block.wet_grass.place
    public static readonly SoundEvent WetGrassPlace = Create("block.wet_grass.place");
    //WET_GRASS_STEP block.wet_grass.step
    public static readonly SoundEvent WetGrassStep = Create("block.wet_grass.step");
    //WET_SPONGE_BREAK block.wet_sponge.break
    public static readonly SoundEvent WetSpongeBreak = Create("block.wet_sponge.break");
    //WET_SPONGE_FALL block.wet_sponge.fall
    public static readonly SoundEvent WetSpongeFall = Create("block.wet_sponge.fall");
    //WET_SPONGE_HIT block.wet_sponge.hit
    public static readonly SoundEvent WetSpongeHit = Create("block.wet_sponge.hit");
    //WET_SPONGE_PLACE block.wet_sponge.place
    public static readonly SoundEvent WetSpongePlace = Create("block.wet_sponge.place");
    //WET_SPONGE_STEP block.wet_sponge.step
    public static readonly SoundEvent WetSpongeStep = Create("block.wet_sponge.step");
    //WOOD_BREAK block.wood.break
    public static readonly SoundEvent WoodBreak = Create("block.wood.break");
    //WOOD_FALL block.wood.fall
    public static readonly SoundEvent WoodFall = Create("block.wood.fall");
    //WOOD_HIT block.wood.hit
    public static readonly SoundEvent WoodHit = Create("block.wood.hit");
    //WOOD_PLACE block.wood.place
    public static readonly SoundEvent WoodPlace = Create("block.wood.place");
    //WOOD_STEP block.wood.step
    public static readonly SoundEvent WoodStep = Create("block.wood.step");
    //WOOL_BREAK block.wool.break
    public static readonly SoundEvent WoolBreak = Create("block.wool.break");
    //WOOL_FALL block.wool.fall
    public static readonly SoundEvent WoolFall = Create("block.wool.fall");
    //WOOL_HIT block.wool.hit
    public static readonly SoundEvent WoolHit = Create("block.wool.hit");
    //WOOL_PLACE block.wool.place
    public static readonly SoundEvent WoolPlace = Create("block.wool.place");
    //WOOL_STEP block.wool.step
    public static readonly SoundEvent WoolStep = Create("block.wool.step");

    //Item interaction and block-related sound events used by tool, bone meal, honeycomb, brush and campfire item behavior
    public static readonly SoundEvent AxeStrip = Create("item.axe.strip");
    public static readonly SoundEvent AxeScrape = Create("item.axe.scrape");
    public static readonly SoundEvent AxeWaxOff = Create("item.axe.wax_off");
    public static readonly SoundEvent HoeTill = Create("item.hoe.till");
    public static readonly SoundEvent ShovelFlatten = Create("item.shovel.flatten");
    public static readonly SoundEvent HoneycombWaxOn = Create("item.honeycomb.wax_on");
    public static readonly SoundEvent BrushGeneric = Create("item.brush.brushing.generic");
    public static readonly SoundEvent GrowingPlantCrop = Create("block.growing_plant.crop");
    public static readonly SoundEvent FireExtinguish = Create("block.fire.extinguish");
    public static readonly SoundEvent Bonemeal = Create("item.bone_meal.use");

    public static readonly SoundEvent ArrowShoot = Create("entity.arrow.shoot");
    public static readonly SoundEvent CrossbowShoot = Create("item.crossbow.shoot");
    public static readonly SoundEvent CrossbowLoadingStart = Create("item.crossbow.loading_start");
    public static readonly SoundEvent CrossbowLoadingMiddle = Create("item.crossbow.loading_middle");
    public static readonly SoundEvent CrossbowLoadingEnd = Create("item.crossbow.loading_end");
    public static readonly SoundEvent CrossbowHit = Create("item.crossbow.hit");
    public static readonly SoundEvent TridentThrow = Create("item.trident.throw");

    //Wind charge and mace combat sounds
    public static readonly SoundEvent WindChargeThrow = Create("entity.wind_charge.throw");
    public static readonly SoundEvent WindChargeBurst = Create("entity.wind_charge.wind_burst");
    public static readonly SoundEvent MaceSmashAir = Create("item.mace.smash_air");
    public static readonly SoundEvent MaceSmashGround = Create("item.mace.smash_ground");
    public static readonly SoundEvent MaceSmashGroundHeavy = Create("item.mace.smash_ground_heavy");

    //Breeze sounds, maps to the vanilla BREEZE_* constants
    public static readonly SoundEvent BreezeCharge = Create("entity.breeze.charge");
    public static readonly SoundEvent BreezeDeflect = Create("entity.breeze.deflect");
    public static readonly SoundEvent BreezeInhale = Create("entity.breeze.inhale");
    public static readonly SoundEvent BreezeIdleGround = Create("entity.breeze.idle_ground");
    public static readonly SoundEvent BreezeIdleAir = Create("entity.breeze.idle_air");
    public static readonly SoundEvent BreezeShoot = Create("entity.breeze.shoot");
    public static readonly SoundEvent BreezeJump = Create("entity.breeze.jump");
    public static readonly SoundEvent BreezeLand = Create("entity.breeze.land");
    public static readonly SoundEvent BreezeSlide = Create("entity.breeze.slide");
    public static readonly SoundEvent BreezeDeath = Create("entity.breeze.death");
    public static readonly SoundEvent BreezeHurt = Create("entity.breeze.hurt");
    public static readonly SoundEvent BreezeWhirl = Create("entity.breeze.whirl");
    public static readonly SoundEvent BreezeWindChargeBurst = Create("entity.breeze.wind_burst");

    //Bucket mob and fish/tadpole/axolotl sounds, maps to the vanilla sound constants
    public static readonly SoundEvent BucketEmptyFish = Create("item.bucket.empty_fish");
    public static readonly SoundEvent BucketEmptyAxolotl = Create("item.bucket.empty_axolotl");
    public static readonly SoundEvent BucketEmptySulfurCube = Create("item.bucket.empty_sulfur_cube");
    public static readonly SoundEvent BucketEmptyTadpole = Create("item.bucket.empty_tadpole");
    public static readonly SoundEvent BucketFillFish = Create("item.bucket.fill_fish");
    public static readonly SoundEvent BucketFillAxolotl = Create("item.bucket.fill_axolotl");
    public static readonly SoundEvent BucketFillSulfurCube = Create("item.bucket.fill_sulfur_cube");
    public static readonly SoundEvent BucketFillTadpole = Create("item.bucket.fill_tadpole");
    public static readonly SoundEvent FishSwim = Create("entity.fish.swim");
    public static readonly SoundEvent CodAmbient = Create("entity.cod.ambient");
    public static readonly SoundEvent CodDeath = Create("entity.cod.death");
    public static readonly SoundEvent CodFlop = Create("entity.cod.flop");
    public static readonly SoundEvent CodHurt = Create("entity.cod.hurt");
    public static readonly SoundEvent SalmonAmbient = Create("entity.salmon.ambient");
    public static readonly SoundEvent SalmonDeath = Create("entity.salmon.death");
    public static readonly SoundEvent SalmonFlop = Create("entity.salmon.flop");
    public static readonly SoundEvent SalmonHurt = Create("entity.salmon.hurt");
    public static readonly SoundEvent PufferFishBlowOut = Create("entity.puffer_fish.blow_out");
    public static readonly SoundEvent PufferFishBlowUp = Create("entity.puffer_fish.blow_up");
    public static readonly SoundEvent PufferFishDeath = Create("entity.puffer_fish.death");
    public static readonly SoundEvent PufferFishFlop = Create("entity.puffer_fish.flop");
    public static readonly SoundEvent PufferFishHurt = Create("entity.puffer_fish.hurt");
    public static readonly SoundEvent PufferFishSting = Create("entity.puffer_fish.sting");
    public static readonly SoundEvent TropicalFishAmbient = Create("entity.tropical_fish.ambient");
    public static readonly SoundEvent TropicalFishDeath = Create("entity.tropical_fish.death");
    public static readonly SoundEvent TropicalFishFlop = Create("entity.tropical_fish.flop");
    public static readonly SoundEvent TropicalFishHurt = Create("entity.tropical_fish.hurt");
    public static readonly SoundEvent TadpoleDeath = Create("entity.tadpole.death");
    public static readonly SoundEvent TadpoleFlop = Create("entity.tadpole.flop");
    public static readonly SoundEvent TadpoleGrowUp = Create("entity.tadpole.grow_up");
    public static readonly SoundEvent TadpoleHurt = Create("entity.tadpole.hurt");
    public static readonly SoundEvent AxolotlAttack = Create("entity.axolotl.attack");
    public static readonly SoundEvent AxolotlDeath = Create("entity.axolotl.death");
    public static readonly SoundEvent AxolotlHurt = Create("entity.axolotl.hurt");
    public static readonly SoundEvent AxolotlIdleAir = Create("entity.axolotl.idle_air");
    public static readonly SoundEvent AxolotlIdleWater = Create("entity.axolotl.idle_water");
    public static readonly SoundEvent AxolotlSplash = Create("entity.axolotl.splash");
    public static readonly SoundEvent AxolotlSwim = Create("entity.axolotl.swim");
    public static readonly SoundEvent FrogAmbient = Create("entity.frog.ambient");
    public static readonly SoundEvent FrogDeath = Create("entity.frog.death");
    public static readonly SoundEvent FrogEat = Create("entity.frog.eat");
    public static readonly SoundEvent FrogHurt = Create("entity.frog.hurt");
    public static readonly SoundEvent FrogStep = Create("entity.frog.step");
    public static readonly SoundEvent TntPrimed = Create("entity.tnt.primed");
    public static readonly SoundEvent GoldenDandelionUse = Create("item.golden_dandelion.use");
    public static readonly SoundEvent GoldenDandelionUnuse = Create("item.golden_dandelion.unuse");

    //Sulfur cube sounds, maps to the vanilla SULFUR_CUBE_* constants
    public static readonly SoundEvent SulfurCubeAbsorb = Create("entity.sulfur_cube.absorb");
    public static readonly SoundEvent SulfurCubeBounce = Create("entity.sulfur_cube.bounce");
    public static readonly SoundEvent SulfurCubeDeath = Create("entity.sulfur_cube.death");
    public static readonly SoundEvent SulfurCubeEject = Create("entity.sulfur_cube.eject");
    public static readonly SoundEvent SulfurCubeHurt = Create("entity.sulfur_cube.hurt");
    public static readonly SoundEvent SulfurCubeJump = Create("entity.sulfur_cube.jump");
    public static readonly SoundEvent SulfurCubeSquish = Create("entity.sulfur_cube.squish");
    public static readonly SoundEvent SulfurCubeSmallDeath = Create("entity.small_sulfur_cube.death");
    public static readonly SoundEvent SulfurCubeSmallHurt = Create("entity.small_sulfur_cube.hurt");
    public static readonly SoundEvent SulfurCubeSmallJump = Create("entity.small_sulfur_cube.jump");
    public static readonly SoundEvent SulfurCubeSmallSquish = Create("entity.small_sulfur_cube.squish");
    public static readonly SoundEvent SulfurCubeSmallEat = Create("entity.small_sulfur_cube.eat");
    public static readonly SoundEvent SulfurCubeBouncyHit = Create("entity.sulfur_cube.bouncy.hit");
    public static readonly SoundEvent SulfurCubeBouncyPush = Create("entity.sulfur_cube.bouncy.push");
    public static readonly SoundEvent SulfurCubeSlowBouncyHit = Create("entity.sulfur_cube.slow_bouncy.hit");
    public static readonly SoundEvent SulfurCubeSlowBouncyPush = Create("entity.sulfur_cube.slow_bouncy.push");
    public static readonly SoundEvent SulfurCubeSlowFlatHit = Create("entity.sulfur_cube.slow_flat.hit");
    public static readonly SoundEvent SulfurCubeSlowFlatPush = Create("entity.sulfur_cube.slow_flat.push");
    public static readonly SoundEvent SulfurCubeFastFlatHit = Create("entity.sulfur_cube.fast_flat.hit");
    public static readonly SoundEvent SulfurCubeFastFlatPush = Create("entity.sulfur_cube.fast_flat.push");
    public static readonly SoundEvent SulfurCubeLightHit = Create("entity.sulfur_cube.light.hit");
    public static readonly SoundEvent SulfurCubeLightPush = Create("entity.sulfur_cube.light.push");
    public static readonly SoundEvent SulfurCubeFastSlidingHit = Create("entity.sulfur_cube.fast_sliding.hit");
    public static readonly SoundEvent SulfurCubeFastSlidingPush = Create("entity.sulfur_cube.fast_sliding.push");
    public static readonly SoundEvent SulfurCubeSlowSlidingHit = Create("entity.sulfur_cube.slow_sliding.hit");
    public static readonly SoundEvent SulfurCubeSlowSlidingPush = Create("entity.sulfur_cube.slow_sliding.push");
    public static readonly SoundEvent SulfurCubeStickyHit = Create("entity.sulfur_cube.sticky.hit");
    public static readonly SoundEvent SulfurCubeStickyPush = Create("entity.sulfur_cube.sticky.push");
    public static readonly SoundEvent SulfurCubeHighResistanceHit = Create("entity.sulfur_cube.high_resistance.hit");
    public static readonly SoundEvent SulfurCubeHighResistancePush = Create("entity.sulfur_cube.high_resistance.push");
    public static readonly SoundEvent SulfurCubeExplosiveHit = Create("entity.sulfur_cube.explosive.hit");
    public static readonly SoundEvent SulfurCubeExplosivePush = Create("entity.sulfur_cube.explosive.push");
    public static readonly SoundEvent SulfurCubeHotHit = Create("entity.sulfur_cube.hot.hit");
    public static readonly SoundEvent SulfurCubeHotPush = Create("entity.sulfur_cube.hot.push");

    //Slime sounds, maps to the vanilla SLIME_* constants
    public static readonly SoundEvent SlimeAttack = Create("entity.slime.attack");
    public static readonly SoundEvent SlimeDeath = Create("entity.slime.death");
    public static readonly SoundEvent SlimeDeathSmall = Create("entity.slime.death_small");
    public static readonly SoundEvent SlimeHurt = Create("entity.slime.hurt");
    public static readonly SoundEvent SlimeHurtSmall = Create("entity.slime.hurt_small");
    public static readonly SoundEvent SlimeJump = Create("entity.slime.jump");
    public static readonly SoundEvent SlimeJumpSmall = Create("entity.slime.jump_small");
    public static readonly SoundEvent SlimeSquish = Create("entity.slime.squish");
    public static readonly SoundEvent SlimeSquishSmall = Create("entity.slime.squish_small");

    //Magma cube sounds, maps to the vanilla MAGMA_CUBE_* constants
    public static readonly SoundEvent MagmaCubeDeath = Create("entity.magma_cube.death");
    public static readonly SoundEvent MagmaCubeDeathSmall = Create("entity.magma_cube.death_small");
    public static readonly SoundEvent MagmaCubeHurt = Create("entity.magma_cube.hurt");
    public static readonly SoundEvent MagmaCubeHurtSmall = Create("entity.magma_cube.hurt_small");
    public static readonly SoundEvent MagmaCubeJump = Create("entity.magma_cube.jump");
    public static readonly SoundEvent MagmaCubeSquish = Create("entity.magma_cube.squish");
    public static readonly SoundEvent MagmaCubeSquishSmall = Create("entity.magma_cube.squish_small");

    //Create builds an event under the default namespace from the vanilla sound path
    private static SoundEvent Create(string path) => new(Identifier.WithDefaultNamespace(path));
}
