using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster;

//MonsterSupport shared reduced AI helpers for the monster package entries
//NC's goal/navigation layer is still small, so ranged and flying monsters share direct target selection and steering here
internal static class MonsterSupport
{
    public static Player? FindNearestPlayer(Mob mob, ServerLevel level, double range)
    {
        var players = level.GetEntitiesOfClass<Player>(mob.BoundingBox.Inflate(range, 4.0, range),
            player => !player.IsSpectator() && player.IsAlive());
        Player? nearest = null;
        var best = range * range;
        foreach (var player in players)
        {
            var distance = player.Pos.DistanceToSqr(mob.Pos);
            if (distance >= best) continue;
            best = distance;
            nearest = player;
        }
        return nearest;
    }

    public static bool HasLineOfSight(Mob mob, LivingEntity target)
        => mob.GetSensing().HasLineOfSight(target);

    public static void MoveToward(Mob mob, LivingEntity target, double speed)
    {
        var dx = target.Pos.X - mob.Pos.X;
        var dy = target.Pos.Y + target.Height * 0.5 - (mob.Pos.Y + mob.Height * 0.5);
        var dz = target.Pos.Z - mob.Pos.Z;
        var length = Math.Sqrt(dx * dx + dy * dy + dz * dz);
        if (length > 1.0E-4)
            mob.SetDeltaMovement(new Vec3(dx / length * speed, dy / length * speed, dz / length * speed));
        mob.GetLookControl().SetLookAt(target);
    }

    public static void HoverToward(Mob mob, LivingEntity? target, double speed)
    {
        if (target is not null)
        {
            MoveToward(mob, target, speed);
            return;
        }
        var movement = mob.Velocity;
        mob.SetDeltaMovement(new Vec3(movement.X * 0.8, 0.02, movement.Z * 0.8));
    }
}
