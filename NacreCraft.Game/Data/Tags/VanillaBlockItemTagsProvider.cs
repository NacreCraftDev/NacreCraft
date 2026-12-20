using NacreCraft.Game.Data;
using NacreCraft.Game.Data.Tags;
using NacreCraft.Game.World.References;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//VanillaBlockItemTagsProvider populates the paired block/item tags, maps to net.minecraft.data.tags.VanillaBlockItemTagsProvider
public sealed class VanillaBlockItemTagsProvider : BlockItemTagsProvider
{
    public VanillaBlockItemTagsProvider(Func<BlockItemTagId, CombinedAppender> tagSupplier) : base(tagSupplier)
    {
    }

    protected override void Run()
    {
        var smallFlowersInteractingWithBees = new BlockItemId[] {BlockItemIds.Dandelion, BlockItemIds.OpenEyeblossom, BlockItemIds.Poppy, BlockItemIds.BlueOrchid, BlockItemIds.Allium, BlockItemIds.AzureBluet, BlockItemIds.RedTulip, BlockItemIds.OrangeTulip, BlockItemIds.WhiteTulip, BlockItemIds.PinkTulip, BlockItemIds.OxeyeDaisy, BlockItemIds.Cornflower, BlockItemIds.LilyOfTheValley, BlockItemIds.WitherRose, BlockItemIds.Torchflower};
        var otherFlowers = new BlockItemId[] {BlockItemIds.Sunflower, BlockItemIds.Lilac, BlockItemIds.Peony, BlockItemIds.RoseBush, BlockItemIds.PitcherPlant, BlockItemIds.FloweringAzaleaLeaves, BlockItemIds.FloweringAzalea, BlockItemIds.MangrovePropagule, BlockItemIds.CherryLeaves, BlockItemIds.PinkPetals, BlockItemIds.Wildflowers, BlockItemIds.ChorusFlower, BlockItemIds.SporeBlossom, BlockItemIds.CactusFlower};
        Tag(BlockItemTags.Wool).AddAll(BlockItemIds.Wool);
        Tag(BlockItemTags.Planks).Add(BlockItemIds.OakPlanks, BlockItemIds.SprucePlanks, BlockItemIds.BirchPlanks, BlockItemIds.JunglePlanks, BlockItemIds.AcaciaPlanks, BlockItemIds.DarkOakPlanks, BlockItemIds.PaleOakPlanks, BlockItemIds.CrimsonPlanks, BlockItemIds.WarpedPlanks, BlockItemIds.MangrovePlanks, BlockItemIds.BambooPlanks, BlockItemIds.CherryPlanks);
        Tag(BlockItemTags.StoneBricks).Add(BlockItemIds.StoneBricks, BlockItemIds.MossyStoneBricks, BlockItemIds.CrackedStoneBricks, BlockItemIds.ChiseledStoneBricks);
        Tag(BlockItemTags.WoodenButtons).Add(BlockItemIds.OakButton, BlockItemIds.SpruceButton, BlockItemIds.BirchButton, BlockItemIds.JungleButton, BlockItemIds.AcaciaButton, BlockItemIds.DarkOakButton, BlockItemIds.PaleOakButton, BlockItemIds.CrimsonButton, BlockItemIds.WarpedButton, BlockItemIds.MangroveButton, BlockItemIds.BambooButton, BlockItemIds.CherryButton);
        Tag(BlockItemTags.StoneButtons).Add(BlockItemIds.StoneButton, BlockItemIds.PolishedBlackstoneButton);
        Tag(BlockItemTags.Buttons).AddTag(BlockItemTags.WoodenButtons).AddTag(BlockItemTags.StoneButtons);
        Tag(BlockItemTags.WoolCarpets).AddAll(BlockItemIds.Carpet);
        Tag(BlockItemTags.WoodenDoors).Add(BlockItemIds.OakDoor, BlockItemIds.SpruceDoor, BlockItemIds.BirchDoor, BlockItemIds.JungleDoor, BlockItemIds.AcaciaDoor, BlockItemIds.DarkOakDoor, BlockItemIds.PaleOakDoor, BlockItemIds.CrimsonDoor, BlockItemIds.WarpedDoor, BlockItemIds.MangroveDoor, BlockItemIds.BambooDoor, BlockItemIds.CherryDoor);
        Tag(BlockItemTags.WoodenStairs).Add(BlockItemIds.OakStairs, BlockItemIds.SpruceStairs, BlockItemIds.BirchStairs, BlockItemIds.JungleStairs, BlockItemIds.AcaciaStairs, BlockItemIds.DarkOakStairs, BlockItemIds.PaleOakStairs, BlockItemIds.CrimsonStairs, BlockItemIds.WarpedStairs, BlockItemIds.MangroveStairs, BlockItemIds.BambooStairs, BlockItemIds.CherryStairs);
        Tag(BlockItemTags.WoodenSlabs).Add(BlockItemIds.OakSlab, BlockItemIds.SpruceSlab, BlockItemIds.BirchSlab, BlockItemIds.JungleSlab, BlockItemIds.AcaciaSlab, BlockItemIds.DarkOakSlab, BlockItemIds.PaleOakSlab, BlockItemIds.CrimsonSlab, BlockItemIds.WarpedSlab, BlockItemIds.MangroveSlab, BlockItemIds.BambooSlab, BlockItemIds.CherrySlab);
        Tag(BlockItemTags.WoodenFences).Add(BlockItemIds.OakFence, BlockItemIds.AcaciaFence, BlockItemIds.DarkOakFence, BlockItemIds.PaleOakFence, BlockItemIds.SpruceFence, BlockItemIds.BirchFence, BlockItemIds.JungleFence, BlockItemIds.CrimsonFence, BlockItemIds.WarpedFence, BlockItemIds.MangroveFence, BlockItemIds.BambooFence, BlockItemIds.CherryFence);
        Tag(BlockItemTags.FenceGates).Add(BlockItemIds.AcaciaFenceGate, BlockItemIds.BirchFenceGate, BlockItemIds.DarkOakFenceGate, BlockItemIds.PaleOakFenceGate, BlockItemIds.JungleFenceGate, BlockItemIds.OakFenceGate, BlockItemIds.SpruceFenceGate, BlockItemIds.CrimsonFenceGate, BlockItemIds.WarpedFenceGate, BlockItemIds.MangroveFenceGate, BlockItemIds.BambooFenceGate, BlockItemIds.CherryFenceGate);
        Tag(BlockItemTags.WoodenPressurePlates).Add(BlockItemIds.OakPressurePlate, BlockItemIds.SprucePressurePlate, BlockItemIds.BirchPressurePlate, BlockItemIds.JunglePressurePlate, BlockItemIds.AcaciaPressurePlate, BlockItemIds.DarkOakPressurePlate, BlockItemIds.PaleOakPressurePlate, BlockItemIds.CrimsonPressurePlate, BlockItemIds.WarpedPressurePlate, BlockItemIds.MangrovePressurePlate, BlockItemIds.BambooPressurePlate, BlockItemIds.CherryPressurePlate);
        Tag(BlockItemTags.Doors).AddTag(BlockItemTags.WoodenDoors).AddAll(BlockItemIds.CopperDoor).Add(BlockItemIds.IronDoor);
        Tag(BlockItemTags.Saplings).Add(BlockItemIds.OakSapling, BlockItemIds.SpruceSapling, BlockItemIds.BirchSapling, BlockItemIds.JungleSapling, BlockItemIds.AcaciaSapling, BlockItemIds.DarkOakSapling, BlockItemIds.PaleOakSapling, BlockItemIds.Azalea, BlockItemIds.FloweringAzalea, BlockItemIds.MangrovePropagule, BlockItemIds.CherrySapling);
        Tag(BlockItemTags.BambooBlocks).Add(BlockItemIds.BambooBlock, BlockItemIds.StrippedBambooBlock);
        Tag(BlockItemTags.OakLogs).Add(BlockItemIds.OakLog, BlockItemIds.OakWood, BlockItemIds.StrippedOakLog, BlockItemIds.StrippedOakWood);
        Tag(BlockItemTags.DarkOakLogs).Add(BlockItemIds.DarkOakLog, BlockItemIds.DarkOakWood, BlockItemIds.StrippedDarkOakLog, BlockItemIds.StrippedDarkOakWood);
        Tag(BlockItemTags.PaleOakLogs).Add(BlockItemIds.PaleOakLog, BlockItemIds.PaleOakWood, BlockItemIds.StrippedPaleOakLog, BlockItemIds.StrippedPaleOakWood);
        Tag(BlockItemTags.BirchLogs).Add(BlockItemIds.BirchLog, BlockItemIds.BirchWood, BlockItemIds.StrippedBirchLog, BlockItemIds.StrippedBirchWood);
        Tag(BlockItemTags.AcaciaLogs).Add(BlockItemIds.AcaciaLog, BlockItemIds.AcaciaWood, BlockItemIds.StrippedAcaciaLog, BlockItemIds.StrippedAcaciaWood);
        Tag(BlockItemTags.SpruceLogs).Add(BlockItemIds.SpruceLog, BlockItemIds.SpruceWood, BlockItemIds.StrippedSpruceLog, BlockItemIds.StrippedSpruceWood);
        Tag(BlockItemTags.MangroveLogs).Add(BlockItemIds.MangroveLog, BlockItemIds.MangroveWood, BlockItemIds.StrippedMangroveLog, BlockItemIds.StrippedMangroveWood);
        Tag(BlockItemTags.JungleLogs).Add(BlockItemIds.JungleLog, BlockItemIds.JungleWood, BlockItemIds.StrippedJungleLog, BlockItemIds.StrippedJungleWood);
        Tag(BlockItemTags.CherryLogs).Add(BlockItemIds.CherryLog, BlockItemIds.CherryWood, BlockItemIds.StrippedCherryLog, BlockItemIds.StrippedCherryWood);
        Tag(BlockItemTags.CrimsonStems).Add(BlockItemIds.CrimsonStem, BlockItemIds.StrippedCrimsonStem, BlockItemIds.CrimsonHyphae, BlockItemIds.StrippedCrimsonHyphae);
        Tag(BlockItemTags.WarpedStems).Add(BlockItemIds.WarpedStem, BlockItemIds.StrippedWarpedStem, BlockItemIds.WarpedHyphae, BlockItemIds.StrippedWarpedHyphae);
        Tag(BlockItemTags.WartBlocks).Add(BlockItemIds.NetherWartBlock, BlockItemIds.WarpedWartBlock);
        Tag(BlockItemTags.LogsThatBurn).AddTag(BlockItemTags.DarkOakLogs).AddTag(BlockItemTags.PaleOakLogs).AddTag(BlockItemTags.OakLogs).AddTag(BlockItemTags.AcaciaLogs).AddTag(BlockItemTags.BirchLogs).AddTag(BlockItemTags.JungleLogs).AddTag(BlockItemTags.SpruceLogs).AddTag(BlockItemTags.MangroveLogs).AddTag(BlockItemTags.CherryLogs);
        Tag(BlockItemTags.Logs).AddTag(BlockItemTags.LogsThatBurn).AddTag(BlockItemTags.CrimsonStems).AddTag(BlockItemTags.WarpedStems);
        Tag(BlockItemTags.Sand).Add(BlockItemIds.Sand, BlockItemIds.RedSand, BlockItemIds.SuspiciousSand);
        Tag(BlockItemTags.SmeltsToGlass).Add(BlockItemIds.Sand, BlockItemIds.RedSand);
        Tag(BlockItemTags.Slabs).AddTag(BlockItemTags.WoodenSlabs).Add(BlockItemIds.BambooMosaicSlab).Add(BlockItemIds.StoneSlab, BlockItemIds.SmoothStoneSlab, BlockItemIds.StoneBrickSlab, BlockItemIds.SandstoneSlab, BlockItemIds.PurpurSlab, BlockItemIds.QuartzSlab, BlockItemIds.RedSandstoneSlab, BlockItemIds.BrickSlab, BlockItemIds.CobblestoneSlab, BlockItemIds.NetherBrickSlab, BlockItemIds.PetrifiedOakSlab, BlockItemIds.PrismarineSlab, BlockItemIds.PrismarineBrickSlab, BlockItemIds.DarkPrismarineSlab, BlockItemIds.PolishedGraniteSlab, BlockItemIds.SmoothRedSandstoneSlab, BlockItemIds.MossyStoneBrickSlab, BlockItemIds.PolishedDioriteSlab, BlockItemIds.MossyCobblestoneSlab, BlockItemIds.EndStoneBrickSlab, BlockItemIds.SmoothSandstoneSlab, BlockItemIds.SmoothQuartzSlab, BlockItemIds.GraniteSlab, BlockItemIds.AndesiteSlab, BlockItemIds.RedNetherBrickSlab, BlockItemIds.PolishedAndesiteSlab, BlockItemIds.DioriteSlab, BlockItemIds.CutSandstoneSlab, BlockItemIds.CutRedSandstoneSlab, BlockItemIds.BlackstoneSlab, BlockItemIds.PolishedBlackstoneBrickSlab, BlockItemIds.PolishedBlackstoneSlab, BlockItemIds.CobbledDeepslateSlab, BlockItemIds.PolishedDeepslateSlab, BlockItemIds.DeepslateTileSlab, BlockItemIds.DeepslateBrickSlab, BlockItemIds.MudBrickSlab, BlockItemIds.TuffSlab, BlockItemIds.PolishedTuffSlab, BlockItemIds.TuffBrickSlab, BlockItemIds.ResinBrickSlab, BlockItemIds.CinnabarSlab, BlockItemIds.PolishedCinnabarSlab, BlockItemIds.CinnabarBrickSlab, BlockItemIds.SulfurSlab, BlockItemIds.PolishedSulfurSlab, BlockItemIds.SulfurBrickSlab).AddAll(BlockItemIds.CutCopperSlab);
        Tag(BlockItemTags.Walls).Add(BlockItemIds.CobblestoneWall, BlockItemIds.MossyCobblestoneWall, BlockItemIds.BrickWall, BlockItemIds.PrismarineWall, BlockItemIds.RedSandstoneWall, BlockItemIds.MossyStoneBrickWall, BlockItemIds.GraniteWall, BlockItemIds.StoneBrickWall, BlockItemIds.NetherBrickWall, BlockItemIds.AndesiteWall, BlockItemIds.RedNetherBrickWall, BlockItemIds.SandstoneWall, BlockItemIds.EndStoneBrickWall, BlockItemIds.DioriteWall, BlockItemIds.BlackstoneWall, BlockItemIds.PolishedBlackstoneBrickWall, BlockItemIds.PolishedBlackstoneWall, BlockItemIds.CobbledDeepslateWall, BlockItemIds.PolishedDeepslateWall, BlockItemIds.DeepslateTileWall, BlockItemIds.DeepslateBrickWall, BlockItemIds.MudBrickWall, BlockItemIds.TuffWall, BlockItemIds.PolishedTuffWall, BlockItemIds.TuffBrickWall, BlockItemIds.ResinBrickWall, BlockItemIds.CinnabarWall, BlockItemIds.PolishedCinnabarWall, BlockItemIds.CinnabarBrickWall, BlockItemIds.SulfurWall, BlockItemIds.PolishedSulfurWall, BlockItemIds.SulfurBrickWall);
        Tag(BlockItemTags.Stairs).AddTag(BlockItemTags.WoodenStairs).Add(BlockItemIds.BambooMosaicStairs).Add(BlockItemIds.CobblestoneStairs, BlockItemIds.SandstoneStairs, BlockItemIds.NetherBrickStairs, BlockItemIds.StoneBrickStairs, BlockItemIds.BrickStairs, BlockItemIds.PurpurStairs, BlockItemIds.QuartzStairs, BlockItemIds.RedSandstoneStairs, BlockItemIds.PrismarineBrickStairs, BlockItemIds.PrismarineStairs, BlockItemIds.DarkPrismarineStairs, BlockItemIds.PolishedGraniteStairs, BlockItemIds.SmoothRedSandstoneStairs, BlockItemIds.MossyStoneBrickStairs, BlockItemIds.PolishedDioriteStairs, BlockItemIds.MossyCobblestoneStairs, BlockItemIds.EndStoneBrickStairs, BlockItemIds.StoneStairs, BlockItemIds.SmoothSandstoneStairs, BlockItemIds.SmoothQuartzStairs, BlockItemIds.GraniteStairs, BlockItemIds.AndesiteStairs, BlockItemIds.RedNetherBrickStairs, BlockItemIds.PolishedAndesiteStairs, BlockItemIds.DioriteStairs, BlockItemIds.BlackstoneStairs, BlockItemIds.PolishedBlackstoneBrickStairs, BlockItemIds.PolishedBlackstoneStairs, BlockItemIds.CobbledDeepslateStairs, BlockItemIds.PolishedDeepslateStairs, BlockItemIds.DeepslateTileStairs, BlockItemIds.DeepslateBrickStairs, BlockItemIds.MudBrickStairs, BlockItemIds.TuffStairs, BlockItemIds.PolishedTuffStairs, BlockItemIds.TuffBrickStairs, BlockItemIds.ResinBrickStairs, BlockItemIds.CinnabarStairs, BlockItemIds.PolishedCinnabarStairs, BlockItemIds.CinnabarBrickStairs, BlockItemIds.SulfurStairs, BlockItemIds.PolishedSulfurStairs, BlockItemIds.SulfurBrickStairs).AddAll(BlockItemIds.CutCopperStairs);
        Tag(BlockItemTags.Anvil).Add(BlockItemIds.Anvil, BlockItemIds.ChippedAnvil, BlockItemIds.DamagedAnvil);
        Tag(BlockItemTags.Rails).Add(BlockItemIds.Rail, BlockItemIds.PoweredRail, BlockItemIds.DetectorRail, BlockItemIds.ActivatorRail);
        Tag(BlockItemTags.Leaves).Add(BlockItemIds.JungleLeaves, BlockItemIds.OakLeaves, BlockItemIds.SpruceLeaves, BlockItemIds.PaleOakLeaves, BlockItemIds.DarkOakLeaves, BlockItemIds.AcaciaLeaves, BlockItemIds.BirchLeaves, BlockItemIds.AzaleaLeaves, BlockItemIds.FloweringAzaleaLeaves, BlockItemIds.MangroveLeaves, BlockItemIds.CherryLeaves);
        Tag(BlockItemTags.WoodenTrapdoors).Add(BlockItemIds.AcaciaTrapdoor, BlockItemIds.BirchTrapdoor, BlockItemIds.DarkOakTrapdoor, BlockItemIds.PaleOakTrapdoor, BlockItemIds.JungleTrapdoor, BlockItemIds.OakTrapdoor, BlockItemIds.SpruceTrapdoor, BlockItemIds.CrimsonTrapdoor, BlockItemIds.WarpedTrapdoor, BlockItemIds.MangroveTrapdoor, BlockItemIds.BambooTrapdoor, BlockItemIds.CherryTrapdoor);
        Tag(BlockItemTags.Trapdoors).AddTag(BlockItemTags.WoodenTrapdoors).Add(BlockItemIds.IronTrapdoor).AddAll(BlockItemIds.CopperTrapdoor);
        Tag(BlockItemTags.SmallFlowers).Add(smallFlowersInteractingWithBees).Add(BlockItemIds.ClosedEyeblossom, BlockItemIds.GoldenDandelion);
        Tag(BlockItemTags.Flowers).AddTag(BlockItemTags.SmallFlowers).Add(otherFlowers);
        Tag(BlockItemTags.Beds).AddAll(BlockItemIds.Bed);
        Tag(BlockItemTags.Fences).AddTag(BlockItemTags.WoodenFences).Add(BlockItemIds.NetherBrickFence);
        Tag(BlockItemTags.SoulFireBaseBlocks).Add(BlockItemIds.SoulSand, BlockItemIds.SoulSoil);
        Tag(BlockItemTags.Candles).Add(BlockItemIds.Candle).AddAll(BlockItemIds.DyedCandle);
        Tag(BlockItemTags.DampensVibrations).AddTag(BlockItemTags.Wool).AddTag(BlockItemTags.WoolCarpets);
        Tag(BlockItemTags.GoldOres).Add(BlockItemIds.GoldOre, BlockItemIds.NetherGoldOre, BlockItemIds.DeepslateGoldOre);
        Tag(BlockItemTags.IronOres).Add(BlockItemIds.IronOre, BlockItemIds.DeepslateIronOre);
        Tag(BlockItemTags.DiamondOres).Add(BlockItemIds.DiamondOre, BlockItemIds.DeepslateDiamondOre);
        Tag(BlockItemTags.RedstoneOres).Add(BlockItemIds.RedstoneOre, BlockItemIds.DeepslateRedstoneOre);
        Tag(BlockItemTags.LapisOres).Add(BlockItemIds.LapisOre, BlockItemIds.DeepslateLapisOre);
        Tag(BlockItemTags.CoalOres).Add(BlockItemIds.CoalOre, BlockItemIds.DeepslateCoalOre);
        Tag(BlockItemTags.EmeraldOres).Add(BlockItemIds.EmeraldOre, BlockItemIds.DeepslateEmeraldOre);
        Tag(BlockItemTags.CopperOres).Add(BlockItemIds.CopperOre, BlockItemIds.DeepslateCopperOre);
        Tag(BlockItemTags.Dirt).Add(BlockItemIds.Dirt, BlockItemIds.CoarseDirt, BlockItemIds.RootedDirt);
        Tag(BlockItemTags.Mud).Add(BlockItemIds.Mud, BlockItemIds.MuddyMangroveRoots);
        Tag(BlockItemTags.MossBlocks).Add(BlockItemIds.MossBlock, BlockItemIds.PaleMossBlock);
        Tag(BlockItemTags.GrassBlocks).Add(BlockItemIds.GrassBlock, BlockItemIds.Podzol, BlockItemIds.Mycelium);
        Tag(BlockItemTags.Terracotta).Add(BlockItemIds.Terracotta).AddAll(BlockItemIds.DyedTerracotta);
        Tag(BlockItemTags.GlazedTerracotta).AddAll(BlockItemIds.GlazedTerracotta);
        Tag(BlockItemTags.Concrete).AddAll(BlockItemIds.Concrete);
        Tag(BlockItemTags.ConcretePowders).AddAll(BlockItemIds.ConcretePowder);
        Tag(BlockItemTags.CompletesFindTreeTutorial).AddTag(BlockItemTags.Logs).AddTag(BlockItemTags.Leaves).AddTag(BlockItemTags.WartBlocks);
        Tag(BlockItemTags.ShulkerBoxes).Add(BlockItemIds.ShulkerBox).AddAll(BlockItemIds.DyedShulkerBox);
        Tag(BlockItemTags.CopperChests).AddAll(BlockItemIds.CopperChest);
        Tag(BlockItemTags.LightningRods).AddAll(BlockItemIds.LightningRod);
        Tag(BlockItemTags.CopperGolemStatues).AddAll(BlockItemIds.CopperGolemStatue);
        Tag(BlockItemTags.Copper).AddAll(BlockItemIds.CopperBlock);
        Tag(BlockItemTags.Chains).Add(BlockItemIds.IronChain).AddAll(BlockItemIds.CopperChain);
        Tag(BlockItemTags.WoodenShelves).Add(BlockItemIds.AcaciaShelf, BlockItemIds.BambooShelf, BlockItemIds.BirchShelf, BlockItemIds.CherryShelf, BlockItemIds.CrimsonShelf, BlockItemIds.DarkOakShelf, BlockItemIds.JungleShelf, BlockItemIds.MangroveShelf, BlockItemIds.OakShelf, BlockItemIds.PaleOakShelf, BlockItemIds.SpruceShelf, BlockItemIds.WarpedShelf);
        Tag(BlockItemTags.Lanterns).Add(BlockItemIds.Lantern, BlockItemIds.SoulLantern).AddAll(BlockItemIds.CopperLantern);
        Tag(BlockItemTags.Bars).Add(BlockItemIds.IronBars).AddAll(BlockItemIds.CopperBars);
        Tag(BlockItemTags.Signs).Add(BlockItemIds.OakSign, BlockItemIds.SpruceSign, BlockItemIds.BirchSign, BlockItemIds.AcaciaSign, BlockItemIds.JungleSign, BlockItemIds.DarkOakSign, BlockItemIds.PaleOakSign, BlockItemIds.CrimsonSign, BlockItemIds.WarpedSign, BlockItemIds.MangroveSign, BlockItemIds.BambooSign, BlockItemIds.CherrySign);
        Tag(BlockItemTags.HangingSigns).Add(BlockItemIds.OakHangingSign, BlockItemIds.SpruceHangingSign, BlockItemIds.BirchHangingSign, BlockItemIds.AcaciaHangingSign, BlockItemIds.CherryHangingSign, BlockItemIds.JungleHangingSign, BlockItemIds.DarkOakHangingSign, BlockItemIds.PaleOakHangingSign, BlockItemIds.CrimsonHangingSign, BlockItemIds.WarpedHangingSign, BlockItemIds.MangroveHangingSign, BlockItemIds.BambooHangingSign);
        Tag(BlockItemTags.BeeFood).Add(smallFlowersInteractingWithBees).Add(otherFlowers);
    }
}
