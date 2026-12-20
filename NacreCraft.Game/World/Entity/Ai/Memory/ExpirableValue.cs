namespace NacreCraft.Game.World.Entity.Ai.Memory;

//ExpirableValue a memory value with an optional remaining lifetime in ticks, maps to vanilla net.minecraft.world.entity.ai.memory.ExpirableValue
//A lifetime of zero means the value never expires
public sealed record ExpirableValue<T>(T Value, long TimeToLive)
{
    public static ExpirableValue<T> Of(T value) => new(value, 0);

    public static ExpirableValue<T> Of(T value, long timeToLive) => new(value, timeToLive);

    //CanExpire whether this value is counting down
    public bool CanExpire => TimeToLive > 0;

    //Tick decrements the lifetime by one and returns the value that remains, maps to vanilla tick
    //The caller clears the slot when the result is empty, which mirrors vanilla Optional.empty()
    public ExpirableValue<T>? Tick()
    {
        if (!CanExpire) return this;
        var remaining = TimeToLive - 1;
        return remaining <= 0 ? null : new ExpirableValue<T>(Value, remaining);
    }
}
