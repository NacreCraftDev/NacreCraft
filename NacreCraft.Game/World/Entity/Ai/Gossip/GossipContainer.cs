using NacreCraft.Nbt;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Entity.Ai.Gossip;

//GossipContainer per-player gossip memories used for villager reputation
//Maps to vanilla net.minecraft.world.entity.ai.gossip.GossipContainer
public sealed class GossipContainer
{
    public const int DiscardThreshold = 2;

    public sealed record GossipEntry(Guid Target, GossipType Type, int Value)
    {
        public int WeightedValue => Value * Type.Weight;
    }

    private sealed class EntityGossips
    {
        public readonly Dictionary<GossipType, int> Entries = new();

        public int WeightedValue(Predicate<GossipType> types)
        {
            var sum = 0;
            foreach (var (type, value) in Entries)
                if (types(type)) sum += value * type.Weight;
            return sum;
        }

        public void Decay()
        {
            foreach (var type in Entries.Keys.ToList())
            {
                var newValue = Entries[type] - type.DecayPerDay;
                if (newValue < DiscardThreshold) Entries.Remove(type);
                else Entries[type] = newValue;
            }
        }

        public bool IsEmpty => Entries.Count == 0;

        public void MakeSureValueIsntTooLowOrTooHigh(GossipType type)
        {
            var value = Entries.GetValueOrDefault(type);
            if (value > type.Max) Entries[type] = type.Max;
            if (value < DiscardThreshold) Entries.Remove(type);
        }
    }

    private readonly Dictionary<Guid, EntityGossips> _gossips = new();

    public GossipContainer()
    {
    }

    public IReadOnlyDictionary<Guid, IReadOnlyDictionary<GossipType, int>> GossipEntries
    {
        get
        {
            var result = new Dictionary<Guid, IReadOnlyDictionary<GossipType, int>>();
            foreach (var (uuid, gossips) in _gossips)
                result[uuid] = new Dictionary<GossipType, int>(gossips.Entries);
            return result;
        }
    }

    public void Decay()
    {
        foreach (var uuid in _gossips.Keys.ToList())
        {
            var gossips = _gossips[uuid];
            gossips.Decay();
            if (gossips.IsEmpty) _gossips.Remove(uuid);
        }
    }

    private IEnumerable<GossipEntry> Unpack()
    {
        foreach (var (uuid, gossips) in _gossips)
            foreach (var (type, value) in gossips.Entries)
                yield return new GossipEntry(uuid, type, value);
    }

    private List<GossipEntry> SelectGossipsForTransfer(RandomSource random, int maxCount)
    {
        var entries = Unpack().ToList();
        if (entries.Count == 0) return new List<GossipEntry>();
        var ranges = new int[entries.Count];
        var rangesEnd = 0;
        for (var i = 0; i < entries.Count; i++)
        {
            rangesEnd += Math.Abs(entries[i].WeightedValue);
            ranges[i] = rangesEnd - 1;
        }
        if (rangesEnd <= 0) return new List<GossipEntry>();
        var results = new HashSet<GossipEntry>();
        for (var i = 0; i < maxCount; i++)
        {
            var choice = random.NextInt(rangesEnd);
            var selectedIndex = Array.BinarySearch(ranges, choice);
            results.Add(entries[selectedIndex < 0 ? ~selectedIndex : selectedIndex]);
        }
        return results.ToList();
    }

    private EntityGossips GetOrCreate(Guid target)
    {
        if (!_gossips.TryGetValue(target, out var gossips))
            _gossips[target] = gossips = new EntityGossips();
        return gossips;
    }

    public void TransferFrom(GossipContainer source, RandomSource random, int maxCount)
    {
        foreach (var entry in source.SelectGossipsForTransfer(random, maxCount))
        {
            var decayedValue = entry.Value - entry.Type.DecayPerTransfer;
            if (decayedValue < DiscardThreshold) continue;
            var entries = GetOrCreate(entry.Target).Entries;
            var merged = entries.TryGetValue(entry.Type, out var oldValue)
                ? Math.Max(oldValue, decayedValue)
                : decayedValue;
            entries[entry.Type] = merged;
        }
    }

    public int GetReputation(Guid entity, Predicate<GossipType> types)
        => _gossips.TryGetValue(entity, out var entry) ? entry.WeightedValue(types) : 0;

    public int GetReputation(Guid entity) => GetReputation(entity, static _ => true);

    public long GetCountForType(GossipType type, Func<double, bool> valueTest)
    {
        long count = 0;
        foreach (var gossips in _gossips.Values)
            if (valueTest(gossips.Entries.GetValueOrDefault(type) * type.Weight)) count++;
        return count;
    }

    public void Add(Guid target, GossipType type, int amountToAdd)
    {
        var gossips = GetOrCreate(target);
        var oldValue = gossips.Entries.GetValueOrDefault(type);
        var sum = oldValue + amountToAdd;
        var merged = sum > type.Max ? Math.Max(type.Max, oldValue) : sum;
        gossips.Entries[type] = merged;
        gossips.MakeSureValueIsntTooLowOrTooHigh(type);
        if (gossips.IsEmpty) _gossips.Remove(target);
    }

    public void Remove(Guid target, GossipType type, int amountToRemove) => Add(target, type, -amountToRemove);

    public void Remove(Guid target, GossipType type)
    {
        if (!_gossips.TryGetValue(target, out var gossips)) return;
        gossips.Entries.Remove(type);
        if (gossips.IsEmpty) _gossips.Remove(target);
    }

    public void Remove(GossipType type)
    {
        foreach (var uuid in _gossips.Keys.ToList())
        {
            var gossips = _gossips[uuid];
            gossips.Entries.Remove(type);
            if (gossips.IsEmpty) _gossips.Remove(uuid);
        }
    }

    public void Clear() => _gossips.Clear();

    public void PutAll(GossipContainer container)
    {
        foreach (var (target, gossips) in container._gossips)
        {
            var destination = GetOrCreate(target).Entries;
            foreach (var (type, value) in gossips.Entries) destination[type] = value;
        }
    }

    public GossipContainer Copy()
    {
        var copy = new GossipContainer();
        copy.PutAll(this);
        return copy;
    }

    //WriteTo serializes gossip entries into NBT for entity persistence
    public ListTag WriteTo()
    {
        var list = new ListTag();
        foreach (var entry in Unpack())
        {
            var compound = new CompoundTag();
            compound.PutString("Target", entry.Target.ToString());
            compound.PutString("Type", entry.Type.Id);
            compound.PutInt("Value", entry.Value);
            list.Add(compound);
        }
        return list;
    }

    public static GossipContainer ReadFrom(ListTag list)
    {
        var container = new GossipContainer();
        foreach (var tag in list)
        {
            if (tag is not CompoundTag compound) continue;
            if (!Guid.TryParse(compound.GetStringValue("Target"), out var target)) continue;
            var type = GossipType.ById(compound.GetStringValue("Type"));
            if (type is null) continue;
            var value = compound.GetIntValue("Value");
            if (value >= DiscardThreshold)
                container.GetOrCreate(target).Entries[type] = value;
        }
        return container;
    }
}
