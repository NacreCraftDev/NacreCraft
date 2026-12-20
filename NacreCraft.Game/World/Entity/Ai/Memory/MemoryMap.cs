using NacreCraft.Codec;

namespace NacreCraft.Game.World.Entity.Ai.Memory;

//MemoryMap an immutable set of memory values, maps to vanilla net.minecraft.world.entity.ai.memory.MemoryMap
//Used by spawn eggs, structure mobs and data-driven entity templates to seed a brain in one operation
public sealed class MemoryMap
{
    public sealed record Entry(MemoryModuleType Type, ExpirableValue<object> Value);

    private readonly Dictionary<MemoryModuleType, ExpirableValue<object>> _memories;

    public MemoryMap(IReadOnlyDictionary<MemoryModuleType, ExpirableValue<object>> memories)
        => _memories = new Dictionary<MemoryModuleType, ExpirableValue<object>>(memories);

    public MemoryMap(IEnumerable<Entry> memories)
        => _memories = memories.ToDictionary(entry => entry.Type, entry => entry.Value);

    public IReadOnlyDictionary<MemoryModuleType, ExpirableValue<object>> Memories => _memories;

    public Optional<ExpirableValue<object>> GetMemory(MemoryModuleType type)
        => _memories.TryGetValue(type, out var value)
            ? Optional<ExpirableValue<object>>.Of(value)
            : Optional<ExpirableValue<object>>.Empty();

    public Optional<T> GetMemory<T>(MemoryModuleType<T> type)
    {
        if (!_memories.TryGetValue(type, out var value) || value.Value is not T typed)
            return Optional<T>.Empty();
        return Optional<T>.Of(typed);
    }

    public static Builder Create() => new();

    public sealed class Builder
    {
        private readonly Dictionary<MemoryModuleType, ExpirableValue<object>> _memories = new();

        public Builder Add<T>(MemoryModuleType<T> type, T value)
        {
            _memories[type] = ExpirableValue<object>.Of(value!);
            return this;
        }

        public Builder Add<T>(MemoryModuleType<T> type, T value, long timeToLive)
        {
            _memories[type] = ExpirableValue<object>.Of(value!, timeToLive);
            return this;
        }

        public MemoryMap Build() => new(_memories);
    }
}
