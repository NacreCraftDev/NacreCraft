using NacreCraft.Codec;

namespace NacreCraft.Game.World.Entity.Ai.Memory;

//IMemorySlot type-erased memory slot, lets Brain store heterogeneous memory values in one map
public interface IMemorySlot
{
    bool HasValue { get; }

    object? Value { get; }

    //TimeToLive the remaining lifetime, zero when the value never expires
    long TimeToLive { get; }

    void Set(object? value, long timeToLive);

    void Clear();

    //Tick decrements an expiring value and clears it once the lifetime reaches zero
    void Tick();
}

//MemorySlot one typed memory value with an optional lifetime, maps to vanilla net.minecraft.world.entity.ai.memory.MemorySlot
//The value is absent when HasValue is false; T may be a value type such as Unit or int
public sealed class MemorySlot<T> : IMemorySlot
{
    private T? _value;
    private bool _hasValue;
    private bool _expires;
    private long _timeToLive;

    public bool HasValue => _hasValue;

    public object? Value => _hasValue ? _value : null;

    public long TimeToLive => _timeToLive;

    //GetValue the typed value as an Optional, maps to vanilla getValue
    public Optional<T> GetValue()
        => _hasValue ? Optional<T>.Of(_value!) : Optional<T>.Empty();

    //GetValueOrNull the raw value, useful when the caller knows the slot is present
    public T? GetValueOrNull() => _hasValue ? _value : default;

    public void Set(T value) => Set(value, 0);

    public void Set(T value, long timeToLive)
    {
        _value = value;
        _hasValue = true;
        _expires = timeToLive > 0;
        _timeToLive = timeToLive > 0 ? timeToLive : 0;
    }

    public void Clear()
    {
        _value = default;
        _hasValue = false;
        _expires = false;
        _timeToLive = 0;
    }

    //Tick matches vanilla MemorySlot.tick: check expiry before decrementing, so a value set to T ticks survives T further ticks
    public void Tick()
    {
        if (!_hasValue || !_expires) return;
        if (_timeToLive <= 0)
        {
            Clear();
            return;
        }
        _timeToLive--;
    }

    void IMemorySlot.Set(object? value, long timeToLive)
    {
        if (value is null)
        {
            Clear();
            return;
        }

        Set((T)value, timeToLive);
    }
}
