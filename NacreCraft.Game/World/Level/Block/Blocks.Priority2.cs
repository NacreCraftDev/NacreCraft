namespace NacreCraft.Game.World.Level.Block;

//Priority 2 Types registration: block classes needed by the falling-block, landing hooks, lightning, cauldron drip and copper chest work
//Uses the same table-driven property injection as the other partial registration files
public static partial class Blocks
{
    private static readonly string[] CopperPrefixes =
    {
        "", "exposed_", "weathered_", "oxidized_",
        "waxed_", "waxed_exposed_", "waxed_weathered_", "waxed_oxidized_",
    };

    private static string[] CopperFamily(string baseName)
        => CopperPrefixes.Select(prefix => prefix + baseName).ToArray();

    private static void RegisterTypesPriority2(Dictionary<string, BlockBehaviour> real)
    {
        //Falling blocks, anvils and suspicious sand/gravel
        real["sand"] = new SandBlock("sand");
        real["red_sand"] = new SandBlock("red_sand");
        real["gravel"] = new ColoredFallingBlock("gravel");
        foreach (var color in NacreCraft.Game.World.Items.DyeColor.Values)
        {
            var name = $"{color.Name}_concrete_powder";
            real[name] = new ConcretePowderBlock(name);
        }
        foreach (var name in new[] { "anvil", "chipped_anvil", "damaged_anvil" })
            real[name] = new AnvilBlock(name);
        real["suspicious_sand"] = new BrushableBlock("suspicious_sand");
        real["suspicious_gravel"] = new BrushableBlock("suspicious_gravel");
        real["hay_block"] = new HayBlock("hay_block");

        //Stalactite drip source
        real["pointed_dripstone"] = new PointedDripstoneBlock("pointed_dripstone");

        //Full copper cubes and the cut/chiseled variants
        foreach (var name in new[]
                 {
                     "copper_block", "exposed_copper", "weathered_copper", "oxidized_copper",
                     "waxed_copper_block", "waxed_exposed_copper", "waxed_weathered_copper", "waxed_oxidized_copper",
                 })
            real[name] = new WeatheringCopperFullBlock(name);
        foreach (var name in CopperFamily("cut_copper"))
            real[name] = new WeatheringCopperFullBlock(name);
        foreach (var name in CopperFamily("chiseled_copper"))
            real[name] = new WeatheringCopperFullBlock(name);

        //Copper building families that oxidize over random ticks
        foreach (var name in CopperFamily("copper_bars")) real[name] = new WeatheringCopperBarsBlock(name);
        foreach (var name in CopperFamily("copper_chain")) real[name] = new WeatheringCopperChainBlock(name);
        foreach (var name in CopperFamily("copper_grate")) real[name] = new WeatheringCopperGrateBlock(name);
        foreach (var name in CopperFamily("copper_bulb")) real[name] = new WeatheringCopperBulbBlock(name);
        foreach (var name in CopperFamily("copper_lantern")) real[name] = new WeatheringLanternBlock(name);
        foreach (var name in CopperFamily("copper_golem_statue"))
            real[name] = new WeatheringCopperGolemStatueBlock(name);
        foreach (var name in CopperFamily("copper_door")) real[name] = new WeatheringCopperDoorBlock(name);
        foreach (var name in CopperFamily("copper_trapdoor"))
            real[name] = new WeatheringCopperTrapDoorBlock(name);
        foreach (var name in CopperFamily("cut_copper_slab")) real[name] = new WeatheringCopperSlabBlock(name);
        foreach (var name in CopperFamily("cut_copper_stairs")) real[name] = new WeatheringCopperStairBlock(name);

        //Copper chests: waxed variants use the non-weathering chest block, unwaxed ones oxidize and honor open viewers
        foreach (var name in CopperFamily("copper_chest"))
        {
            real[name] = name.StartsWith("waxed_", StringComparison.Ordinal)
                ? new CopperChestBlock(name)
                : new WeatheringCopperChestBlock(name);
        }

        //Lightning rods: unwaxed rods weather, waxed rods keep the plain lightning rod behavior
        foreach (var name in CopperFamily("lightning_rod"))
        {
            real[name] = name.StartsWith("waxed_", StringComparison.Ordinal)
                ? new LightningRodBlock(name)
                : new WeatheringLightningRodBlock(name);
        }
    }
}
