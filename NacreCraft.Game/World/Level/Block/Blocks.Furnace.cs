using NacreCraft.Game.Server;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//V-8 smelting blocks; right-click opens the screen, and the burning state is toggled via the lit property by the block entity tick
public static partial class Blocks
{
    public static readonly FurnaceBlock FURNACE = new("furnace");
    public static readonly BlastFurnaceBlock BLAST_FURNACE = new("blast_furnace");
    public static readonly SmokerBlock SMOKER = new("smoker");

    //RegisterFurnaces registers smelting blocks into the real block table
    private static void RegisterFurnaces(Dictionary<string, BlockBehaviour> real)
    {
        BlockBehaviour[] blocks = { FURNACE, BLAST_FURNACE, SMOKER };
        foreach (var block in blocks) real[block.Id.Path] = block;
    }

    //FurnaceBlock furnace, maps to vanilla net.minecraft.world.level.block.FurnaceBlock
    //Inherits the complete Types.AbstractFurnaceBlock behavior: placement facing, lit state, menu opening and comparator output
    public class FurnaceBlock : AbstractFurnaceBlock
    {
        public FurnaceBlock(string name) : base(name) { }
    }

    //BlastFurnaceBlock blast furnace, maps to vanilla net.minecraft.world.level.block.BlastFurnaceBlock
    public sealed class BlastFurnaceBlock : FurnaceBlock
    {
        public BlastFurnaceBlock(string name) : base(name) { }
    }

    //SmokerBlock smoker, maps to vanilla net.minecraft.world.level.block.SmokerBlock
    public sealed class SmokerBlock : FurnaceBlock
    {
        public SmokerBlock(string name) : base(name) { }
    }
}
