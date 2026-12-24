using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Entity.Ai.Targeting;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//Sensor a periodic brain scanner that writes memories, maps to vanilla net.minecraft.world.entity.ai.sensing.Sensor
public abstract class Sensor
{
    public const int DefaultScanRate = 20;

    private readonly int _scanRate;
    private long _timeToTick;

    protected Sensor(int scanRate) => _scanRate = scanRate;

    protected Sensor() : this(DefaultScanRate)
    {
    }

    public int ScanRate => _scanRate;

    //Tick decrements the scan timer and runs DoTick when it expires, maps to vanilla tick
    public void Tick(ServerLevel level, LivingEntity body)
    {
        if (--_timeToTick > 0) return;
        _timeToTick = _scanRate;
        DoTick(level, body);
    }

    //RandomlyDelayStart staggers the first scan so many mobs do not scan on the same tick, maps to vanilla randomlyDelayStart
    public void RandomlyDelayStart(RandomSource random) => _timeToTick = random.NextInt(_scanRate);

    protected abstract void DoTick(ServerLevel level, LivingEntity body);

    //Requires the memory types this sensor reads or writes, maps to vanilla requires
    public abstract IReadOnlyCollection<Memory.MemoryModuleType> Requires();

    //--- targeting helpers, maps to the static helpers on vanilla Sensor ---

    public static bool IsEntityTargetable(ServerLevel level, LivingEntity body, LivingEntity entity)
    {
        var conditions = TargetingConditions.ForNonCombat().Range(body.GetAttributeValue(EntityAttributes.FollowRange));
        if (IsAttackTarget(body, entity)) conditions.IgnoreInvisibilityTesting();
        return conditions.Test(level, body, entity);
    }

    public static bool IsEntityAttackable(ServerLevel level, LivingEntity body, LivingEntity target)
    {
        var conditions = TargetingConditions.ForCombat().Range(body.GetAttributeValue(EntityAttributes.FollowRange));
        if (IsAttackTarget(body, target)) conditions.IgnoreInvisibilityTesting();
        return conditions.Test(level, body, target);
    }

    public static bool IsEntityAttackableIgnoringLineOfSight(ServerLevel level, LivingEntity body, LivingEntity target)
    {
        var conditions = TargetingConditions.ForCombat().Range(body.GetAttributeValue(EntityAttributes.FollowRange))
            .IgnoreLineOfSight();
        if (IsAttackTarget(body, target)) conditions.IgnoreInvisibilityTesting();
        return conditions.Test(level, body, target);
    }

    public static Func<T, U, bool> RememberPositives<T, U>(int invocations, Func<T, U, bool> predicate)
    {
        var positivesLeft = 0;
        return (t, u) =>
        {
            if (!predicate(t, u)) return --positivesLeft >= 0;
            positivesLeft = invocations;
            return true;
        };
    }

    //WasEntityAttackableLastNTicks keeps answering true for a few checks after the entity was last attackable, maps to vanilla wasEntityAttackableLastNTicks
    public static Func<ServerLevel, LivingEntity, bool> WasEntityAttackableLastNTicks(LivingEntity body, int ticks)
        => RememberPositives<ServerLevel, LivingEntity>(ticks,
            (level, target) => IsEntityAttackable(level, body, target));

    private static bool IsAttackTarget(LivingEntity body, LivingEntity entity)
    {
        var brain = body.GetBrainOrNull();
        var memory = brain?.GetMemory(MemoryModuleType.AttackTarget);
        return memory is { IsPresent: true } && ReferenceEquals(memory.Value.Get(), entity);
    }
}

//Sensor<T> typed sensor base restricting the body type, maps to vanilla Sensor<E>
public abstract class Sensor<T> : Sensor where T : LivingEntity
{
    protected Sensor(int scanRate) : base(scanRate)
    {
    }

    protected Sensor()
    {
    }

    protected sealed override void DoTick(ServerLevel level, LivingEntity body) => DoTickTyped(level, (T)body);

    protected abstract void DoTickTyped(ServerLevel level, T body);
}

//DummySensor a sensor that scans nothing, maps to vanilla net.minecraft.world.entity.ai.sensing.DummySensor
public sealed class DummySensor : Sensor
{
    protected override void DoTick(ServerLevel level, LivingEntity body)
    {
    }

    public override IReadOnlyCollection<Memory.MemoryModuleType> Requires() => Array.Empty<Memory.MemoryModuleType>();
}
