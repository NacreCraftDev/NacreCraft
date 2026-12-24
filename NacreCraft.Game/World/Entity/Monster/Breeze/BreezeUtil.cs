using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Monster;
using NacreCraft.Primitives;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;

namespace NacreCraft.Game.World.Entity.Monster;

//BreezeUtil breeze geometry helpers, maps to vanilla net.minecraft.world.entity.monster.breeze.BreezeUtil
public static class BreezeUtil
{
    //MaxLineOfSightTestRange minimum range the line of sight check allows, maps to vanilla MAX_LINE_OF_SIGHT_TEST_RANGE
    private const double MaxLineOfSightTestRange = 50.0;

    //RandomPointBehindTarget picks a point behind the enemy's facing direction at 4..8 blocks, maps to vanilla randomPointBehindTarget
    public static Vec3 RandomPointBehindTarget(LivingEntity enemy, RandomSource random)
    {
        const int SpreadDegrees = 90;
        var viewAngle = enemy.YRot + 180.0f + (float)random.NextGaussian() * SpreadDegrees / 2.0f;
        var radius = Mth.Lerp(random.NextFloat(), 4.0f, 8.0f);
        var direction = DirectionFromRotation(0.0f, viewAngle).Multiply(radius);
        return enemy.Pos.Add(direction);
    }

    //HasLineOfSight whether no colliding block lies between the breeze and target, maps to vanilla hasLineOfSight
    public static bool HasLineOfSight(Breeze breeze, Vec3 target)
    {
        var from = new Vec3(breeze.Pos.X, breeze.Pos.Y, breeze.Pos.Z);
        if (target.DistanceTo(from) > GetMaxLineOfSightTestRange(breeze)) return false;
        if (breeze.Level is not ServerLevel level) return false;
        return ServerBlockRaycast.Clip(level, from, target) is null;
    }

    private static double GetMaxLineOfSightTestRange(Breeze breeze)
        => Math.Max(MaxLineOfSightTestRange, breeze.GetAttributeValue(EntityAttributes.FollowRange));

    //DirectionFromRotation unit vector from pitch/yaw angles in degrees, maps to vanilla Vec3.directionFromRotation
    private static Vec3 DirectionFromRotation(float xRot, float yRot)
    {
        var yCos = Mth.Cos(-yRot * (Math.PI / 180.0) - Math.PI);
        var ySin = Mth.Sin(-yRot * (Math.PI / 180.0) - Math.PI);
        var xCos = -Mth.Cos(-xRot * (Math.PI / 180.0));
        var xSin = Mth.Sin(-xRot * (Math.PI / 180.0));
        return new Vec3(ySin * xCos, xSin, yCos * xCos);
    }
}
