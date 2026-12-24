using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//PlayerDetector selects players around a trial spawner or vault, maps to vanilla net.minecraft.world.level.block.entity.trialspawner.PlayerDetector
public interface PlayerDetector
{
    //NO_CREATIVE_PLAYERS counts non-creative non-spectator players in range, maps to vanilla NO_CREATIVE_PLAYERS
    public static readonly PlayerDetector NoCreativePlayers = new DelegatePlayerDetector((level, selector, pos, range, requireLineOfSight) =>
    {
        var players = selector.GetPlayers(level, player =>
            player.BlockPosition().AsVec3i().CloserThan(pos.AsVec3i(), range)
            && !player.IsCreative()
            && !player.IsSpectator());
        return FilterSight(level, pos, requireLineOfSight, players);
    });

    //INCLUDING_CREATIVE_PLAYERS counts creative players too but excludes spectators, maps to vanilla INCLUDING_CREATIVE_PLAYERS
    public static readonly PlayerDetector IncludingCreativePlayers = new DelegatePlayerDetector((level, selector, pos, range, requireLineOfSight) =>
    {
        var players = selector.GetPlayers(level, player =>
            player.BlockPosition().AsVec3i().CloserThan(pos.AsVec3i(), range) && !player.IsSpectator());
        return FilterSight(level, pos, requireLineOfSight, players);
    });

    //SHEEP debug detector treats sheep as players, maps to vanilla SHEEP
    public static readonly PlayerDetector Sheep = new DelegatePlayerDetector((level, selector, pos, range, requireLineOfSight) =>
    {
        var area = new AABB(pos.X - range, pos.Y - range, pos.Z - range,
            pos.X + 1.0 + range, pos.Y + 1.0 + range, pos.Z + 1.0 + range);
        var entities = selector.GetEntities<NacreCraft.Registry.Entity>(level, EntityTypes.SHEEP, area,
            entity => entity.IsAlive());
        var result = new List<Guid>();
        foreach (var entity in entities)
        {
            if (requireLineOfSight && !InLineOfSight(level, Vec3.AtCenterOf(pos), entity.GetEyePosition())) continue;
            result.Add(entity.Uuid);
        }
        return result;
    });

    List<Guid> Detect(ServerLevel level, EntitySelector selector, BlockPos spawnerPos,
        double requiredPlayerRange, bool requireLineOfSight);

    //InLineOfSight whether a visual block ray from origin to destination is unobstructed, maps to vanilla inLineOfSight
    public static bool InLineOfSight(ServerLevel level, Vec3 origin, Vec3 dest)
    {
        var hit = ServerBlockRaycast.ClipVisual(level, dest, origin);
        return hit is null || hit.Value.BlockPos == BlockPosContaining(origin);
    }

    //BlockPosContaining floors a world position into its containing block cell
    public static BlockPos BlockPosContaining(Vec3 position)
        => new((int)Math.Floor(position.X), (int)Math.Floor(position.Y), (int)Math.Floor(position.Z));

    private static List<Guid> FilterSight(ServerLevel level, BlockPos pos, bool requireLineOfSight,
        IReadOnlyList<Player> players)
    {
        var result = new List<Guid>(players.Count);
        var origin = Vec3.AtCenterOf(pos);
        foreach (var player in players)
        {
            if (requireLineOfSight && !InLineOfSight(level, origin, player.GetEyePosition())) continue;
            result.Add(player.Uuid);
        }
        return result;
    }

    //EntitySelector selects players and entities for a detector, maps to vanilla PlayerDetector.EntitySelector
    public interface EntitySelector
    {
        //SELECT_FROM_LEVEL reads players and entities from the live server level
        public static readonly EntitySelector SelectFromLevel = new LevelEntitySelector();

        List<Player> GetPlayers(ServerLevel level, Predicate<Player> selector);

        List<T> GetEntities<T>(ServerLevel level, EntityType<object> type, AABB area, Predicate<T> selector)
            where T : NacreCraft.Registry.Entity;

        public static EntitySelector OnlySelectPlayer(Player player) => OnlySelectPlayers(new[] { player });

        public static EntitySelector OnlySelectPlayers(IEnumerable<Player> players)
            => new FixedEntitySelector(players.ToList());
    }
}

//DelegatePlayerDetector runs a supplied detection function
internal sealed class DelegatePlayerDetector(
    Func<ServerLevel, PlayerDetector.EntitySelector, BlockPos, double, bool, List<Guid>> detect) : PlayerDetector
{
    public List<Guid> Detect(ServerLevel level, PlayerDetector.EntitySelector selector, BlockPos spawnerPos,
        double requiredPlayerRange, bool requireLineOfSight)
        => detect(level, selector, spawnerPos, requiredPlayerRange, requireLineOfSight);
}

//LevelEntitySelector selects from the level's entity collection
internal sealed class LevelEntitySelector : PlayerDetector.EntitySelector
{
    public List<Player> GetPlayers(ServerLevel level, Predicate<Player> selector)
        => level.GetAllEntities().OfType<Player>()
            .Where(player => !player.IsRemoved && selector(player)).ToList();
    public List<T> GetEntities<T>(ServerLevel level, EntityType<object> type, AABB area, Predicate<T> selector)
        where T : NacreCraft.Registry.Entity
    {
        var result = new List<T>();
        foreach (var entity in level.GetAllEntities())
        {
            if (entity.IsRemoved || !ReferenceEquals(entity.Type, type) || !entity.BoundingBox.Intersects(area)) continue;
            if (entity is T typed && selector(typed)) result.Add(typed);
        }
        return result;
    }
}

//FixedEntitySelector selects only from a fixed player list, used by vault and test configurations
internal sealed class FixedEntitySelector(IReadOnlyList<Player> players) : PlayerDetector.EntitySelector
{
    public List<Player> GetPlayers(ServerLevel level, Predicate<Player> selector)
        => players.Where(player => selector(player)).ToList();

    public List<T> GetEntities<T>(ServerLevel level, EntityType<object> type, AABB area, Predicate<T> selector)
        where T : NacreCraft.Registry.Entity
        => players.Where(player => ReferenceEquals(player.Type, type) && area.Intersects(player.BoundingBox))
            .Select(player => player as T).Where(player => player is not null && selector(player!))
            .Select(player => player!).ToList();
}
