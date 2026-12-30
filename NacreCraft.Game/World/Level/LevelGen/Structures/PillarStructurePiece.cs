using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Nbt;
using NacreCraft.Primitives;

namespace NacreCraft.Game.World.Level.LevelGen.Structures;

//PillarStructurePiece pillar piece, maps to a simplified vanilla StructurePiece subclass
//Provides the bounding box and NBT serialization for a single pillar; base point and height must round-trip
public sealed class PillarStructurePiece : StructurePiece
{
    public int Height { get; }

    public PillarStructurePiece(int baseX, int baseY, int baseZ, int height)
        : base(PillarPieceType.Instance, 0, new BoundingBoxInt(baseX, baseY, baseZ, baseX, baseY + height - 1, baseZ))
    {
        Height = height;
    }

    //FromTag restore a pillar from NBT; height comes from its own field, base point from the bounding box minimum
    public static PillarStructurePiece FromTag(CompoundTag tag)
    {
        var box = ReadBoundingBox(tag);
        return new PillarStructurePiece(box.MinX, box.MinY, box.MinZ, tag.GetIntOr("Height", 1));
    }

    //PostProcess places the stone column inside the target chunk, maps to vanilla StructurePiece.postProcess
    public override void PostProcess(WorldGenRegion region, int chunkX, int chunkZ)
    {
        var minX = Math.Max(BoundingBox.MinX, chunkX << 4);
        var maxX = Math.Min(BoundingBox.MaxX, (chunkX << 4) + 15);
        var minZ = Math.Max(BoundingBox.MinZ, chunkZ << 4);
        var maxZ = Math.Min(BoundingBox.MaxZ, (chunkZ << 4) + 15);
        if (minX > maxX || minZ > maxZ) return;
        var stone = Blocks.STONE.DefaultBlockState;
        for (var x = minX; x <= maxX; x++)
        for (var z = minZ; z <= maxZ; z++)
        for (var y = BoundingBox.MinY; y <= BoundingBox.MaxY; y++)
            region.SetBlockState(x, y, z, stone);
    }

    //AddAdditionalSaveData write the height field so deserialization can restore it
    protected override void AddAdditionalSaveData(CompoundTag tag)
        => tag.PutInt("Height", Height);
}
