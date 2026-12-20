using NacreCraft.Codec;
using NacreCraft.Game.World.Entity.Ai.Sensing;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai.Memory;

//NearestVisibleLivingEntities a sorted nearby living entity list with a cached visibility test, maps to vanilla net.minecraft.world.entity.ai.memory.NearestVisibleLivingEntities
public sealed class NearestVisibleLivingEntities
{
    private static readonly NearestVisibleLivingEntities EmptyInstance = new();

    private readonly IReadOnlyList<LivingEntity> _nearbyEntities;
    private readonly Func<LivingEntity, bool> _lineOfSightTest;

    private NearestVisibleLivingEntities()
    {
        _nearbyEntities = Array.Empty<LivingEntity>();
        _lineOfSightTest = static _ => false;
    }

    public NearestVisibleLivingEntities(ServerLevel level, LivingEntity body, IReadOnlyList<LivingEntity> livingEntities)
    {
        _nearbyEntities = livingEntities;
        var cache = new Dictionary<LivingEntity, bool>();
        _lineOfSightTest = other =>
        {
            if (cache.TryGetValue(other, out var visible)) return visible;
            visible = Sensor.IsEntityTargetable(level, body, other);
            cache[other] = visible;
            return visible;
        };
    }

    public static NearestVisibleLivingEntities Empty() => EmptyInstance;

    public IReadOnlyList<LivingEntity> NearbyEntities => _nearbyEntities;

    //FindClosest returns the first entity in proximity order that matches the filter and is visible
    public Optional<LivingEntity> FindClosest(Func<LivingEntity, bool> filter)
    {
        foreach (var entity in _nearbyEntities)
            if (filter(entity) && _lineOfSightTest(entity))
                return Optional<LivingEntity>.Of(entity);
        return Optional<LivingEntity>.Empty();
    }

    public IEnumerable<LivingEntity> FindAll(Func<LivingEntity, bool> filter)
    {
        foreach (var entity in _nearbyEntities)
            if (filter(entity) && _lineOfSightTest(entity))
                yield return entity;
    }

    public IEnumerable<LivingEntity> Find(Func<LivingEntity, bool> filter) => FindAll(filter);

    public bool Contains(LivingEntity targetEntity)
        => _nearbyEntities.Contains(targetEntity) && _lineOfSightTest(targetEntity);

    public bool Contains(Func<LivingEntity, bool> filter)
    {
        foreach (var entity in _nearbyEntities)
            if (filter(entity) && _lineOfSightTest(entity))
                return true;
        return false;
    }
}
