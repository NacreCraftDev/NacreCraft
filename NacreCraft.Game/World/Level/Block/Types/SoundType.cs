using NacreCraft.Registry;

namespace NacreCraft.Game.World.Level.Block;

//SoundType block sound preset, maps to vanilla net.minecraft.world.level.block.SoundType
//Each preset carries the block's volume, pitch and break/step/place/hit/fall sound events
public sealed class SoundType
{
    //Preset constants, maps to the vanilla static SoundType fields
    public static readonly SoundType Empty = new SoundType(1.0f, 1.0f, SoundEvents.Empty, SoundEvents.Empty, SoundEvents.Empty, SoundEvents.Empty, SoundEvents.Empty);
    public static readonly SoundType Wood = new SoundType(1.0f, 1.0f, SoundEvents.WoodBreak, SoundEvents.WoodStep, SoundEvents.WoodPlace, SoundEvents.WoodHit, SoundEvents.WoodFall);
    public static readonly SoundType Gravel = new SoundType(1.0f, 1.0f, SoundEvents.GravelBreak, SoundEvents.GravelStep, SoundEvents.GravelPlace, SoundEvents.GravelHit, SoundEvents.GravelFall);
    public static readonly SoundType Grass = new SoundType(1.0f, 1.0f, SoundEvents.GrassBreak, SoundEvents.GrassStep, SoundEvents.GrassPlace, SoundEvents.GrassHit, SoundEvents.GrassFall);
    public static readonly SoundType LilyPad = new SoundType(1.0f, 1.0f, SoundEvents.BigDripleafBreak, SoundEvents.BigDripleafStep, SoundEvents.LilyPadPlace, SoundEvents.BigDripleafHit, SoundEvents.BigDripleafFall);
    public static readonly SoundType Stone = new SoundType(1.0f, 1.0f, SoundEvents.StoneBreak, SoundEvents.StoneStep, SoundEvents.StonePlace, SoundEvents.StoneHit, SoundEvents.StoneFall);
    public static readonly SoundType Metal = new SoundType(1.0f, 1.5f, SoundEvents.MetalBreak, SoundEvents.MetalStep, SoundEvents.MetalPlace, SoundEvents.MetalHit, SoundEvents.MetalFall);
    public static readonly SoundType Glass = new SoundType(1.0f, 1.0f, SoundEvents.GlassBreak, SoundEvents.GlassStep, SoundEvents.GlassPlace, SoundEvents.GlassHit, SoundEvents.GlassFall);
    public static readonly SoundType Wool = new SoundType(1.0f, 1.0f, SoundEvents.WoolBreak, SoundEvents.WoolStep, SoundEvents.WoolPlace, SoundEvents.WoolHit, SoundEvents.WoolFall);
    public static readonly SoundType Sand = new SoundType(1.0f, 1.0f, SoundEvents.SandBreak, SoundEvents.SandStep, SoundEvents.SandPlace, SoundEvents.SandHit, SoundEvents.SandFall);
    public static readonly SoundType Snow = new SoundType(1.0f, 1.0f, SoundEvents.SnowBreak, SoundEvents.SnowStep, SoundEvents.SnowPlace, SoundEvents.SnowHit, SoundEvents.SnowFall);
    public static readonly SoundType PowderSnow = new SoundType(1.0f, 1.0f, SoundEvents.PowderSnowBreak, SoundEvents.PowderSnowStep, SoundEvents.PowderSnowPlace, SoundEvents.PowderSnowHit, SoundEvents.PowderSnowFall);
    public static readonly SoundType Ladder = new SoundType(1.0f, 1.0f, SoundEvents.LadderBreak, SoundEvents.LadderStep, SoundEvents.LadderPlace, SoundEvents.LadderHit, SoundEvents.LadderFall);
    public static readonly SoundType Anvil = new SoundType(0.3f, 1.0f, SoundEvents.AnvilBreak, SoundEvents.AnvilStep, SoundEvents.AnvilPlace, SoundEvents.AnvilHit, SoundEvents.AnvilFall);
    public static readonly SoundType SlimeBlock = new SoundType(1.0f, 1.0f, SoundEvents.SlimeBlockBreak, SoundEvents.SlimeBlockStep, SoundEvents.SlimeBlockPlace, SoundEvents.SlimeBlockHit, SoundEvents.SlimeBlockFall);
    public static readonly SoundType HoneyBlock = new SoundType(1.0f, 1.0f, SoundEvents.HoneyBlockBreak, SoundEvents.HoneyBlockStep, SoundEvents.HoneyBlockPlace, SoundEvents.HoneyBlockHit, SoundEvents.HoneyBlockFall);
    public static readonly SoundType WetGrass = new SoundType(1.0f, 1.0f, SoundEvents.WetGrassBreak, SoundEvents.WetGrassStep, SoundEvents.WetGrassPlace, SoundEvents.WetGrassHit, SoundEvents.WetGrassFall);
    public static readonly SoundType CoralBlock = new SoundType(1.0f, 1.0f, SoundEvents.CoralBlockBreak, SoundEvents.CoralBlockStep, SoundEvents.CoralBlockPlace, SoundEvents.CoralBlockHit, SoundEvents.CoralBlockFall);
    public static readonly SoundType Bamboo = new SoundType(1.0f, 1.0f, SoundEvents.BambooBreak, SoundEvents.BambooStep, SoundEvents.BambooPlace, SoundEvents.BambooHit, SoundEvents.BambooFall);
    public static readonly SoundType BambooSapling = new SoundType(1.0f, 1.0f, SoundEvents.BambooSaplingBreak, SoundEvents.BambooStep, SoundEvents.BambooSaplingPlace, SoundEvents.BambooSaplingHit, SoundEvents.BambooFall);
    public static readonly SoundType Scaffolding = new SoundType(1.0f, 1.0f, SoundEvents.ScaffoldingBreak, SoundEvents.ScaffoldingStep, SoundEvents.ScaffoldingPlace, SoundEvents.ScaffoldingHit, SoundEvents.ScaffoldingFall);
    public static readonly SoundType SweetBerryBush = new SoundType(1.0f, 1.0f, SoundEvents.SweetBerryBushBreak, SoundEvents.GrassStep, SoundEvents.SweetBerryBushPlace, SoundEvents.GrassHit, SoundEvents.GrassFall);
    public static readonly SoundType Crop = new SoundType(1.0f, 1.0f, SoundEvents.CropBreak, SoundEvents.GrassStep, SoundEvents.CropPlanted, SoundEvents.GrassHit, SoundEvents.GrassFall);
    public static readonly SoundType HardCrop = new SoundType(1.0f, 1.0f, SoundEvents.WoodBreak, SoundEvents.WoodStep, SoundEvents.CropPlanted, SoundEvents.WoodHit, SoundEvents.WoodFall);
    public static readonly SoundType Vine = new SoundType(1.0f, 1.0f, SoundEvents.VineBreak, SoundEvents.VineStep, SoundEvents.VinePlace, SoundEvents.VineHit, SoundEvents.VineFall);
    public static readonly SoundType NetherWart = new SoundType(1.0f, 1.0f, SoundEvents.NetherWartBreak, SoundEvents.StoneStep, SoundEvents.NetherWartPlanted, SoundEvents.StoneHit, SoundEvents.StoneFall);
    public static readonly SoundType Lantern = new SoundType(1.0f, 1.0f, SoundEvents.LanternBreak, SoundEvents.LanternStep, SoundEvents.LanternPlace, SoundEvents.LanternHit, SoundEvents.LanternFall);
    public static readonly SoundType Stem = new SoundType(1.0f, 1.0f, SoundEvents.StemBreak, SoundEvents.StemStep, SoundEvents.StemPlace, SoundEvents.StemHit, SoundEvents.StemFall);
    public static readonly SoundType Nylium = new SoundType(1.0f, 1.0f, SoundEvents.NyliumBreak, SoundEvents.NyliumStep, SoundEvents.NyliumPlace, SoundEvents.NyliumHit, SoundEvents.NyliumFall);
    public static readonly SoundType Fungus = new SoundType(1.0f, 1.0f, SoundEvents.FungusBreak, SoundEvents.FungusStep, SoundEvents.FungusPlace, SoundEvents.FungusHit, SoundEvents.FungusFall);
    public static readonly SoundType Roots = new SoundType(1.0f, 1.0f, SoundEvents.RootsBreak, SoundEvents.RootsStep, SoundEvents.RootsPlace, SoundEvents.RootsHit, SoundEvents.RootsFall);
    public static readonly SoundType Shroomlight = new SoundType(1.0f, 1.0f, SoundEvents.ShroomlightBreak, SoundEvents.ShroomlightStep, SoundEvents.ShroomlightPlace, SoundEvents.ShroomlightHit, SoundEvents.ShroomlightFall);
    public static readonly SoundType WeepingVines = new SoundType(1.0f, 1.0f, SoundEvents.WeepingVinesBreak, SoundEvents.WeepingVinesStep, SoundEvents.WeepingVinesPlace, SoundEvents.WeepingVinesHit, SoundEvents.WeepingVinesFall);
    public static readonly SoundType TwistingVines = new SoundType(1.0f, 0.5f, SoundEvents.WeepingVinesBreak, SoundEvents.WeepingVinesStep, SoundEvents.WeepingVinesPlace, SoundEvents.WeepingVinesHit, SoundEvents.WeepingVinesFall);
    public static readonly SoundType SoulSand = new SoundType(1.0f, 1.0f, SoundEvents.SoulSandBreak, SoundEvents.SoulSandStep, SoundEvents.SoulSandPlace, SoundEvents.SoulSandHit, SoundEvents.SoulSandFall);
    public static readonly SoundType SoulSoil = new SoundType(1.0f, 1.0f, SoundEvents.SoulSoilBreak, SoundEvents.SoulSoilStep, SoundEvents.SoulSoilPlace, SoundEvents.SoulSoilHit, SoundEvents.SoulSoilFall);
    public static readonly SoundType Basalt = new SoundType(1.0f, 1.0f, SoundEvents.BasaltBreak, SoundEvents.BasaltStep, SoundEvents.BasaltPlace, SoundEvents.BasaltHit, SoundEvents.BasaltFall);
    public static readonly SoundType WartBlock = new SoundType(1.0f, 1.0f, SoundEvents.WartBlockBreak, SoundEvents.WartBlockStep, SoundEvents.WartBlockPlace, SoundEvents.WartBlockHit, SoundEvents.WartBlockFall);
    public static readonly SoundType Netherrack = new SoundType(1.0f, 1.0f, SoundEvents.NetherrackBreak, SoundEvents.NetherrackStep, SoundEvents.NetherrackPlace, SoundEvents.NetherrackHit, SoundEvents.NetherrackFall);
    public static readonly SoundType NetherBricks = new SoundType(1.0f, 1.0f, SoundEvents.NetherBricksBreak, SoundEvents.NetherBricksStep, SoundEvents.NetherBricksPlace, SoundEvents.NetherBricksHit, SoundEvents.NetherBricksFall);
    public static readonly SoundType NetherSprouts = new SoundType(1.0f, 1.0f, SoundEvents.NetherSproutsBreak, SoundEvents.NetherSproutsStep, SoundEvents.NetherSproutsPlace, SoundEvents.NetherSproutsHit, SoundEvents.NetherSproutsFall);
    public static readonly SoundType NetherOre = new SoundType(1.0f, 1.0f, SoundEvents.NetherOreBreak, SoundEvents.NetherOreStep, SoundEvents.NetherOrePlace, SoundEvents.NetherOreHit, SoundEvents.NetherOreFall);
    public static readonly SoundType BoneBlock = new SoundType(1.0f, 1.0f, SoundEvents.BoneBlockBreak, SoundEvents.BoneBlockStep, SoundEvents.BoneBlockPlace, SoundEvents.BoneBlockHit, SoundEvents.BoneBlockFall);
    public static readonly SoundType NetheriteBlock = new SoundType(1.0f, 1.0f, SoundEvents.NetheriteBlockBreak, SoundEvents.NetheriteBlockStep, SoundEvents.NetheriteBlockPlace, SoundEvents.NetheriteBlockHit, SoundEvents.NetheriteBlockFall);
    public static readonly SoundType AncientDebris = new SoundType(1.0f, 1.0f, SoundEvents.AncientDebrisBreak, SoundEvents.AncientDebrisStep, SoundEvents.AncientDebrisPlace, SoundEvents.AncientDebrisHit, SoundEvents.AncientDebrisFall);
    public static readonly SoundType Lodestone = new SoundType(1.0f, 1.0f, SoundEvents.LodestoneBreak, SoundEvents.LodestoneStep, SoundEvents.LodestonePlace, SoundEvents.LodestoneHit, SoundEvents.LodestoneFall);
    public static readonly SoundType Chain = new SoundType(1.0f, 1.0f, SoundEvents.ChainBreak, SoundEvents.ChainStep, SoundEvents.ChainPlace, SoundEvents.ChainHit, SoundEvents.ChainFall);
    public static readonly SoundType NetherGoldOre = new SoundType(1.0f, 1.0f, SoundEvents.NetherGoldOreBreak, SoundEvents.NetherGoldOreStep, SoundEvents.NetherGoldOrePlace, SoundEvents.NetherGoldOreHit, SoundEvents.NetherGoldOreFall);
    public static readonly SoundType GildedBlackstone = new SoundType(1.0f, 1.0f, SoundEvents.GildedBlackstoneBreak, SoundEvents.GildedBlackstoneStep, SoundEvents.GildedBlackstonePlace, SoundEvents.GildedBlackstoneHit, SoundEvents.GildedBlackstoneFall);
    public static readonly SoundType Candle = new SoundType(1.0f, 1.0f, SoundEvents.CandleBreak, SoundEvents.CandleStep, SoundEvents.CandlePlace, SoundEvents.CandleHit, SoundEvents.CandleFall);
    public static readonly SoundType Amethyst = new SoundType(1.0f, 1.0f, SoundEvents.AmethystBlockBreak, SoundEvents.AmethystBlockStep, SoundEvents.AmethystBlockPlace, SoundEvents.AmethystBlockHit, SoundEvents.AmethystBlockFall);
    public static readonly SoundType AmethystCluster = new SoundType(1.0f, 1.0f, SoundEvents.AmethystClusterBreak, SoundEvents.AmethystClusterStep, SoundEvents.AmethystClusterPlace, SoundEvents.AmethystClusterHit, SoundEvents.AmethystClusterFall);
    public static readonly SoundType SmallAmethystBud = new SoundType(1.0f, 1.0f, SoundEvents.SmallAmethystBudBreak, SoundEvents.AmethystClusterStep, SoundEvents.SmallAmethystBudPlace, SoundEvents.AmethystClusterHit, SoundEvents.AmethystClusterFall);
    public static readonly SoundType MediumAmethystBud = new SoundType(1.0f, 1.0f, SoundEvents.MediumAmethystBudBreak, SoundEvents.AmethystClusterStep, SoundEvents.MediumAmethystBudPlace, SoundEvents.AmethystClusterHit, SoundEvents.AmethystClusterFall);
    public static readonly SoundType LargeAmethystBud = new SoundType(1.0f, 1.0f, SoundEvents.LargeAmethystBudBreak, SoundEvents.AmethystClusterStep, SoundEvents.LargeAmethystBudPlace, SoundEvents.AmethystClusterHit, SoundEvents.AmethystClusterFall);
    public static readonly SoundType Tuff = new SoundType(1.0f, 1.0f, SoundEvents.TuffBreak, SoundEvents.TuffStep, SoundEvents.TuffPlace, SoundEvents.TuffHit, SoundEvents.TuffFall);
    public static readonly SoundType TuffBricks = new SoundType(1.0f, 1.0f, SoundEvents.TuffBricksBreak, SoundEvents.TuffBricksStep, SoundEvents.TuffBricksPlace, SoundEvents.TuffBricksHit, SoundEvents.TuffBricksFall);
    public static readonly SoundType PolishedTuff = new SoundType(1.0f, 1.0f, SoundEvents.PolishedTuffBreak, SoundEvents.PolishedTuffStep, SoundEvents.PolishedTuffPlace, SoundEvents.PolishedTuffHit, SoundEvents.PolishedTuffFall);
    public static readonly SoundType Calcite = new SoundType(1.0f, 1.0f, SoundEvents.CalciteBreak, SoundEvents.CalciteStep, SoundEvents.CalcitePlace, SoundEvents.CalciteHit, SoundEvents.CalciteFall);
    public static readonly SoundType DripstoneBlock = new SoundType(1.0f, 1.0f, SoundEvents.DripstoneBlockBreak, SoundEvents.DripstoneBlockStep, SoundEvents.DripstoneBlockPlace, SoundEvents.DripstoneBlockHit, SoundEvents.DripstoneBlockFall);
    public static readonly SoundType PointedDripstone = new SoundType(1.0f, 1.0f, SoundEvents.PointedDripstoneBreak, SoundEvents.PointedDripstoneStep, SoundEvents.PointedDripstonePlace, SoundEvents.PointedDripstoneHit, SoundEvents.PointedDripstoneFall);
    public static readonly SoundType Copper = new SoundType(1.0f, 1.0f, SoundEvents.CopperBreak, SoundEvents.CopperStep, SoundEvents.CopperPlace, SoundEvents.CopperHit, SoundEvents.CopperFall);
    public static readonly SoundType CopperBulb = new SoundType(1.0f, 1.0f, SoundEvents.CopperBulbBreak, SoundEvents.CopperBulbStep, SoundEvents.CopperBulbPlace, SoundEvents.CopperBulbHit, SoundEvents.CopperBulbFall);
    public static readonly SoundType CopperGrate = new SoundType(1.0f, 1.0f, SoundEvents.CopperGrateBreak, SoundEvents.CopperGrateStep, SoundEvents.CopperGratePlace, SoundEvents.CopperGrateHit, SoundEvents.CopperGrateFall);
    public static readonly SoundType CopperGolemStatue = new SoundType(1.0f, 1.0f, SoundEvents.CopperGolemStatueBreak, SoundEvents.CopperGolemStatueStep, SoundEvents.CopperGolemStatuePlace, SoundEvents.CopperGolemStatueHit, SoundEvents.CopperGolemStatueFall);
    public static readonly SoundType CaveVines = new SoundType(1.0f, 1.0f, SoundEvents.CaveVinesBreak, SoundEvents.CaveVinesStep, SoundEvents.CaveVinesPlace, SoundEvents.CaveVinesHit, SoundEvents.CaveVinesFall);
    public static readonly SoundType SporeBlossom = new SoundType(1.0f, 1.0f, SoundEvents.SporeBlossomBreak, SoundEvents.SporeBlossomStep, SoundEvents.SporeBlossomPlace, SoundEvents.SporeBlossomHit, SoundEvents.SporeBlossomFall);
    public static readonly SoundType CactusFlower = new SoundType(1.0f, 1.0f, SoundEvents.CactusFlowerBreak, SoundEvents.Empty, SoundEvents.CactusFlowerPlace, SoundEvents.Empty, SoundEvents.Empty);
    public static readonly SoundType Azalea = new SoundType(1.0f, 1.0f, SoundEvents.AzaleaBreak, SoundEvents.AzaleaStep, SoundEvents.AzaleaPlace, SoundEvents.AzaleaHit, SoundEvents.AzaleaFall);
    public static readonly SoundType FloweringAzalea = new SoundType(1.0f, 1.0f, SoundEvents.FloweringAzaleaBreak, SoundEvents.FloweringAzaleaStep, SoundEvents.FloweringAzaleaPlace, SoundEvents.FloweringAzaleaHit, SoundEvents.FloweringAzaleaFall);
    public static readonly SoundType MossCarpet = new SoundType(1.0f, 1.0f, SoundEvents.MossCarpetBreak, SoundEvents.MossCarpetStep, SoundEvents.MossCarpetPlace, SoundEvents.MossCarpetHit, SoundEvents.MossCarpetFall);
    public static readonly SoundType PinkPetals = new SoundType(1.0f, 1.0f, SoundEvents.PinkPetalsBreak, SoundEvents.PinkPetalsStep, SoundEvents.PinkPetalsPlace, SoundEvents.PinkPetalsHit, SoundEvents.PinkPetalsFall);
    public static readonly SoundType LeafLitter = new SoundType(1.0f, 1.0f, SoundEvents.LeafLitterBreak, SoundEvents.LeafLitterStep, SoundEvents.LeafLitterPlace, SoundEvents.LeafLitterHit, SoundEvents.LeafLitterFall);
    public static readonly SoundType Moss = new SoundType(1.0f, 1.0f, SoundEvents.MossBreak, SoundEvents.MossStep, SoundEvents.MossPlace, SoundEvents.MossHit, SoundEvents.MossFall);
    public static readonly SoundType BigDripleaf = new SoundType(1.0f, 1.0f, SoundEvents.BigDripleafBreak, SoundEvents.BigDripleafStep, SoundEvents.BigDripleafPlace, SoundEvents.BigDripleafHit, SoundEvents.BigDripleafFall);
    public static readonly SoundType SmallDripleaf = new SoundType(1.0f, 1.0f, SoundEvents.SmallDripleafBreak, SoundEvents.SmallDripleafStep, SoundEvents.SmallDripleafPlace, SoundEvents.SmallDripleafHit, SoundEvents.SmallDripleafFall);
    public static readonly SoundType RootedDirt = new SoundType(1.0f, 1.0f, SoundEvents.RootedDirtBreak, SoundEvents.RootedDirtStep, SoundEvents.RootedDirtPlace, SoundEvents.RootedDirtHit, SoundEvents.RootedDirtFall);
    public static readonly SoundType HangingRoots = new SoundType(1.0f, 1.0f, SoundEvents.HangingRootsBreak, SoundEvents.HangingRootsStep, SoundEvents.HangingRootsPlace, SoundEvents.HangingRootsHit, SoundEvents.HangingRootsFall);
    public static readonly SoundType AzaleaLeaves = new SoundType(1.0f, 1.0f, SoundEvents.AzaleaLeavesBreak, SoundEvents.AzaleaLeavesStep, SoundEvents.AzaleaLeavesPlace, SoundEvents.AzaleaLeavesHit, SoundEvents.AzaleaLeavesFall);
    public static readonly SoundType SculkSensor = new SoundType(1.0f, 1.0f, SoundEvents.SculkSensorBreak, SoundEvents.SculkSensorStep, SoundEvents.SculkSensorPlace, SoundEvents.SculkSensorHit, SoundEvents.SculkSensorFall);
    public static readonly SoundType SculkCatalyst = new SoundType(1.0f, 1.0f, SoundEvents.SculkCatalystBreak, SoundEvents.SculkCatalystStep, SoundEvents.SculkCatalystPlace, SoundEvents.SculkCatalystHit, SoundEvents.SculkCatalystFall);
    public static readonly SoundType Sculk = new SoundType(1.0f, 1.0f, SoundEvents.SculkBlockBreak, SoundEvents.SculkBlockStep, SoundEvents.SculkBlockPlace, SoundEvents.SculkBlockHit, SoundEvents.SculkBlockFall);
    public static readonly SoundType SculkVein = new SoundType(1.0f, 1.0f, SoundEvents.SculkVeinBreak, SoundEvents.SculkVeinStep, SoundEvents.SculkVeinPlace, SoundEvents.SculkVeinHit, SoundEvents.SculkVeinFall);
    public static readonly SoundType SculkShrieker = new SoundType(1.0f, 1.0f, SoundEvents.SculkShriekerBreak, SoundEvents.SculkShriekerStep, SoundEvents.SculkShriekerPlace, SoundEvents.SculkShriekerHit, SoundEvents.SculkShriekerFall);
    public static readonly SoundType GlowLichen = new SoundType(1.0f, 1.0f, SoundEvents.GrassBreak, SoundEvents.VineStep, SoundEvents.GrassPlace, SoundEvents.GrassHit, SoundEvents.GrassFall);
    public static readonly SoundType Deepslate = new SoundType(1.0f, 1.0f, SoundEvents.DeepslateBreak, SoundEvents.DeepslateStep, SoundEvents.DeepslatePlace, SoundEvents.DeepslateHit, SoundEvents.DeepslateFall);
    public static readonly SoundType DeepslateBricks = new SoundType(1.0f, 1.0f, SoundEvents.DeepslateBricksBreak, SoundEvents.DeepslateBricksStep, SoundEvents.DeepslateBricksPlace, SoundEvents.DeepslateBricksHit, SoundEvents.DeepslateBricksFall);
    public static readonly SoundType DeepslateTiles = new SoundType(1.0f, 1.0f, SoundEvents.DeepslateTilesBreak, SoundEvents.DeepslateTilesStep, SoundEvents.DeepslateTilesPlace, SoundEvents.DeepslateTilesHit, SoundEvents.DeepslateTilesFall);
    public static readonly SoundType PolishedDeepslate = new SoundType(1.0f, 1.0f, SoundEvents.PolishedDeepslateBreak, SoundEvents.PolishedDeepslateStep, SoundEvents.PolishedDeepslatePlace, SoundEvents.PolishedDeepslateHit, SoundEvents.PolishedDeepslateFall);
    public static readonly SoundType Froglight = new SoundType(1.0f, 1.0f, SoundEvents.FroglightBreak, SoundEvents.FroglightStep, SoundEvents.FroglightPlace, SoundEvents.FroglightHit, SoundEvents.FroglightFall);
    public static readonly SoundType Frogspawn = new SoundType(1.0f, 1.0f, SoundEvents.FrogspawnBreak, SoundEvents.Frogspawnstep, SoundEvents.FrogspawnPlace, SoundEvents.FrogspawnHit, SoundEvents.FrogspawnFall);
    public static readonly SoundType MangroveRoots = new SoundType(1.0f, 1.0f, SoundEvents.MangroveRootsBreak, SoundEvents.MangroveRootsStep, SoundEvents.MangroveRootsPlace, SoundEvents.MangroveRootsHit, SoundEvents.MangroveRootsFall);
    public static readonly SoundType MuddyMangroveRoots = new SoundType(1.0f, 1.0f, SoundEvents.MuddyMangroveRootsBreak, SoundEvents.MuddyMangroveRootsStep, SoundEvents.MuddyMangroveRootsPlace, SoundEvents.MuddyMangroveRootsHit, SoundEvents.MuddyMangroveRootsFall);
    public static readonly SoundType Mud = new SoundType(1.0f, 1.0f, SoundEvents.MudBreak, SoundEvents.MudStep, SoundEvents.MudPlace, SoundEvents.MudHit, SoundEvents.MudFall);
    public static readonly SoundType MudBricks = new SoundType(1.0f, 1.0f, SoundEvents.MudBricksBreak, SoundEvents.MudBricksStep, SoundEvents.MudBricksPlace, SoundEvents.MudBricksHit, SoundEvents.MudBricksFall);
    public static readonly SoundType PackedMud = new SoundType(1.0f, 1.0f, SoundEvents.PackedMudBreak, SoundEvents.PackedMudStep, SoundEvents.PackedMudPlace, SoundEvents.PackedMudHit, SoundEvents.PackedMudFall);
    public static readonly SoundType HangingSign = new SoundType(1.0f, 1.0f, SoundEvents.HangingSignBreak, SoundEvents.HangingSignStep, SoundEvents.HangingSignPlace, SoundEvents.HangingSignHit, SoundEvents.HangingSignFall);
    public static readonly SoundType NetherWoodHangingSign = new SoundType(1.0f, 1.0f, SoundEvents.NetherWoodHangingSignBreak, SoundEvents.NetherWoodHangingSignStep, SoundEvents.NetherWoodHangingSignPlace, SoundEvents.NetherWoodHangingSignHit, SoundEvents.NetherWoodHangingSignFall);
    public static readonly SoundType BambooWoodHangingSign = new SoundType(1.0f, 1.0f, SoundEvents.BambooWoodHangingSignBreak, SoundEvents.BambooWoodHangingSignStep, SoundEvents.BambooWoodHangingSignPlace, SoundEvents.BambooWoodHangingSignHit, SoundEvents.BambooWoodHangingSignFall);
    public static readonly SoundType BambooWood = new SoundType(1.0f, 1.0f, SoundEvents.BambooWoodBreak, SoundEvents.BambooWoodStep, SoundEvents.BambooWoodPlace, SoundEvents.BambooWoodHit, SoundEvents.BambooWoodFall);
    public static readonly SoundType NetherWood = new SoundType(1.0f, 1.0f, SoundEvents.NetherWoodBreak, SoundEvents.NetherWoodStep, SoundEvents.NetherWoodPlace, SoundEvents.NetherWoodHit, SoundEvents.NetherWoodFall);
    public static readonly SoundType CherryWood = new SoundType(1.0f, 1.0f, SoundEvents.CherryWoodBreak, SoundEvents.CherryWoodStep, SoundEvents.CherryWoodPlace, SoundEvents.CherryWoodHit, SoundEvents.CherryWoodFall);
    public static readonly SoundType CherrySapling = new SoundType(1.0f, 1.0f, SoundEvents.CherrySaplingBreak, SoundEvents.CherrySaplingStep, SoundEvents.CherrySaplingPlace, SoundEvents.CherrySaplingHit, SoundEvents.CherrySaplingFall);
    public static readonly SoundType CherryLeaves = new SoundType(1.0f, 1.0f, SoundEvents.CherryLeavesBreak, SoundEvents.CherryLeavesStep, SoundEvents.CherryLeavesPlace, SoundEvents.CherryLeavesHit, SoundEvents.CherryLeavesFall);
    public static readonly SoundType CherryWoodHangingSign = new SoundType(1.0f, 1.0f, SoundEvents.CherryWoodHangingSignBreak, SoundEvents.CherryWoodHangingSignStep, SoundEvents.CherryWoodHangingSignPlace, SoundEvents.CherryWoodHangingSignHit, SoundEvents.CherryWoodHangingSignFall);
    public static readonly SoundType ChiseledBookshelf = new SoundType(1.0f, 1.0f, SoundEvents.ChiseledBookshelfBreak, SoundEvents.ChiseledBookshelfStep, SoundEvents.ChiseledBookshelfPlace, SoundEvents.ChiseledBookshelfHit, SoundEvents.ChiseledBookshelfFall);
    public static readonly SoundType Shelf = new SoundType(1.0f, 1.0f, SoundEvents.ShelfBreak, SoundEvents.ShelfStep, SoundEvents.ShelfPlace, SoundEvents.ShelfHit, SoundEvents.ShelfFall);
    public static readonly SoundType SuspiciousSand = new SoundType(1.0f, 1.0f, SoundEvents.SuspiciousSandBreak, SoundEvents.SuspiciousSandStep, SoundEvents.SuspiciousSandPlace, SoundEvents.SuspiciousSandHit, SoundEvents.SuspiciousSandFall);
    public static readonly SoundType SuspiciousGravel = new SoundType(1.0f, 1.0f, SoundEvents.SuspiciousGravelBreak, SoundEvents.SuspiciousGravelStep, SoundEvents.SuspiciousGravelPlace, SoundEvents.SuspiciousGravelHit, SoundEvents.SuspiciousGravelFall);
    public static readonly SoundType DecoratedPot = new SoundType(1.0f, 1.0f, SoundEvents.DecoratedPotBreak, SoundEvents.DecoratedPotStep, SoundEvents.DecoratedPotPlace, SoundEvents.DecoratedPotHit, SoundEvents.DecoratedPotFall);
    public static readonly SoundType DecoratedPotCracked = new SoundType(1.0f, 1.0f, SoundEvents.DecoratedPotShatter, SoundEvents.DecoratedPotStep, SoundEvents.DecoratedPotPlace, SoundEvents.DecoratedPotHit, SoundEvents.DecoratedPotFall);
    public static readonly SoundType TrialSpawner = new SoundType(1.0f, 1.0f, SoundEvents.TrialSpawnerBreak, SoundEvents.TrialSpawnerStep, SoundEvents.TrialSpawnerPlace, SoundEvents.TrialSpawnerHit, SoundEvents.TrialSpawnerFall);
    public static readonly SoundType Sponge = new SoundType(1.0f, 1.0f, SoundEvents.SpongeBreak, SoundEvents.SpongeStep, SoundEvents.SpongePlace, SoundEvents.SpongeHit, SoundEvents.SpongeFall);
    public static readonly SoundType WetSponge = new SoundType(1.0f, 1.0f, SoundEvents.WetSpongeBreak, SoundEvents.WetSpongeStep, SoundEvents.WetSpongePlace, SoundEvents.WetSpongeHit, SoundEvents.WetSpongeFall);
    public static readonly SoundType Vault = new SoundType(1.0f, 1.0f, SoundEvents.VaultBreak, SoundEvents.VaultStep, SoundEvents.VaultPlace, SoundEvents.VaultHit, SoundEvents.VaultFall);
    public static readonly SoundType CreakingHeart = new SoundType(1.0f, 1.0f, SoundEvents.CreakingHeartBreak, SoundEvents.CreakingHeartStep, SoundEvents.CreakingHeartPlace, SoundEvents.CreakingHeartHit, SoundEvents.CreakingHeartFall);
    public static readonly SoundType HeavyCore = new SoundType(1.0f, 1.0f, SoundEvents.HeavyCoreBreak, SoundEvents.HeavyCoreStep, SoundEvents.HeavyCorePlace, SoundEvents.HeavyCoreHit, SoundEvents.HeavyCoreFall);
    public static readonly SoundType Cobweb = new SoundType(1.0f, 1.0f, SoundEvents.CobwebBreak, SoundEvents.CobwebStep, SoundEvents.CobwebPlace, SoundEvents.CobwebHit, SoundEvents.CobwebFall);
    public static readonly SoundType Spawner = new SoundType(1.0f, 1.0f, SoundEvents.SpawnerBreak, SoundEvents.SpawnerStep, SoundEvents.SpawnerPlace, SoundEvents.SpawnerHit, SoundEvents.SpawnerFall);
    public static readonly SoundType Resin = new SoundType(1.0f, 1.0f, SoundEvents.ResinBreak, SoundEvents.ResinStep, SoundEvents.ResinPlace, SoundEvents.Empty, SoundEvents.ResinFall);
    public static readonly SoundType ResinBricks = new SoundType(1.0f, 1.0f, SoundEvents.ResinBricksBreak, SoundEvents.ResinBricksStep, SoundEvents.ResinBricksPlace, SoundEvents.ResinBricksHit, SoundEvents.ResinBricksFall);
    public static readonly SoundType Iron = new SoundType(1.0f, 1.0f, SoundEvents.IronBreak, SoundEvents.IronStep, SoundEvents.IronPlace, SoundEvents.IronHit, SoundEvents.IronFall);
    public static readonly SoundType DriedGhast = new SoundType(1.0f, 1.0f, SoundEvents.DriedGhastBreak, SoundEvents.DriedGhastStep, SoundEvents.Empty, SoundEvents.Empty, SoundEvents.DriedGhastFall);
    public static readonly SoundType Sulfur = new SoundType(1.0f, 1.0f, SoundEvents.SulfurBreak, SoundEvents.SulfurStep, SoundEvents.SulfurPlace, SoundEvents.SulfurHit, SoundEvents.SulfurFall);
    public static readonly SoundType PotentSulfur = new SoundType(1.0f, 1.0f, SoundEvents.PotentSulfurBreak, SoundEvents.PotentSulfurStep, SoundEvents.PotentSulfurPlace, SoundEvents.PotentSulfurHit, SoundEvents.PotentSulfurFall);
    public static readonly SoundType SulfurSpike = new SoundType(1.0f, 1.0f, SoundEvents.SulfurSpikeBreak, SoundEvents.SulfurSpikeStep, SoundEvents.SulfurSpikePlace, SoundEvents.SulfurSpikeHit, SoundEvents.SulfurSpikeFall);
    public static readonly SoundType Cinnabar = new SoundType(1.0f, 1.0f, SoundEvents.CinnabarBreak, SoundEvents.CinnabarStep, SoundEvents.CinnabarPlace, SoundEvents.CinnabarHit, SoundEvents.CinnabarFall);

    public float Volume { get; }
    public float Pitch { get; }
    public SoundEvent BreakSound { get; }
    public SoundEvent StepSound { get; }
    public SoundEvent PlaceSound { get; }
    public SoundEvent HitSound { get; }
    public SoundEvent FallSound { get; }

    public SoundType(float volume, float pitch, SoundEvent breakSound, SoundEvent stepSound,
        SoundEvent placeSound, SoundEvent hitSound, SoundEvent fallSound)
    {
        Volume = volume;
        Pitch = pitch;
        BreakSound = breakSound;
        StepSound = stepSound;
        PlaceSound = placeSound;
        HitSound = hitSound;
        FallSound = fallSound;
    }

    public float GetVolume() => Volume;
    public float GetPitch() => Pitch;
    public SoundEvent GetBreakSound() => BreakSound;
    public SoundEvent GetStepSound() => StepSound;
    public SoundEvent GetPlaceSound() => PlaceSound;
    public SoundEvent GetHitSound() => HitSound;
    public SoundEvent GetFallSound() => FallSound;
}
