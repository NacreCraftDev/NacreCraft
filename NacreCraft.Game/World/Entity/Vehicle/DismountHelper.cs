using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Vehicle;

//DismountHelper dismount position helpers, maps to vanilla net.minecraft.world.entity.vehicle.DismountHelper
//Collision-shape scans are simplified to world-border/air checks until the voxel shape layer is ported
public static class DismountHelper
{
    //OffsetsForDirection the eight candidate offsets around a facing, maps to vanilla offsetsForDirection
    public static int[][] OffsetsForDirection(Direction forward)
    {
        var right = forward.ClockWise;
        var left = right.Opposite;
        var back = forward.Opposite;
        return new[]
        {
            new[] { right.StepX, right.StepZ },
            new[] { left.StepX, left.StepZ },
            new[] { back.StepX + right.StepX, back.StepZ + right.StepZ },
            new[] { back.StepX + left.StepX, back.StepZ + left.StepZ },
            new[] { forward.StepX + right.StepX, forward.StepZ + right.StepZ },
            new[] { forward.StepX + left.StepX, forward.StepZ + left.StepZ },
            new[] { back.StepX, back.StepZ },
            new[] { forward.StepX, forward.StepZ },
        };
    }

    public static bool IsBlockFloorValid(double blockFloorHeight)
        => !double.IsInfinity(blockFloorHeight) && blockFloorHeight < 1.0;

    public static bool CanDismountTo(ServerLevel level, LivingEntity passenger, AABB box)
        => level.WorldBorder.IsWithinBounds(box);

    public static bool CanDismountTo(ServerLevel level, Vec3 location, LivingEntity passenger, Pose pose)
        => CanDismountTo(level, passenger, passenger.MakeBoundingBox(location));

    //FindCeilingFrom the first solid cell above pos, maps to vanilla findCeilingFrom
    public static double FindCeilingFrom(BlockPos pos, int blocks, Func<BlockPos, bool> isSolid)
    {
        for (var y = 0; y < blocks; y++)
        {
            var cursor = new BlockPos(pos.X, pos.Y + y, pos.Z);
            if (isSolid(cursor)) return pos.Y + y;
        }
        return double.PositiveInfinity;
    }

    //FindSafeDismountLocation the bottom-center of the block when it is a valid floor, maps to vanilla findSafeDismountLocation
    public static Vec3? FindSafeDismountLocation(EntityType<object> type, ServerLevel level, BlockPos pos, bool checkDangerous)
    {
        var below = new BlockPos(pos.X, pos.Y - 1, pos.Z);
        if (level.GetBlockState(below) is not { } state || state.IsAir) return null;
        return new Vec3(pos.X + 0.5, pos.Y, pos.Z + 0.5);
    }
}
