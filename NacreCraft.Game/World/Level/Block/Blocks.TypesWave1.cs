namespace NacreCraft.Game.World.Level.Block;

//Wave1 Types registration: concrete vanilla blocks implemented by the first block-Types batch
//Each constructor uses the NC table-driven pattern where properties and defaults come from blocks.txt
public static partial class Blocks
{
    public static readonly string[] Wave1FenceNames =
    {
        "oak_fence", "nether_brick_fence", "spruce_fence", "birch_fence", "jungle_fence",
        "acacia_fence", "cherry_fence", "dark_oak_fence", "pale_oak_fence", "mangrove_fence",
        "bamboo_fence", "crimson_fence", "warped_fence",
    };

    public static readonly string[] Wave1WallNames =
    {
        "resin_brick_wall", "cobblestone_wall", "mossy_cobblestone_wall", "brick_wall",
        "prismarine_wall", "red_sandstone_wall", "mossy_stone_brick_wall", "granite_wall",
        "stone_brick_wall", "mud_brick_wall", "nether_brick_wall", "andesite_wall",
        "red_nether_brick_wall", "sandstone_wall", "end_stone_brick_wall", "diorite_wall",
        "blackstone_wall", "polished_blackstone_brick_wall", "polished_blackstone_wall",
        "tuff_wall", "polished_tuff_wall", "tuff_brick_wall", "sulfur_wall",
        "polished_sulfur_wall", "sulfur_brick_wall", "cinnabar_wall", "polished_cinnabar_wall",
        "cinnabar_brick_wall", "cobbled_deepslate_wall", "polished_deepslate_wall",
        "deepslate_tile_wall", "deepslate_brick_wall",
    };

    public static readonly string[] Wave1StairNames =
    {
        "oak_stairs", "cobblestone_stairs", "brick_stairs", "stone_brick_stairs",
        "mud_brick_stairs", "resin_brick_stairs", "nether_brick_stairs", "sandstone_stairs",
        "spruce_stairs", "birch_stairs", "jungle_stairs", "quartz_stairs", "acacia_stairs",
        "cherry_stairs", "dark_oak_stairs", "pale_oak_stairs", "mangrove_stairs",
        "bamboo_stairs", "bamboo_mosaic_stairs", "prismarine_stairs", "prismarine_brick_stairs",
        "dark_prismarine_stairs", "red_sandstone_stairs", "purpur_stairs",
        "polished_granite_stairs", "smooth_red_sandstone_stairs", "mossy_stone_brick_stairs",
        "polished_diorite_stairs", "mossy_cobblestone_stairs", "end_stone_brick_stairs",
        "stone_stairs", "smooth_sandstone_stairs", "smooth_quartz_stairs", "granite_stairs",
        "andesite_stairs", "red_nether_brick_stairs", "polished_andesite_stairs", "diorite_stairs",
        "crimson_stairs", "warped_stairs", "blackstone_stairs", "polished_blackstone_brick_stairs",
        "polished_blackstone_stairs", "tuff_stairs", "polished_tuff_stairs", "tuff_brick_stairs",
        "sulfur_stairs", "polished_sulfur_stairs", "sulfur_brick_stairs", "cinnabar_stairs",
        "polished_cinnabar_stairs", "cinnabar_brick_stairs", "cut_copper_stairs",
        "waxed_cut_copper_stairs", "waxed_exposed_cut_copper_stairs",
        "waxed_weathered_cut_copper_stairs", "waxed_oxidized_cut_copper_stairs",
        "cobbled_deepslate_stairs", "polished_deepslate_stairs", "deepslate_tile_stairs",
        "deepslate_brick_stairs",
    };

    //Tinted leaves use TintedParticleLeavesBlock; cherry/pale oak/azalea use the untinted variant
    public static readonly string[] Wave1TintedLeavesNames =
    {
        "oak_leaves", "spruce_leaves", "birch_leaves", "jungle_leaves", "acacia_leaves",
        "dark_oak_leaves",
    };

    public static readonly string[] Wave1UntintedLeavesNames =
    {
        "cherry_leaves", "pale_oak_leaves", "azalea_leaves", "flowering_azalea_leaves",
    };

    public static readonly string[] Wave1FlowerNames =
    {
        "dandelion", "golden_dandelion", "torchflower", "poppy", "blue_orchid", "allium",
        "azure_bluet", "red_tulip", "orange_tulip", "white_tulip", "pink_tulip",
        "oxeye_daisy", "cornflower", "lily_of_the_valley",
    };

    public static readonly string[] Wave1OreExperienceNames =
    {
        "gold_ore", "deepslate_gold_ore", "iron_ore", "deepslate_iron_ore", "coal_ore",
        "deepslate_coal_ore", "nether_gold_ore", "lapis_ore", "deepslate_lapis_ore",
        "diamond_ore", "deepslate_diamond_ore", "emerald_ore", "deepslate_emerald_ore",
        "nether_quartz_ore", "copper_ore", "deepslate_copper_ore",
    };

    private static void RegisterTypesWave1(Dictionary<string, BlockBehaviour> real)
    {
        //Fences, walls and stairs: all use the same table-driven classes, with per-block properties injected by BlockTable
        foreach (var name in Wave1FenceNames) real[name] = new FenceBlock(name);
        foreach (var name in Wave1WallNames) real[name] = new WallBlock(name);
        foreach (var name in Wave1StairNames) real[name] = new StairBlock(name);

        //Cross-collision bars and ladder/chain
        real["iron_bars"] = new IronBarsBlock("iron_bars");
        real["ladder"] = new LadderBlock("ladder");
        real["iron_chain"] = new ChainBlock("iron_chain");

        //Leaves and waterlogged vegetation
        foreach (var name in Wave1TintedLeavesNames) real[name] = new TintedParticleLeavesBlock(name);
        foreach (var name in Wave1UntintedLeavesNames) real[name] = new UntintedParticleLeavesBlock(name);
        real["mangrove_leaves"] = new MangroveLeavesBlock("mangrove_leaves");
        real["kelp_plant"] = new KelpPlantBlock("kelp_plant");
        real["mangrove_roots"] = new MangroveRootsBlock("mangrove_roots");
        real["bubble_column"] = new BubbleColumnBlock("bubble_column");
        real["glow_lichen"] = new GlowLichenBlock("glow_lichen");
        real["vine"] = new VineBlock("vine");

        //Flowers and tall plants
        foreach (var name in Wave1FlowerNames) real[name] = new FlowerBlock(name);
        real["wither_rose"] = new WitherRoseBlock("wither_rose");
        real["firefly_bush"] = new FireflyBushBlock("firefly_bush");
        foreach (var name in new[] { "sunflower", "lilac", "rose_bush", "peony" })
            real[name] = new TallFlowerBlock(name);
        foreach (var name in new[] { "tall_grass", "large_fern", "pitcher_plant" })
            real[name] = new DoublePlantBlock(name);

        //Soils and spreading blocks
        real["podzol"] = new SnowyBlock("podzol");
        real["mycelium"] = new MyceliumBlock("mycelium");
        real["rooted_dirt"] = new RootedDirtBlock("rooted_dirt");
        real["mud"] = new MudBlock("mud");
        real["netherrack"] = new NetherrackBlock("netherrack");
        real["crimson_nylium"] = new NyliumBlock("crimson_nylium");
        real["warped_nylium"] = new NyliumBlock("warped_nylium");

        //Standalone blocks
        real["barrier"] = new BarrierBlock("barrier");
        real["sponge"] = new SpongeBlock("sponge");
        real["wet_sponge"] = new WetSpongeBlock("wet_sponge");
        real["magma_block"] = new MagmaBlock("magma_block");
        real["slime_block"] = new SlimeBlock("slime_block");
        real["cobweb"] = new WebBlock("cobweb");
        real["ice"] = new IceBlock("ice");
        real["frosted_ice"] = new FrostedIceBlock("frosted_ice");
        real["redstone_ore"] = new RedStoneOreBlock("redstone_ore");
        real["deepslate_redstone_ore"] = new RedStoneOreBlock("deepslate_redstone_ore");
        foreach (var name in Wave1OreExperienceNames) real[name] = new DropExperienceBlock(name);
    }
}
