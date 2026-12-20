using NacreCraft.Game.Server;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Scores;
using NacreCraft.Registry;
using GameEntity = NacreCraft.Registry.Entity;

namespace NacreCraft.Game.World.Entity;

//EntitySelector shared entity predicates, maps to vanilla net.minecraft.world.entity.EntitySelector
//Used by mob targeting, push handling and collision scanning; targets are filtered without allocating a selector object
public static class EntitySelector
{
    //ENTITY_STILL_ALIVE whether the entity is still alive, maps to vanilla ENTITY_STILL_ALIVE
    public static readonly Predicate<GameEntity> ENTITY_STILL_ALIVE = e => e.IsAlive();

    //LIVING_ENTITY_STILL_ALIVE whether it is a living entity and still alive, maps to vanilla LIVING_ENTITY_STILL_ALIVE
    public static readonly Predicate<GameEntity> LIVING_ENTITY_STILL_ALIVE = e => e.IsAlive() && e is LivingEntity;

    //ENTITY_NOT_BEING_RIDDEN whether it is alive, rides nothing and carries no passenger, maps to vanilla ENTITY_NOT_BEING_RIDDEN
    public static readonly Predicate<GameEntity> ENTITY_NOT_BEING_RIDDEN =
        e => e.IsAlive() && !e.IsVehicle && !e.IsPassenger;

    //CONTAINER_ENTITY_SELECTOR whether it is a container entity and alive, maps to vanilla CONTAINER_ENTITY_SELECTOR
    public static readonly Predicate<GameEntity> CONTAINER_ENTITY_SELECTOR = e => e is Container && e.IsAlive();

    //NO_CREATIVE_OR_SPECTATOR rejects creative and spectator players, maps to vanilla NO_CREATIVE_OR_SPECTATOR
    public static readonly Predicate<GameEntity> NO_CREATIVE_OR_SPECTATOR = e =>
    {
        if (e is not Player player) return true;
        if (player.IsSpectator()) return false;
        return player.GameMode != NacreCraft.Game.World.Level.GameType.Creative.Id;
    };

    //NO_SPECTATORS rejects spectators, maps to vanilla NO_SPECTATORS
    public static readonly Predicate<GameEntity> NO_SPECTATORS = e => !e.IsSpectator();

    //CAN_BE_COLLIDED_WITH non-spectator entities that can be collided with, maps to vanilla CAN_BE_COLLIDED_WITH
    public static readonly Predicate<GameEntity> CAN_BE_COLLIDED_WITH =
        e => NO_SPECTATORS(e) && e.CanBeCollidedWith(null);

    //CAN_BE_PICKED entities that can be picked by the crosshair, maps to vanilla CAN_BE_PICKED
    public static readonly Predicate<GameEntity> CAN_BE_PICKED = e => e.IsPickable;

    //WithinDistance keeps entities inside a sphere, maps to vanilla withinDistance
    public static Predicate<GameEntity> WithinDistance(double centerX, double centerY, double centerZ, double distance)
    {
        var distanceSqr = distance * distance;
        return input => input.DistanceToSqr(centerX, centerY, centerZ) <= distanceSqr;
    }

    //PushableBy entities that the given entity may push, maps to vanilla pushableBy
    //The collision rule of both teams decides whether a pair on the same or different teams can push each other
    //The vanilla client-only check for the local player is omitted because the entity layer has no LocalPlayer reference; server-side assumptions apply
    public static Predicate<GameEntity> PushableBy(GameEntity entity)
    {
        var ownTeam = GetTeam(entity);
        var ownCollisionRule = ownTeam?.GetCollisionRule() ?? Team.CollisionRule.ALWAYS;
        if (ownCollisionRule == Team.CollisionRule.NEVER) return _ => false;

        return input =>
        {
            if (!input.IsPushable) return false;
            var theirTeam = GetTeam(input);
            var theirCollisionRule = theirTeam?.GetCollisionRule() ?? Team.CollisionRule.ALWAYS;
            if (theirCollisionRule == Team.CollisionRule.NEVER) return false;
            var sameTeam = ownTeam is not null && ownTeam.IsAlliedTo(theirTeam);
            if ((ownCollisionRule == Team.CollisionRule.PUSH_OWN_TEAM
                 || theirCollisionRule == Team.CollisionRule.PUSH_OWN_TEAM) && sameTeam)
                return false;
            return (ownCollisionRule != Team.CollisionRule.PUSH_OTHER_TEAMS
                    && theirCollisionRule != Team.CollisionRule.PUSH_OTHER_TEAMS) || sameTeam;
        };
    }

    //NotRiding keeps entities that are not riding the given entity directly or through a chain, maps to vanilla notRiding
    public static Predicate<GameEntity> NotRiding(GameEntity entity)
        => input =>
        {
            while (input.IsPassenger)
            {
                var vehicle = input.Vehicle;
                if (ReferenceEquals(vehicle, entity)) return false;
                if (vehicle is null) break;
                input = vehicle;
            }
            return true;
        };

    //GetTeam resolves the scoreboard team of an entity through its server scoreboard, maps to vanilla Entity.getTeam
    private static PlayerTeam? GetTeam(GameEntity entity)
    {
        if (entity.Level is LevelAccessor accessor)
            return accessor.GetServer().Scoreboard.GetPlayersTeam(ScoreboardName(entity));
        if (entity is ServerPlayer { Server: { } server })
            return server.Scoreboard.GetPlayersTeam(ScoreboardName(entity));
        return null;
    }

    //ScoreboardName resolves the scoreboard key of an entity, maps to vanilla getScoreboardName
    //Players use their profile name; the base Player class has no profile, so it falls back to the UUID string like other entities
    private static string ScoreboardName(GameEntity entity)
        => entity is ServerPlayer serverPlayer ? serverPlayer.Profile.Name : entity.Uuid.ToString();
}
