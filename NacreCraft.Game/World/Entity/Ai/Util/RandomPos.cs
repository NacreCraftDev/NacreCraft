using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Entity.Ai.Util;

//RandomPos random position sampling helpers, maps to vanilla net.minecraft.world.entity.ai.util.RandomPos
public static class RandomPos
{
    private const int RandomPosAttempts = 10;

    public static BlockPos GenerateRandomDirection(RandomSource random, int horizontalDist, int verticalDist)
    {
        var xt = random.NextInt(2 * horizontalDist + 1) - horizontalDist;
        var yt = random.NextInt(2 * verticalDist + 1) - verticalDist;
        var zt = random.NextInt(2 * horizontalDist + 1) - horizontalDist;
        return new BlockPos(xt, yt, zt);
    }

    public static BlockPos? GenerateRandomDirectionWithinRadians(RandomSource random, double minHorizontalDist,
        double maxHorizontalDist, int verticalDist, int flyingHeight, double xDir, double zDir,
        double maxXzRadiansFromDir)
    {
        var yRadiansCenter = Math.Atan2(zDir, xDir) - Math.PI / 2.0;
        var yRadians = yRadiansCenter + (2.0 * random.NextFloat() - 1.0) * maxXzRadiansFromDir;
        var dist = (minHorizontalDist + Math.Sqrt(random.NextDouble()) * (maxHorizontalDist - minHorizontalDist))
                   * Math.Sqrt(2.0);
        var xt = -dist * Math.Sin(yRadians);
        var zt = dist * Math.Cos(yRadians);
        if (Math.Abs(xt) > maxHorizontalDist || Math.Abs(zt) > maxHorizontalDist) return null;
        var yt = random.NextInt(2 * verticalDist + 1) - verticalDist + flyingHeight;
        return new BlockPos((int)Math.Floor(xt), yt, (int)Math.Floor(zt));
    }

    public static BlockPos MoveUpOutOfSolid(BlockPos pos, int maxY, Func<BlockPos, bool> solidityTester)
    {
        if (!solidityTester(pos)) return pos;
        var current = pos.Offset(0, 1, 0);
        while (current.Y <= maxY && solidityTester(current)) current = current.Offset(0, 1, 0);
        return current;
    }

    public static Vec3? GenerateRandomPos(PathfinderMob mob, Func<BlockPos?> posSupplier)
        => GenerateRandomPos(posSupplier, pos => mob.GetWalkTargetValue(pos));

    public static Vec3? GenerateRandomPos(Func<BlockPos?> posSupplier, Func<BlockPos, double> positionWeightFunction)
    {
        var bestWeight = double.NegativeInfinity;
        BlockPos? bestPos = null;
        for (var i = 0; i < RandomPosAttempts; i++)
        {
            var pos = posSupplier();
            if (pos is not { } candidate) continue;
            var value = positionWeightFunction(candidate);
            if (value > bestWeight)
            {
                bestWeight = value;
                bestPos = candidate;
            }
        }
        return bestPos is { } found ? Vec3.AtBottomCenterOf(found) : null;
    }

    public static BlockPos GenerateRandomPosTowardDirection(PathfinderMob mob, double xzDist, RandomSource random,
        BlockPos direction)
    {
        var xt = (double)direction.X;
        var zt = (double)direction.Z;
        return new BlockPos(
            (int)Math.Floor(xt + mob.Pos.X),
            (int)Math.Floor(direction.Y + mob.Pos.Y),
            (int)Math.Floor(zt + mob.Pos.Z));
    }
}
