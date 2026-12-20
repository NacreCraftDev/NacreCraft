using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Targeting;
using NacreCraft.Game.World.Level;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.Server;

//ServerEntityGetter server entity lookup and targeting queries, maps to vanilla net.minecraft.server.level.ServerEntityGetter
//Extends the level entity getter with nearest-player/nearest-entity queries using TargetingConditions. Default implementations
//delegate to the underlying storage level so a level that only exposes entity storage keeps working without extra plumbing.
public interface ServerEntityGetter : EntityGetter
{
    NacreCraft.Registry.Entity? GetEntity(int entityId);

    //GetEntity lookup by uuid, maps to the vanilla EntityGetter.getEntity(UUID) helper
    NacreCraft.Registry.Entity? GetEntity(Guid uuid) => GetLevel().GetEntity(uuid);

    //GetLevel the underlying storage level, maps to vanilla getLevel
    NacreCraft.Storage.ServerLevel GetLevel()
        => throw new InvalidOperationException("ServerEntityGetter.GetLevel must be implemented by the level");

    IReadOnlyList<NacreCraft.Registry.Entity> EntityGetter.GetEntities(
        NacreCraft.Registry.Entity? except, AABB bb, Predicate<NacreCraft.Registry.Entity>? selector)
    {
        var candidates = GetLevel().GetEntitiesOfClass<NacreCraft.Registry.Entity>(bb, entity =>
            !ReferenceEquals(entity, except)
            && bb.Intersects(entity.BoundingBox)
            && (selector is null || selector(entity)));
        return candidates.ToList();
    }

    IReadOnlyList<Player> EntityGetter.Players()
    {
        var world = new AABB(-30000000, -20000000, -30000000, 30000000, 20000000, 30000000);
        return GetLevel().GetEntitiesOfClass<Player>(world).ToList();
    }

    //GetNearestPlayer nearest matching player to the source, maps to vanilla getNearestPlayer
    Player? GetNearestPlayer(TargetingConditions targetConditions, LivingEntity source)
        => GetNearestEntity((IReadOnlyList<Player>)Players(), targetConditions, source,
            source.Pos.X, source.Pos.Y, source.Pos.Z);

    Player? GetNearestPlayer(TargetingConditions targetConditions, LivingEntity source,
        double x, double y, double z)
        => GetNearestEntity((IReadOnlyList<Player>)Players(), targetConditions, source, x, y, z);

    Player? GetNearestPlayer(TargetingConditions targetConditions, double x, double y, double z)
        => GetNearestEntity((IReadOnlyList<Player>)Players(), targetConditions, null, x, y, z);

    //GetNearestEntity nearest matching entity of a runtime type inside the box, maps to vanilla getNearestEntity(Class, ...)
    T? GetNearestEntity<T>(TargetingConditions targetConditions, LivingEntity? source,
        double x, double y, double z, AABB bb) where T : LivingEntity
        => GetNearestEntity((IReadOnlyList<T>)GetEntitiesOfClass<T>(bb, static _ => true), targetConditions, source, x, y, z);

    //GetNearestEntity nearest entity whose runtime type matches the class token
    LivingEntity? GetNearestEntity(Type type, TargetingConditions targetConditions, LivingEntity? source,
        double x, double y, double z, AABB bb)
    {
        ArgumentNullException.ThrowIfNull(type);
        double best = double.MaxValue;
        LivingEntity? nearest = null;
        foreach (var entity in GetEntities(null, bb))
        {
            if (entity is not LivingEntity living || !type.IsInstanceOfType(living)) continue;
            if (!targetConditions.Test(GetLevel(), source, living)) continue;
            var distance = living.DistanceToSqr(x, y, z);
            if (distance >= best) continue;
            best = distance;
            nearest = living;
        }
        return nearest;
    }

    //GetNearestEntity nearest entity of a type tag inside the box, maps to vanilla getNearestEntity(TagKey, ...)
    LivingEntity? GetNearestEntity(TagKey<EntityType<object>> tag, TargetingConditions targetConditions,
        LivingEntity? source, double x, double y, double z, AABB bb)
    {
        ArgumentNullException.ThrowIfNull(tag);
        double best = double.MaxValue;
        LivingEntity? nearest = null;
        foreach (var entity in GetEntitiesOfClass<LivingEntity>(bb, static _ => true))
        {
            if (entity.Type is null) continue;
            var set = BuiltInRegistries.ENTITY_TYPE.Get(tag);
            if (set is null || !set.Contains(BuiltInRegistries.ENTITY_TYPE.WrapAsHolder(entity.Type))) continue;
            if (!targetConditions.Test(GetLevel(), source, entity)) continue;
            var distance = entity.DistanceToSqr(x, y, z);
            if (distance >= best) continue;
            best = distance;
            nearest = entity;
        }
        return nearest;
    }

    //GetNearestEntity nearest entity in a list without targeting conditions, maps to the simple vanilla overload
    T? GetNearestEntity<T>(IReadOnlyList<T> entities, double x, double y, double z) where T : NacreCraft.Registry.Entity
    {
        var best = -1.0;
        T? result = default;
        foreach (var entity in entities)
        {
            if (entity is null) continue;
            var distance = entity.DistanceToSqr(x, y, z);
            if (best != -1.0 && distance >= best) continue;
            best = distance;
            result = entity;
        }
        return result;
    }

    //GetNearestEntity nearest entity in a list that passes the targeting conditions
    T? GetNearestEntity<T>(IReadOnlyList<T> entities, TargetingConditions targetConditions,
        LivingEntity? source, double x, double y, double z) where T : LivingEntity
    {
        var best = -1.0;
        T? result = default;
        foreach (var entity in entities)
        {
            if (entity is null) continue;
            if (!targetConditions.Test(GetLevel(), source, entity)) continue;
            var distance = entity.DistanceToSqr(x, y, z);
            if (best != -1.0 && distance >= best) continue;
            best = distance;
            result = entity;
        }
        return result;
    }

    //GetNearbyPlayers matching players whose position is inside the box, maps to vanilla getNearbyPlayers
    List<Player> GetNearbyPlayers(TargetingConditions targetConditions, LivingEntity source, AABB bb)
    {
        var found = new List<Player>();
        foreach (var player in Players())
        {
            if (!bb.Contains(player.Pos)) continue;
            if (!targetConditions.Test(GetLevel(), source, player)) continue;
            found.Add(player);
        }
        return found;
    }

    //GetNearbyEntities matching entities of the runtime type inside the box, maps to vanilla getNearbyEntities
    List<T> GetNearbyEntities<T>(TargetingConditions targetConditions, LivingEntity source, AABB bb)
        where T : LivingEntity
    {
        var nearby = GetEntitiesOfClass<T>(bb, static _ => true);
        var result = new List<T>(nearby.Count);
        foreach (var entity in nearby)
        {
            if (!targetConditions.Test(GetLevel(), source, entity)) continue;
            result.Add(entity);
        }
        return result;
    }
}

//StorageServerEntityGetter adapts a storage ServerLevel to the game-layer ServerEntityGetter contract
//Uses the persistent level's entity manager indexes when available and falls back to the base level's entity queries
public sealed class StorageServerEntityGetter : ServerEntityGetter
{
    private readonly NacreCraft.Storage.ServerLevel _level;

    public StorageServerEntityGetter(NacreCraft.Storage.ServerLevel level)
        => _level = level ?? throw new ArgumentNullException(nameof(level));

    public NacreCraft.Storage.ServerLevel GetLevel() => _level;

    public NacreCraft.Registry.Entity? GetEntity(int entityId)
    {
        if (_level is PersistentServerLevel persistent)
            return persistent.EntityManager.GetByEntityId(entityId);
        var world = new AABB(-30000000, -20000000, -30000000, 30000000, 20000000, 30000000);
        foreach (var entity in _level.GetEntitiesOfClass<NacreCraft.Registry.Entity>(world))
            if (entity.EntityId == entityId) return entity;
        return null;
    }

    public NacreCraft.Registry.Entity? GetEntity(Guid uuid) => _level.GetEntity(uuid);
}
