using NacreCraft.Game.World.Level.Block;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.LevelGen.Structure;

//Simple structure piece kinds for the procedural nether fortress generator
public enum FortressPieceKind
{
    Crossing,
    Room,
    Throne,
    Bridge,
    Stairs,
    EndFiller,
}

//Nether fortress piece generated procedurally from nether bricks and fences, maps to the pieces in vanilla NetherFortressPieces
//Vanilla places jigsaw-like template pieces; NC builds equivalent bridge/crossing/room geometry directly to stay independent of structure NBT availability
public sealed class FortressPiece : StructurePiece
{
    public FortressPieceKind Kind { get; }
    public Direction Direction { get; }

    public FortressPiece(FortressPieceKind kind, Direction direction, int genDepth, BoundingBoxInt boundingBox)
        : base(FortressPieceType.Instance, genDepth, boundingBox)
    {
        Kind = kind;
        Direction = direction;
    }

    public FortressPiece(CompoundTag tag)
        : base((StructurePieceType)FortressPieceType.Instance, tag)
    {
        Kind = (FortressPieceKind)tag.GetIntOr("Kind", 0);
        Direction = Direction.ById(tag.GetIntOr("Dir", Direction.NorthId));
    }

    public static FortressPiece FromTag(CompoundTag tag) => new(tag);

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        tag.PutInt("Kind", (int)Kind);
        tag.PutInt("Dir", Direction.Id3D);
    }

    public override void PostProcess(WorldGenRegion region, int chunkX, int chunkZ)
    {
        var minX = Math.Max(BoundingBox.MinX, chunkX << 4);
        var maxX = Math.Min(BoundingBox.MaxX, (chunkX << 4) + 15);
        var minZ = Math.Max(BoundingBox.MinZ, chunkZ << 4);
        var maxZ = Math.Min(BoundingBox.MaxZ, (chunkZ << 4) + 15);
        if (minX > maxX || minZ > maxZ) return;

        var bricks = FortressBlocks.NetherBricks;
        var fence = FortressBlocks.NetherBrickFence;
        var floorY = BoundingBox.MinY;
        var horizontalX = Direction.StepX != 0;
        var centerX = (BoundingBox.MinX + BoundingBox.MaxX) / 2;
        var centerZ = (BoundingBox.MinZ + BoundingBox.MaxZ) / 2;

        switch (Kind)
        {
            case FortressPieceKind.Bridge:
            {
                Fill(region, minX, maxX, minZ, maxZ, floorY, floorY, bricks);
                //Side railings; horizontal bridge rails run along Z and vertical bridge rails run along X
                if (horizontalX)
                {
                    FillIfAir(region, minX, maxX, BoundingBox.MinZ, BoundingBox.MinZ, floorY + 1, floorY + 1, fence);
                    FillIfAir(region, minX, maxX, BoundingBox.MaxZ, BoundingBox.MaxZ, floorY + 1, floorY + 1, fence);
                }
                else
                {
                    FillIfAir(region, BoundingBox.MinX, BoundingBox.MinX, minZ, maxZ, floorY + 1, floorY + 1, fence);
                    FillIfAir(region, BoundingBox.MaxX, BoundingBox.MaxX, minZ, maxZ, floorY + 1, floorY + 1, fence);
                }
                //Arched supports hanging below the deck every four blocks
                if (horizontalX)
                {
                    for (var x = BoundingBox.MinX + 2; x <= BoundingBox.MaxX - 2; x += 4)
                        Fill(region, x, x, centerZ - 1, centerZ + 1, floorY - 3, floorY - 1, bricks);
                }
                else
                {
                    for (var z = BoundingBox.MinZ + 2; z <= BoundingBox.MaxZ - 2; z += 4)
                        Fill(region, centerX - 1, centerX + 1, z, z, floorY - 3, floorY - 1, bricks);
                }
                break;
            }
            case FortressPieceKind.Stairs:
            {
                //Ascending step run along the piece direction
                var steps = horizontalX ? maxX - minX + 1 : maxZ - minZ + 1;
                for (var step = 0; step < steps; step++)
                {
                    var stepY = floorY + step;
                    if (horizontalX)
                    {
                        var x = Direction.StepX > 0 ? minX + step : maxX - step;
                        Fill(region, x, x, minZ, maxZ, stepY, stepY, bricks);
                        FillIfAir(region, x, x, minZ, minZ, stepY + 1, stepY + 1, fence);
                        FillIfAir(region, x, x, maxZ, maxZ, stepY + 1, stepY + 1, fence);
                    }
                    else
                    {
                        var z = Direction.StepZ > 0 ? minZ + step : maxZ - step;
                        Fill(region, minX, maxX, z, z, stepY, stepY, bricks);
                        FillIfAir(region, minX, minX, z, z, stepY + 1, stepY + 1, fence);
                        FillIfAir(region, maxX, maxX, z, z, stepY + 1, stepY + 1, fence);
                    }
                }
                break;
            }
            default:
            {
                //Solid floor for crossings and rooms
                Fill(region, minX, maxX, minZ, maxZ, floorY, floorY, bricks);
                //Outer wall band with cardinal openings; crossing keeps all four directions open
                var wallTop = floorY + Math.Min(4, BoundingBox.MaxY - floorY);
                var opening = Kind == FortressPieceKind.Crossing ? 3 : 2;
                for (var y = floorY + 1; y <= wallTop; y++)
                {
                    FillPerimeter(region, minX, maxX, minZ, maxZ, y, bricks,
                        centerX - opening, centerX + opening, centerZ - opening, centerZ + opening,
                        openNorth: Kind != FortressPieceKind.EndFiller,
                        openSouth: Kind != FortressPieceKind.EndFiller,
                        openWest: Kind != FortressPieceKind.EndFiller,
                        openEast: Kind != FortressPieceKind.EndFiller);
                }
                //Corner pillars up to the roof line
                var pillarTop = Math.Min(BoundingBox.MaxY, floorY + 6);
                Pillar(region, BoundingBox.MinX, floorY + 1, BoundingBox.MinZ, pillarTop, bricks, minX, maxX, minZ, maxZ);
                Pillar(region, BoundingBox.MaxX, floorY + 1, BoundingBox.MinZ, pillarTop, bricks, minX, maxX, minZ, maxZ);
                Pillar(region, BoundingBox.MinX, floorY + 1, BoundingBox.MaxZ, pillarTop, bricks, minX, maxX, minZ, maxZ);
                Pillar(region, BoundingBox.MaxX, floorY + 1, BoundingBox.MaxZ, pillarTop, bricks, minX, maxX, minZ, maxZ);
                if (Kind == FortressPieceKind.Room)
                {
                    //Partial parapet roof and corner trim
                    Fill(region, minX, maxX, minZ, minZ, wallTop + 1, wallTop + 1, bricks);
                    Fill(region, minX, maxX, maxZ, maxZ, wallTop + 1, wallTop + 1, bricks);
                }
                else if (Kind == FortressPieceKind.Throne)
                {
                    //Soul sand dais with nether wart blocks around a central throne platform
                    var wart = FortressBlocks.NetherWartBlock;
                    var soulSand = FortressBlocks.SoulSand;
                    Fill(region, centerX - 2, centerX + 2, centerZ - 2, centerZ + 2, floorY, floorY, soulSand);
                    FillIfAir(region, centerX - 3, centerX + 3, centerZ - 3, centerZ - 3, floorY + 1, floorY + 1, wart);
                    FillIfAir(region, centerX - 3, centerX + 3, centerZ + 3, centerZ + 3, floorY + 1, floorY + 1, wart);
                    Pillar(region, centerX, floorY, centerZ, floorY + 1, bricks, minX, maxX, minZ, maxZ);
                }
                break;
            }
        }
    }

    private static void Pillar(WorldGenRegion region, int x, int y1, int z, int y2, BlockState state,
        int minX, int maxX, int minZ, int maxZ)
    {
        if (x < minX || x > maxX || z < minZ || z > maxZ || y1 <= y2) return;
        for (var y = y1; y <= y2; y++) region.SetBlockState(x, y, z, state);
    }

    private static void FillPerimeter(WorldGenRegion region, int minX, int maxX, int minZ, int maxZ, int y,
        BlockState state, int openMinX, int openMaxX, int openMinZ, int openMaxZ,
        bool openNorth, bool openSouth, bool openWest, bool openEast)
    {
        for (var x = minX; x <= maxX; x++)
        {
            var inXOpening = x >= openMinX && x <= openMaxX;
            var inZOpening = x >= openMinZ && x <= openMaxZ;
            if (!(openNorth && inXOpening)) FillIfAir(region, x, x, minZ, minZ, y, y, state);
            if (!(openSouth && inZOpening)) FillIfAir(region, x, x, maxZ, maxZ, y, y, state);
        }
        for (var z = minZ; z <= maxZ; z++)
        {
            var inZOpening = z >= openMinZ && z <= openMaxZ;
            var inXOpening = z >= openMinX && z <= openMaxX;
            if (!(openWest && inZOpening)) FillIfAir(region, minX, minX, z, z, y, y, state);
            if (!(openEast && inXOpening)) FillIfAir(region, maxX, maxX, z, z, y, y, state);
        }
    }

    private static void Fill(WorldGenRegion region, int x1, int x2, int z1, int z2, int y1, int y2, BlockState state)
    {
        for (var x = x1; x <= x2; x++)
        for (var y = y1; y <= y2; y++)
        for (var z = z1; z <= z2; z++)
            region.SetBlockState(x, y, z, state);
    }

    private static void FillIfAir(WorldGenRegion region, int x1, int x2, int z1, int z2, int y1, int y2, BlockState state)
    {
        var air = Blocks.AIR.DefaultBlockState;
        for (var x = x1; x <= x2; x++)
        for (var y = y1; y <= y2; y++)
        for (var z = z1; z <= z2; z++)
        {
            var current = region.GetBlockState(x, y, z);
            if (current.Equals(air)) region.SetBlockState(x, y, z, state);
        }
    }
}

//FortressBlocks resolves the procedural fortress material block states from the block registry, falling back to stone
internal static class FortressBlocks
{
    public static BlockState NetherBricks => Lookup("nether_bricks");
    public static BlockState NetherBrickFence => Lookup("nether_brick_fence");
    public static BlockState SoulSand => Lookup("soul_sand");
    public static BlockState NetherWartBlock => Lookup("nether_wart_block");

    private static BlockState Lookup(string path)
    {
        if (BuiltInRegistries.BLOCK.GetValue(Identifier.WithDefaultNamespace(path)) is BlockBehaviour block)
            return block.DefaultBlockState;
        return Blocks.STONE.DefaultBlockState;
    }
}

//NetherFortressGenerator procedural layout for minecraft:fortress, maps to NetherFortressStructure.generatePieces
public static class NetherFortressGenerator
{
    private const int StartY = 64;
    private const int MinY = 48;
    private const int MaxY = 70;
    private const int MaxPieces = 28;
    private const int MaxDepth = 9;

    public static void Generate(GenerationContext context, StructurePiecesBuilder builder)
    {
        var random = context.Random;
        var chunkPos = context.ChunkPos;
        var startX = chunkPos.MinBlockX + 8;
        var startZ = chunkPos.MinBlockZ + 8;
        var startBox = new BoundingBoxInt(startX - 9, StartY, startZ - 9, startX + 9, StartY + 6, startZ + 9);
        var start = new FortressPiece(FortressPieceKind.Crossing, Direction.North, 0, startBox);
        var pieces = new List<StructurePiece> { start };
        var pending = new List<(BlockPos Pos, Direction Dir, int Depth)>
        {
            (new BlockPos(startX, StartY, startBox.MinZ - 1), Direction.North, 1),
            (new BlockPos(startBox.MaxX + 1, StartY, startZ), Direction.East, 1),
            (new BlockPos(startX, StartY, startBox.MaxZ + 1), Direction.South, 1),
            (new BlockPos(startBox.MinX - 1, StartY, startZ), Direction.West, 1),
        };

        while (pending.Count > 0 && pieces.Count < MaxPieces)
        {
            var index = random.NextInt(pending.Count);
            var (pos, dir, depth) = pending[index];
            pending.RemoveAt(index);
            if (depth > MaxDepth) continue;

            var kind = PickKind(random, depth);
            var box = CreateBox(pos, dir, kind, random);
            if (box.MaxY > MaxY || box.MinY < MinY) continue;
            var collision = false;
            foreach (var existing in pieces)
            {
                if (!existing.BoundingBox.Intersects(box)) continue;
                collision = true;
                break;
            }
            if (collision) continue;

            var piece = new FortressPiece(kind, dir, depth, box);
            pieces.Add(piece);
            if (kind == FortressPieceKind.EndFiller) continue;

            var forward = ForwardExit(box, dir);
            if (depth < MaxDepth) pending.Add((forward, dir, depth + 1));
            //Large rooms and crossings branch sideways with a decreasing chance
            if (kind is FortressPieceKind.Crossing or FortressPieceKind.Room or FortressPieceKind.Throne
                && depth < MaxDepth - 1)
            {
                var left = TurnLeft(dir);
                var right = TurnRight(dir);
                var midX = (box.MinX + box.MaxX) / 2;
                var midZ = (box.MinZ + box.MaxZ) / 2;
                if (random.NextFloat() < 0.65f)
                    pending.Add((new BlockPos(left.StepX != 0 ? (left.StepX > 0 ? box.MaxX : box.MinX) : midX,
                        box.MinY,
                        left.StepZ != 0 ? (left.StepZ > 0 ? box.MaxZ : box.MinZ) : midZ), left, depth + 1));
                if (random.NextFloat() < 0.65f)
                    pending.Add((new BlockPos(right.StepX != 0 ? (right.StepX > 0 ? box.MaxX : box.MinX) : midX,
                        box.MinY,
                        right.StepZ != 0 ? (right.StepZ > 0 ? box.MaxZ : box.MinZ) : midZ), right, depth + 1));
            }
        }

        foreach (var piece in pieces) builder.AddPiece(piece);
    }

    private static FortressPieceKind PickKind(RandomSource random, int depth)
    {
        if (depth >= MaxDepth) return FortressPieceKind.EndFiller;
        var roll = random.NextInt(100);
        if (depth >= MaxDepth - 2) return roll < 55 ? FortressPieceKind.EndFiller : FortressPieceKind.Bridge;
        return roll switch
        {
            < 34 => FortressPieceKind.Bridge,
            < 54 => FortressPieceKind.Room,
            < 70 => FortressPieceKind.Crossing,
            < 80 => FortressPieceKind.Stairs,
            < 88 => FortressPieceKind.Throne,
            _ => FortressPieceKind.EndFiller,
        };
    }

    private static BoundingBoxInt CreateBox(BlockPos attach, Direction dir, FortressPieceKind kind, RandomSource random)
    {
        var y = attach.Y;
        if (kind == FortressPieceKind.Stairs)
        {
            var length = 6;
            var width = 7;
            var height = 7;
            if (dir.StepX != 0)
                return BoxForX(attach, dir.StepX, length, width, height, y);
            return BoxForZ(attach, dir.StepZ, length, width, height, y);
        }
        if (kind == FortressPieceKind.Bridge)
        {
            var length = 11 + random.NextInt(9);
            var width = 5;
            var height = 6;
            if (dir.StepX != 0)
                return BoxForX(attach, dir.StepX, length, width, height, y);
            return BoxForZ(attach, dir.StepZ, length, width, height, y);
        }

        var size = kind switch
        {
            FortressPieceKind.Room => 15,
            FortressPieceKind.Throne => 15,
            FortressPieceKind.EndFiller => 5,
            _ => 19,
        };
        var roomHeight = kind == FortressPieceKind.EndFiller ? 5 : 7;
        //Rooms attach with their edge touching the exit, centered on the entry direction
        var x0 = dir == Direction.East ? attach.X : dir == Direction.West ? attach.X - size + 1 : attach.X - size / 2;
        var z0 = dir == Direction.South ? attach.Z : dir == Direction.North ? attach.Z - size + 1 : attach.Z - size / 2;
        return new BoundingBoxInt(x0, y, z0, x0 + size - 1, y + roomHeight - 1, z0 + size - 1);
    }

    private static BoundingBoxInt BoxForX(BlockPos attach, int step, int length, int width, int height, int y)
    {
        var minX = step > 0 ? attach.X : attach.X - length + 1;
        var minZ = attach.Z - width / 2;
        return new BoundingBoxInt(minX, y, minZ, minX + length - 1, y + height - 1, minZ + width - 1);
    }

    private static BoundingBoxInt BoxForZ(BlockPos attach, int step, int length, int width, int height, int y)
    {
        var minZ = step > 0 ? attach.Z : attach.Z - length + 1;
        var minX = attach.X - width / 2;
        return new BoundingBoxInt(minX, y, minZ, minX + width - 1, y + height - 1, minZ + length - 1);
    }

    private static BlockPos ForwardExit(BoundingBoxInt box, Direction dir)
    {
        var centerX = (box.MinX + box.MaxX) / 2;
        var centerZ = (box.MinZ + box.MaxZ) / 2;
        if (dir.StepX > 0) return new BlockPos(box.MaxX + 1, box.MinY, centerZ);
        if (dir.StepX < 0) return new BlockPos(box.MinX - 1, box.MinY, centerZ);
        if (dir.StepZ > 0) return new BlockPos(centerX, box.MinY, box.MaxZ + 1);
        if (dir.StepZ < 0) return new BlockPos(centerX, box.MinY, box.MinZ - 1);
        return new BlockPos(centerX, box.MinY, centerZ);
    }

    private static Direction TurnLeft(Direction dir)
    {
        if (dir.StepZ < 0) return Direction.West;
        if (dir.StepX < 0) return Direction.South;
        if (dir.StepZ > 0) return Direction.East;
        if (dir.StepX > 0) return Direction.North;
        return dir;
    }

    private static Direction TurnRight(Direction dir)
    {
        if (dir.StepZ < 0) return Direction.East;
        if (dir.StepX > 0) return Direction.South;
        if (dir.StepZ > 0) return Direction.West;
        if (dir.StepX < 0) return Direction.North;
        return dir;
    }
}

//FortressPieceType structure piece type for FortressPiece, maps to the legacy NetherFortress piece types
public sealed class FortressPieceType : StructurePieceType
{
    public static readonly FortressPieceType Instance =
        Register(Identifier.WithDefaultNamespace("nether_fortress"), new FortressPieceType());

    private FortressPieceType()
        : base(Identifier.WithDefaultNamespace("nether_fortress")) { }

    public override StructurePiece Load(StructurePieceSerializationContext context, CompoundTag tag)
        => FortressPiece.FromTag(tag);
}
