using NacreCraft.Codec;
using NacreCraft.Primitives;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Level.Block;

//SelectableSlotContainer behavior contract, maps to vanilla net.minecraft.world.level.block.SelectableSlotContainer
//Blocks laid out as a rows-by-columns grid of selectable slots, such as chiseled bookshelves and shelves,
//use the hit position on the clicked face to resolve which slot was selected
public interface SelectableSlotContainer
{
    //GetRows number of slot rows, maps to vanilla getRows
    int GetRows();

    //GetColumns number of slot columns, maps to vanilla getColumns
    int GetColumns();

    //GetHitSlot resolves the slot index from the hit position on the given block face, maps to vanilla getHitSlot
    //Returns empty when the hit face is not the block's facing or the hit cannot be mapped
    Optional<int> GetHitSlot(BlockHitResult hitResult, Direction blockFacing)
    {
        var coordinates = GetRelativeHitCoordinatesForBlockFace(hitResult, blockFacing);
        if (!coordinates.IsPresent) return Optional<int>.Empty();
        var hit = coordinates.Get();
        var row = GetSection(1.0f - hit.Y, GetRows());
        var column = GetSection(hit.X, GetColumns());
        return Optional<int>.Of(column + row * GetColumns());
    }

    //GetRelativeHitCoordinatesForBlockFace projects the world hit point onto the block face, maps to vanilla getRelativeHitCoordinatesForBlockFace
    //X increases left to right along the face and Y increases upward
    private static Optional<Vec2> GetRelativeHitCoordinatesForBlockFace(BlockHitResult hitResult,
        Direction blockFacing)
    {
        var hitDirection = hitResult.Direction;
        if (blockFacing != hitDirection) return Optional<Vec2>.Empty();
        var hitBlockPos = hitResult.BlockPos.Offset(hitDirection);
        var relativeX = hitResult.Location.X - hitBlockPos.X;
        var relativeY = hitResult.Location.Y - hitBlockPos.Y;
        var relativeZ = hitResult.Location.Z - hitBlockPos.Z;
        if (hitDirection == Direction.North)
            return Optional<Vec2>.Of(new Vec2((float)(1.0 - relativeX), (float)relativeY));
        if (hitDirection == Direction.South)
            return Optional<Vec2>.Of(new Vec2((float)relativeX, (float)relativeY));
        if (hitDirection == Direction.West)
            return Optional<Vec2>.Of(new Vec2((float)relativeZ, (float)relativeY));
        if (hitDirection == Direction.East)
            return Optional<Vec2>.Of(new Vec2((float)(1.0 - relativeZ), (float)relativeY));
        return Optional<Vec2>.Empty();
    }

    //GetSection maps a 0..1 relative coordinate to a 0..maxSections-1 section index, maps to vanilla getSection
    private static int GetSection(float relativeCoordinate, int maxSections)
    {
        var targetedPixel = relativeCoordinate * 16.0f;
        var sectionSize = 16.0f / maxSections;
        return Mth.Clamp(Mth.Floor(targetedPixel / sectionSize), 0, maxSections - 1);
    }
}
