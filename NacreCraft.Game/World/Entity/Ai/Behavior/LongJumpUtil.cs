using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//LongJumpUtil ballistic jump trajectory solver, maps to vanilla net.minecraft.world.entity.ai.behavior.LongJumpUtil
public static class LongJumpUtil
{
    //CalculateJumpVectorForAngle solves the launch velocity reaching targetPos at the given launch angle, falling short when it cannot
    //Maps to vanilla calculateJumpVectorForAngle; checkCollision sweeps the path for blocks
    public static Optional<Vec3> CalculateJumpVectorForAngle(Mob body, Vec3 targetPos, float maxJumpVelocity, int angle,
        bool checkCollision)
    {
        var mobPos = body.Pos;
        var directionVectorPlane = new Vec3(targetPos.X - mobPos.X, 0.0, targetPos.Z - mobPos.Z).Normalize().Multiply(0.5);
        var adjustedTarget = targetPos.Subtract(directionVectorPlane);
        var directionVector = adjustedTarget.Subtract(mobPos);
        var angRad = angle * (float)Math.PI / 180.0f;
        var xzAng = Math.Atan2(directionVector.Z, directionVector.X);
        var r2 = directionVector.Subtract(new Vec3(0.0, directionVector.Y, 0.0)).LengthSqr();
        var r = Math.Sqrt(r2);
        var y = directionVector.Y;
        var g = body.DefaultGravity;
        var sin2Ang = Math.Sin(2.0 * angRad);
        var cosAngSqr = Math.Pow(Math.Cos(angRad), 2.0);
        var sinAngRad = Math.Sin(angRad);
        var cosAngRad = Math.Cos(angRad);
        var sinXzAng = Math.Sin(xzAng);
        var cosXzAng = Math.Cos(xzAng);
        var denominator = r * sin2Ang - 2.0 * y * cosAngSqr;
        if (Math.Abs(denominator) < 1e-12) return Optional<Vec3>.Empty();
        var v0Sqr = r2 * g / denominator;
        if (v0Sqr < 0.0 || double.IsNaN(v0Sqr) || double.IsInfinity(v0Sqr)) return Optional<Vec3>.Empty();
        var v0 = Math.Sqrt(v0Sqr);
        if (v0 > maxJumpVelocity) return Optional<Vec3>.Empty();
        var v0r = v0 * cosAngRad;
        var v0y = v0 * sinAngRad;
        if (checkCollision)
        {
            var samples = (int)Math.Ceiling(r / v0r) * 2;
            var ri = 0.0;
            Vec3? previousPos = null;
            var width = body.Width;
            var height = body.Height;
            for (var i = 0; i < samples - 1; i++)
            {
                ri += r / samples;
                var yi = sinAngRad / cosAngRad * ri
                         - Math.Pow(ri, 2.0) * g / (2.0 * v0Sqr * Math.Pow(cosAngRad, 2.0));
                var xi = ri * cosXzAng;
                var zi = ri * sinXzAng;
                var samplePos = new Vec3(mobPos.X + xi, mobPos.Y + yi, mobPos.Z + zi);
                if (previousPos is { } previous && !IsClearTransition(body, width, height, previous, samplePos))
                    return Optional<Vec3>.Empty();
                previousPos = samplePos;
            }
        }
        return Optional<Vec3>.Of(new Vec3(v0r * cosXzAng, v0y, v0r * sinXzAng).Multiply(0.95));
    }

    //IsClearTransition sweeps the swept segment with the mob's box, maps to vanilla isClearTransition
    private static bool IsClearTransition(Mob body, double width, double height, Vec3 position1, Vec3 position2)
    {
        var direction = position2.Subtract(position1);
        var minDimension = Math.Min(width, height);
        if (minDimension <= 0.0) return true;
        var checks = (int)Math.Ceiling(direction.Length() / minDimension);
        var normalizedDirection = direction.Normalize();
        var nextPointToCheck = position1;
        for (var i = 0; i < checks; i++)
        {
            nextPointToCheck = i == checks - 1
                ? position2
                : nextPointToCheck.Add(normalizedDirection.Multiply(minDimension * 0.9f));
            if (!NoCollision(body, nextPointToCheck, width, height)) return false;
        }
        return true;
    }

    private static bool NoCollision(Mob body, Vec3 pos, double width, double height)
    {
        if (body.Level is not ServerLevel level) return true;
        var half = width / 2.0;
        var box = new AABB(pos.X - half, pos.Y, pos.Z - half, pos.X + half, pos.Y + height, pos.Z + half);
        var collision = new LevelCollisionGetter(level, level.MinBuildHeight >> 4,
            (level.MaxBuildHeight - level.MinBuildHeight) >> 4);
        CollisionGetter view = collision;
        return view.NoCollision(body, box);
    }
}
