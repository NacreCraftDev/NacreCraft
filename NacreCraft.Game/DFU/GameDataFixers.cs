using System;
using System.Collections.Generic;
using NacreCraft.DataFixer;
using NacreCraft.DataFixer.Schemas;
using DF = NacreCraft.DataFixer.Fixes;
using DFS = NacreCraft.DataFixer.Schemas;
using GF = NacreCraft.Game.DFU.Fixes;
using GS = NacreCraft.Game.DFU.Schemas;
using Schema = NacreCraft.DataFixer.Schemas.Schema;

namespace NacreCraft.Game.DFU;

//GameDataFixers business-layer DFU registrar
//The DFU core only provides the framework and does not register schemas or fixes on its own
//This class registers the 1.20.2 (3448) to 26.2 (4903) schema/fix chain in vanilla order
//Vanilla reuses SAME_NAMESPACED for versions without schema changes; the NC schema nodes stay as ported
public static class GameDataFixers
{
    //Current world data version, aligned with Minecraft 26.2
    public const int CurrentDataVersion = 4903;

    //Backward-compatible alias for callers built against the original 1.21.4 chain name
    public const int V1_21_VERSION = CurrentDataVersion;

    //BuildV1_21Fixer builds the complete 3448..4899 schema/fix chain and returns a DataFixer instance
    public static NacreCraft.DataFixer.DataFixer BuildV1_21Fixer()
        => BuildWorldFixers().Fixer;

    //BuildWorldFixers builds the data and file fixers together so file-level fixes share the same schemas and fixer
    public static (NacreCraft.DataFixer.DataFixer Fixer, NacreCraft.Game.Util.FileFix.FileFixerUpper FileFixerUpper) BuildWorldFixers()
    {
        var builder = new DataFixerBuilder(CurrentDataVersion);
        var fileBuilder = new NacreCraft.Game.Util.FileFix.FileFixerUpper.Builder(CurrentDataVersion);

        //Pre-1.20.2 foundation nodes kept from the original chain
        builder.AddSchema(99, 0, (key, parent) => new DFS.V1Foundation(key, parent));
        var v2505 = builder.AddSchema(2505, 0, (key, parent) => new DFS.V2505(key, parent));

        //1.20.2 to 26.2 schemas, in vanilla DataFixers.addFixers order
        var v3448 = builder.AddSchema(3448, 0, (key, parent) => new GS.V3448(key, parent));
        var v3450 = SameSchema(builder, 3450);
        var v3451 = SameSchema(builder, 3451);
        var v3459 = SameSchema(builder, 3459);
        var v3564 = SameSchema(builder, 3564);
        var v3564_1 = SameSchema(builder, 3564, 1);
        var v3565 = SameSchema(builder, 3565);
        var v3566 = SameSchema(builder, 3566);
        var v3568 = SameSchema(builder, 3568);
        var v3682 = SameSchema(builder, 3682);
        var v3683 = SameSchema(builder, 3683);
        var v3685 = builder.AddSchema(3685, 0, (key, parent) => new GS.V3685(key, parent));
        var v3689 = SameSchema(builder, 3689);
        var v3692 = SameSchema(builder, 3692);
        var v3799 = SameSchema(builder, 3799);
        var v3800 = SameSchema(builder, 3800);
        var v3803 = SameSchema(builder, 3803);
        var v3807 = SameSchema(builder, 3807);
        var v3807_1 = SameSchema(builder, 3807, 1);
        var v3808 = SameSchema(builder, 3808);
        var v3808_1 = SameSchema(builder, 3808, 1);
        var v3808_2 = SameSchema(builder, 3808, 2);
        var v3809 = SameSchema(builder, 3809);
        var v3812 = SameSchema(builder, 3812);
        var v3813 = SameSchema(builder, 3813);
        var v3814 = SameSchema(builder, 3814);
        var v3816 = SameSchema(builder, 3816);
        var v3818 = SameSchema(builder, 3818);
        var v3818_1 = SameSchema(builder, 3818, 1);
        var v3818_2 = SameSchema(builder, 3818, 2);
        var v3818_3 = builder.AddSchema(3818, 3, (key, parent) => new GS.V3818_3(key, parent));
        var v3818_4 = SameSchema(builder, 3818, 4);
        var v3818_5 = SameSchema(builder, 3818, 5);
        var v3818_6 = SameSchema(builder, 3818, 6);
        var v3820 = SameSchema(builder, 3820);
        var v3825 = builder.AddSchema(3825, 0, (key, parent) => new GS.V3825(key, parent));
        var v3828 = SameSchema(builder, 3828);
        var v3833 = SameSchema(builder, 3833);
        var v3938 = builder.AddSchema(3938, 0, (key, parent) => new GS.V3938(key, parent));
        var v3939 = SameSchema(builder, 3939);
        var v3943 = SameSchema(builder, 3943);
        var v3945 = SameSchema(builder, 3945);
        var v4054 = SameSchema(builder, 4054);
        var v4055 = SameSchema(builder, 4055);
        var v4057 = SameSchema(builder, 4057);
        var v4059 = builder.AddSchema(4059, 0, (key, parent) => new GS.V4059(key, parent));
        var v4061 = SameSchema(builder, 4061);
        var v4064 = SameSchema(builder, 4064);
        var v4067 = builder.AddSchema(4067, 0, (key, parent) => new GS.V4067(key, parent));
        var v4068 = SameSchema(builder, 4068);
        var v4070 = builder.AddSchema(4070, 0, (key, parent) => new DFS.V4070(key, parent));
        var v4071 = builder.AddSchema(4071, 0, (key, parent) => new DFS.V4071(key, parent));
        var v4081 = SameSchema(builder, 4081);
        var v4173 = SameSchema(builder, 4173);
        var v4175 = SameSchema(builder, 4175);
        var v4176 = SameSchema(builder, 4176);
        var v4180 = SameSchema(builder, 4180);
        var v4181 = SameSchema(builder, 4181);
        var v4187 = SameSchema(builder, 4187);
        var v4290 = builder.AddSchema(4290, 0, (key, parent) => new DFS.V4290(key, parent));
        var v4291 = SameSchema(builder, 4291);
        var v4292 = builder.AddSchema(4292, 0, (key, parent) => new DFS.V4292(key, parent));
        var v4293 = SameSchema(builder, 4293);
        var v4294 = SameSchema(builder, 4294);
        var v4296 = SameSchema(builder, 4296);
        var v4297 = SameSchema(builder, 4297);
        var v4299 = SameSchema(builder, 4299);
        var v4300 = builder.AddSchema(4300, 0, (key, parent) => new GS.V4300(key, parent));
        var v4301 = builder.AddSchema(4301, 0, (key, parent) => new DFS.V4301(key, parent));
        var v4302 = builder.AddSchema(4302, 0, (key, parent) => new DFS.V4302(key, parent));
        var v4303 = SameSchema(builder, 4303);
        var v4305 = SameSchema(builder, 4305);
        var v4306 = builder.AddSchema(4306, 0, (key, parent) => new GS.V4306(key, parent));
        var v4307 = builder.AddSchema(4307, 0, (key, parent) => new GS.V4307(key, parent));
        var v4309 = SameSchema(builder, 4309);
        var v4311 = SameSchema(builder, 4311);
        var v4312 = builder.AddSchema(4312, 0, (key, parent) => new GS.V4312(key, parent));
        var v4314 = SameSchema(builder, 4314);
        var v4420 = builder.AddSchema(4420, 0, (key, parent) => new DFS.V4420(key, parent));
        var v4421 = builder.AddSchema(4421, 0, (key, parent) => new DFS.V4421(key, parent));
        var v4424 = SameSchema(builder, 4424);
        var v4531 = builder.AddSchema(4531, 0, (key, parent) => new DFS.V4531(key, parent));
        var v4532 = builder.AddSchema(4532, 0, (key, parent) => new DFS.V4532(key, parent));
        var v4533 = builder.AddSchema(4533, 0, (key, parent) => new DFS.V4533(key, parent));
        var v4535 = SameSchema(builder, 4535);
        var v4537 = SameSchema(builder, 4537);
        var v4541 = SameSchema(builder, 4541);
        var v4543 = builder.AddSchema(4543, 0, (key, parent) => new DFS.V4543(key, parent));
        var v4544 = SameSchema(builder, 4544);
        var v4548 = SameSchema(builder, 4548);
        var v4648 = builder.AddSchema(4648, 0, (key, parent) => new DFS.V4648(key, parent));
        var v4649 = SameSchema(builder, 4649);
        var v4650 = SameSchema(builder, 4650);
        var v4651 = SameSchema(builder, 4651);
        var v4656 = builder.AddSchema(4656, 0, (key, parent) => new DFS.V4656(key, parent));
        var v4657 = SameSchema(builder, 4657);
        var v4658 = SameSchema(builder, 4658);
        var v4661 = SameSchema(builder, 4661);
        var v4763 = SameSchema(builder, 4763);
        var v4766 = SameSchema(builder, 4766);
        var v4769 = SameSchema(builder, 4769);
        var v4771 = builder.AddSchema(4771, 0, (key, parent) => new DFS.V4771(key, parent));
        var v4881 = builder.AddSchema(4881, 0, (key, parent) => new DFS.V4881(key, parent));
        var v4882 = SameSchema(builder, 4882);
        var v4885 = builder.AddSchema(4885, 0, (key, parent) => new DFS.V4885(key, parent));
        var v4888 = SameSchema(builder, 4888);
        var v4892 = SameSchema(builder, 4892);

        //1.20.2 fixes
        builder.AddFixer(new GF.DecoratedPotFieldRenameFix(v3448));
        builder.AddFixer(new DF.RemapChunkStatusFix(v3450, "Remove liquid_carvers and heightmap chunk statuses", id =>
            id switch
            {
                "minecraft:liquid_carvers" => "minecraft:carvers",
                "minecraft:heightmaps" => "minecraft:spawn",
                _ => id,
            }));
        builder.AddFixer(new DF.LegacyDragonFightFix(v3459));
        builder.AddFixer(new DF.DropInvalidSignDataFix(v3564, "minecraft:sign"));
        builder.AddFixer(new DF.DropInvalidSignDataFix(v3564_1, "minecraft:hanging_sign"));
        builder.AddFixer(new DF.RandomSequenceSettingsFix(v3565));
        builder.AddFixer(new DF.ScoreboardDisplaySlotFix(v3566));
        builder.AddFixer(new DF.MobEffectIdFix(v3568));
        builder.AddFixer(new DF.ChunkDeleteLightFix(v3451));
        builder.AddFixer(new GF.MemoryExpiryDataFix(v2505, "minecraft:villager"));

        //1.20.5 / 1.21
        builder.AddFixer(new DF.AddNewChoices(v3682, "Added Crafter", DF.References.BlockEntity));
        builder.AddFixer(new DF.PrimedTntBlockStateFixer(v3683));
        builder.AddFixer(new GF.FixProjectileStoredItem(v3685));
        builder.AddFixer(new DF.AddNewChoices(v3689, "Added Breeze", DF.References.Entity));
        builder.AddFixer(new DF.AddNewChoices(v3689, "Added Trial Spawner", DF.References.BlockEntity));
        builder.AddFixer(DF.BlockRenameFix.Create(v3692, "Rename grass block to short_grass",
            id => id == "minecraft:grass" ? "minecraft:short_grass" : id));
        builder.AddFixer(DF.ItemRenameFix.Create(v3692, "Rename grass item to short_grass",
            id => id == "minecraft:grass" ? "minecraft:short_grass" : id));
        builder.AddFixer(new DF.AddNewChoices(v3799, "Added Armadillo", DF.References.Entity));
        builder.AddFixer(DF.ItemRenameFix.Create(v3800, "Rename scute item to turtle_scute",
            id => id == "minecraft:scute" ? "minecraft:turtle_scute" : id));
        builder.AddFixer(new GF.RenameEnchantmentsFix(v3803, "Rename sweeping enchant to sweeping_edge",
            new Dictionary<string, string> { ["minecraft:sweeping"] = "minecraft:sweeping_edge" }));
        builder.AddFixer(new DF.AddNewChoices(v3807, "Added Vault", DF.References.BlockEntity));
        builder.AddFixer(new DF.MapBannerBlockPosFormatFix(v3807_1));
        builder.AddFixer(new DF.HorseBodyArmorItemFix(v3808, "minecraft:horse", "ArmorItem", true));
        builder.AddFixer(new DF.HorseBodyArmorItemFix(v3808_1, "minecraft:llama", "DecorItem", false));
        builder.AddFixer(new DF.HorseBodyArmorItemFix(v3808_2, "minecraft:trader_llama", "DecorItem", false));
        builder.AddFixer(new DF.ChestedHorsesInventoryZeroIndexingFix(v3809));
        builder.AddFixer(new DF.FixWolfHealth(v3812));
        builder.AddFixer(new DF.BlockPosFormatAndRenamesFix(v3813));
        builder.AddFixer(new GF.AttributesRenameLegacy(v3814, "Rename jump strength attribute",
            id => id == "minecraft:horse.jump_strength" ? "minecraft:generic.jump_strength" : id));
        builder.AddFixer(new DF.AddNewChoices(v3816, "Added Bogged", DF.References.Entity));
        builder.AddFixer(new DF.BeehiveFieldRenameFix(v3818));
        builder.AddFixer(new DF.EmptyItemInHotbarFix(v3818));
        builder.AddFixer(new DF.BannerPatternFormatFix(v3818_1));
        builder.AddFixer(new DF.TippedArrowPotionToItemFix(v3818_2));
        builder.AddFixer(new DF.WriteAndReadFix(v3818_3, "Inject data component types", DF.References.DataComponents));
        builder.AddFixer(new DF.ParticleUnflatteningFix(v3818_4));
        builder.AddFixer(new DF.ItemStackComponentizationFix(v3818_5));
        builder.AddFixer(new DF.AreaEffectCloudPotionFix(v3818_6));
        builder.AddFixer(new DF.PlayerHeadBlockProfileFix(v3820));
        builder.AddFixer(new GF.LodestoneCompassComponentFix(v3820));
        builder.AddFixer(new DF.ItemStackCustomNameToOverrideComponentFix(v3825));
        builder.AddFixer(new DF.BannerEntityCustomNameToOverrideComponentFix(v3825));
        builder.AddFixer(new GF.TrialSpawnerConfigFix(v3825));
        builder.AddFixer(new DF.AddNewChoices(v3825, "Added Ominous Item Spawner", DF.References.Entity));
        builder.AddFixer(new DF.EmptyItemInVillagerTradeFix(v3828));
        builder.AddFixer(new DF.RemoveEmptyItemInBrushableBlockFix(v3833));
        builder.AddFixer(new GF.ProjectileStoredWeaponFix(v3938));
        builder.AddFixer(new GF.FeatureFlagRemoveFix(v3939, "Remove 1.21 feature toggle",
            new HashSet<string> { "minecraft:update_1_21" }));
        builder.AddFixer(new DF.OptionsMenuBlurrinessFix(v3943));
        builder.AddFixer(new GF.AttributeModifierIdFix(v3945));
        builder.AddFixer(new GF.JukeboxTicksSinceSongStartedFix(v3945));

        //1.21.2 / 1.21.4
        builder.AddFixer(new DF.OminousBannerRarityFix(v4054));
        builder.AddFixer(new GF.AttributeIdPrefixFix(v4055));
        builder.AddFixer(new GF.CarvingStepRemoveFix(v4057));
        builder.AddFixer(new GF.FoodToConsumableFix(v4059));
        builder.AddFixer(new GF.TrialSpawnerConfigInRegistryFix(v4061));
        builder.AddFixer(new DF.FireResistantToDamageResistantComponentFix(v4064));
        builder.AddFixer(new GF.BoatSplitFix(v4067));
        builder.AddFixer(new GF.FeatureFlagRemoveFix(v4067, "Remove Bundle experimental feature flag",
            new HashSet<string> { "minecraft:bundle" }));
        builder.AddFixer(new GF.LockComponentPredicateFix(v4068));
        builder.AddFixer(new GF.ContainerBlockEntityLockPredicateFix(v4068));
        builder.AddFixer(new DF.AddNewChoices(v4070, "Added Pale Oak Boat and Pale Oak Chest Boat", DF.References.Entity));
        builder.AddFixer(new DF.AddNewChoices(v4071, "Added Creaking", DF.References.Entity));
        builder.AddFixer(new DF.AddNewChoices(v4071, "Added Creaking Heart", DF.References.BlockEntity));
        builder.AddFixer(new GF.EntitySalmonSizeFix(v4081));

        //1.21.5 - 1.21.8
        builder.AddFixer(new DF.EntityFieldsRenameFix(v4173, "Rename TNT Minecart fuse", "minecraft:tnt_minecart",
            new Dictionary<string, string> { ["TNTFuse"] = "fuse" }));
        builder.AddFixer(new GF.EquippableAssetRenameFix(v4175));
        builder.AddFixer(new GF.CustomModelDataExpandFix(v4175));
        builder.AddFixer(new DF.InvalidBlockEntityLockFix(v4176));
        builder.AddFixer(new DF.InvalidLockComponentFix(v4176));
        builder.AddFixer(new GF.FeatureFlagRemoveFix(v4180, "Remove Winter Drop toggle",
            new HashSet<string> { "minecraft:winter_drop" }));
        builder.AddFixer(new DF.BlockEntityFurnaceBurnTimeFix(v4181, "minecraft:furnace"));
        builder.AddFixer(new DF.BlockEntityFurnaceBurnTimeFix(v4181, "minecraft:smoker"));
        builder.AddFixer(new DF.BlockEntityFurnaceBurnTimeFix(v4181, "minecraft:blast_furnace"));
        builder.AddFixer(new DF.EntityAttributeBaseValueFix(v4187, "Villager follow range fix undo", "minecraft:villager",
            "minecraft:follow_range", value => value == 48.0 ? 16.0 : value));
        builder.AddFixer(new DF.EntityAttributeBaseValueFix(v4187, "Bee follow range fix", "minecraft:bee",
            "minecraft:follow_range", value => value == 48.0 ? 16.0 : value));
        builder.AddFixer(new DF.EntityAttributeBaseValueFix(v4187, "Allay follow range fix", "minecraft:allay",
            "minecraft:follow_range", value => value == 48.0 ? 16.0 : value));
        builder.AddFixer(new DF.EntityAttributeBaseValueFix(v4187, "Llama follow range fix", "minecraft:llama",
            "minecraft:follow_range", value => value == 40.0 ? 16.0 : value));
        builder.AddFixer(new DF.EntityAttributeBaseValueFix(v4187, "Piglin Brute follow range fix", "minecraft:piglin_brute",
            "minecraft:follow_range", value => value == 16.0 ? 12.0 : value));
        builder.AddFixer(new DF.EntityAttributeBaseValueFix(v4187, "Warden follow range fix", "minecraft:warden",
            "minecraft:follow_range", value => value == 16.0 ? 24.0 : value));

        //1.21.9 - 1.21.11
        builder.AddFixer(new DF.UnflattenTextComponentFix(v4290));
        builder.AddFixer(new DF.LegacyHoverEventFix(v4291));
        builder.AddFixer(new DF.TextComponentStringifiedFlagsFix(v4291));
        builder.AddFixer(new DF.TextComponentHoverAndClickEventFix(v4292));
        builder.AddFixer(new GF.DropChancesFormatFix(v4293));
        builder.AddFixer(new DF.BlockPropertyRenameAndFix(v4294, "CreakingHeartBlockStateFix", "minecraft:creaking_heart",
            "active", "creaking_heart_state", value => value is "true" or "1b" or "1" ? "awake" : "uprooted"));
        builder.AddFixer(new DF.AreaEffectCloudDurationScaleFix(v4296));
        builder.AddFixer(new DF.ForcedChunkToTicketFix(v4297));
        builder.AddFixer(new DF.EntitySpawnerItemVariantComponentFix(v4299));
        builder.AddFixer(new GF.SaddleEquipmentSlotFix(v4300));
        builder.AddFixer(new DF.EquipmentFormatFix(v4301));
        builder.AddFixer(new DF.AddNewChoices(v4302, "Added Test and Test Instance Block Entities", DF.References.BlockEntity));
        builder.AddFixer(new DF.EntityFallDistanceFloatToDoubleFix(v4303, DF.References.Entity));
        builder.AddFixer(new DF.EntityFallDistanceFloatToDoubleFix(v4303, DF.References.Player));
        builder.AddFixer(new DF.BlockPropertyRenameAndFix(v4305, "rename test block mode", "minecraft:test_block",
            "test_block_mode", "mode", value => value));
        builder.AddFixer(new DF.ThrownPotionSplitFix(v4306));
        builder.AddFixer(new GF.TooltipDisplayComponentFix(v4307));
        builder.AddFixer(new DF.RaidRenamesDataFix(v4309));
        builder.AddFixer(new DF.ChunkTicketUnpackPosFix(v4309));
        builder.AddFixer(new DF.AdvancementsRenameFix(v4311, false, "Use lodestone category change",
            id => id == "minecraft:nether/use_lodestone" ? "minecraft:adventure/use_lodestone" : id));
        builder.AddFixer(new DF.PlayerEquipmentFix(v4312));
        builder.AddFixer(new DF.InlineBlockPosFormatFix(v4314));

        //26.x
        builder.AddFixer(new DF.NamedEntityConvertUncheckedFix(v4420, "AreaEffectCloudCustomParticleFix",
            DF.References.Entity, "minecraft:area_effect_cloud"));
        builder.AddFixer(new DF.AddNewChoices(v4421, "Added Happy Ghast", DF.References.Entity));
        builder.AddFixer(new GF.FeatureFlagRemoveFix(v4424, "Remove Locator Bar experimental feature flag",
            new HashSet<string> { "minecraft:locator_bar" }));
        builder.AddFixer(new DF.AddFieldFix(v4424, DF.References.Player, "style",
            field => field.CreateString("minecraft:default"), "locator_bar_icon"));
        builder.AddFixer(new DF.AddFieldFix(v4424, DF.References.Entity, "style",
            field => field.CreateString("minecraft:default"), "locator_bar_icon"));
        builder.AddFixer(new DF.AddNewChoices(v4531, "Added Copper Golem", DF.References.Entity));
        builder.AddFixer(new DF.AddNewChoices(v4532, "Added Copper Golem Statue Block Entity", DF.References.BlockEntity));
        builder.AddFixer(new DF.AddNewChoices(v4533, "Added Shelf", DF.References.BlockEntity));
        builder.AddFixer(new DF.CopperGolemWeatherStateFix(v4535));
        builder.AddFixer(new DF.ChunkDeleteLightFix(v4537));
        builder.AddFixer(DF.BlockRenameFix.Create(v4541, "Rename chain to iron_chain",
            id => id == "minecraft:chain" ? "minecraft:iron_chain" : id));
        builder.AddFixer(DF.ItemRenameFix.Create(v4541, "Rename chain to iron_chain",
            id => id == "minecraft:chain" ? "minecraft:iron_chain" : id));
        builder.AddFixer(new DF.AddNewChoices(v4543, "Added Mannequin", DF.References.Entity));
        builder.AddFixer(new DF.LegacyWorldBorderFix(v4544));
        builder.AddFixer(new DF.WorldSpawnDataFix(v4548));
        builder.AddFixer(new DF.PlayerRespawnDataFix(v4548));
        builder.AddFixer(new DF.AddNewChoices(v4648, "Added Nautilus and Zombie Nautilus", DF.References.Entity));
        builder.AddFixer(new DF.TridentAnimationFix(v4649));
        builder.AddFixer(new DF.DebugProfileOverlayReferenceFix(v4650));
        builder.AddFixer(new DF.OptionsGraphicsModeSplitFix(v4651, "cutoutLeaves", "false", "true", "true"));
        builder.AddFixer(new DF.OptionsGraphicsModeSplitFix(v4651, "weatherRadius", "5", "10", "10"));
        builder.AddFixer(new DF.OptionsGraphicsModeSplitFix(v4651, "vignette", "false", "true", "true"));
        builder.AddFixer(new DF.OptionsGraphicsModeSplitFix(v4651, "improvedTransparency", "false", "false", "true"));
        builder.AddFixer(new DF.OptionsSetGraphicsPresetToCustomFix(v4651));
        builder.AddFixer(new DF.AddNewChoices(v4656, "Added Parched and Camel Husk", DF.References.Entity));
        builder.AddFixer(new DF.WorldBorderWarningTimeFix(v4657));
        builder.AddFixer(new DF.GameRuleRegistryFix(v4658));
        builder.AddFixer(new DF.OptionsMusicToastFix(v4661, false));
        builder.AddFixer(new DF.DebugProfileLookingAtSplitFix(v4763));
        builder.AddFixer(new DF.VillagerSetVillagerDataFinalized(v4763));
        builder.AddFixer(new DF.ZombieVillagerSetVillagerDataFinalized(v4763));
        builder.AddFixer(new DF.DayTimeToClockFix(v4766));
        builder.AddFixer(new DF.NamespacedTypeRenameFix(v4769, "Rename stonecutter recipes", DF.References.Recipe,
            id => RenameFrom(DF.StonecutterRecipeRenameFix.RecipeRenames, id)));
        builder.AddFixer(new DF.AdvancementsRenameFix(v4769, false, "Rename stonecutter recipe advancements",
            id => RenameFrom(DF.StonecutterRecipeRenameFix.AdvancementRenames, id)));
        builder.AddFixer(new DF.LevelDatDifficultyFix(v4771));
        builder.AddFixer(new DF.LevelDatToSavedDataPreparationFix(v4771));
        builder.AddFixer(new DF.AddNewChoices(v4881, "Added Sulfur Cube", DF.References.Entity));
        builder.AddFixer(new DF.AddNewChoices(v4881, "Added Potent Sulfur", DF.References.BlockEntity));
        builder.AddFixer(new DF.BlendingDataFix(v4882));
        builder.AddFixer(new DF.RemoveBlockEntityTagFix(v4885, new HashSet<string> { "minecraft:bed" }));
        builder.AddFixer(new DF.RenameNameplateToNameTagFix(v4888));
        builder.AddFixer(new DF.OptionsForceDefaultGraphicsApiFix(v4892));

        //File-level schemas belong to the same fixer chain; register them before Build so schema 4899 is visible to the fixer
        var f4772 = fileBuilder.AddSchema(builder, 4772, Same);
        var f4773 = fileBuilder.AddSchema(builder, 4773, Same);
        var f4899 = fileBuilder.AddSchema(builder, 4899, Same);
        var result = builder.Build();
        var fixer = result.Fixer();

        //File-level fixes share the same fixer and schema instances
        fileBuilder.AddFixer(new NacreCraft.Game.Util.FileFix.Fixes.ResourcePackLocationFileFix(f4772, fixer));
        fileBuilder.AddFixer(new NacreCraft.Game.Util.FileFix.Fixes.DimensionStorageFileFix(f4772, fixer));
        fileBuilder.AddFixer(new NacreCraft.Game.Util.FileFix.Fixes.PlayerStorageFileFix(f4772, fixer));
        fileBuilder.AddFixer(new NacreCraft.Game.Util.FileFix.Fixes.LevelDatToSavedDataFileFix(f4772, fixer));
        fileBuilder.AddFixer(new NacreCraft.Game.Util.FileFix.Fixes.RemoveObsoleteFilesFileFix(f4772, fixer));
        fileBuilder.AddFixer(new NacreCraft.Game.Util.FileFix.Fixes.GeneratedStructuresRenameFileFix(f4773, fixer));
        fileBuilder.AddFixer(new NacreCraft.Game.Util.FileFix.Fixes.ReenableSpectatorsGenerateChunksInHardcoreWorldsFileFix(f4899, fixer));

        return (fixer, fileBuilder.Build(result));
    }

    //SameSchema adds a schema node with unchanged types; versions without a ported schema class use this
    private static Schema SameSchema(DataFixerBuilder builder, int version, int subVersion = 0)
        => builder.AddSchema(version, subVersion, Same);

    //Same schema factory for versions whose types did not change, maps to vanilla SAME_NAMESPACED
    private static Schema Same(int key, Schema? parent) => new(key, parent);

    private static string RenameFrom(IReadOnlyDictionary<string, string> renames, string id)
        => renames.TryGetValue(id, out var renamed) ? renamed : id;
}
