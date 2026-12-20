using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Entity.Ai.Util;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;
using MemoryStatus = NacreCraft.Game.World.Entity.Ai.Memory.MemoryStatus;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//AnimalPanic runs a pathfinder mob away after panic-causing damage or while the panic memory is active
//Maps to vanilla net.minecraft.world.entity.ai.behavior.AnimalPanic
public sealed class AnimalPanic<E> : Behavior<E> where E : PathfinderMob
{
    private const int PanicDistanceHorizontal = 5;
    private const int PanicDistanceVertical = 4;

    private readonly float _speedMultiplier;
    private readonly Func<PathfinderMob, DamageSource, bool> _panicCausingDamageTypes;
    private readonly Func<E, Vec3?> _positionGetter;

    private static readonly ResourceKey<DamageType>[] PanicCauses =
    {
        DamageTypes.CACTUS, DamageTypes.FREEZE, DamageTypes.HOT_FLOOR, DamageTypes.SULFUR_CUBE_HOT,
        DamageTypes.IN_FIRE, DamageTypes.LAVA, DamageTypes.LIGHTNING_BOLT, DamageTypes.ON_FIRE,
        DamageTypes.ARROW, DamageTypes.DRAGON_BREATH, DamageTypes.EXPLOSION, DamageTypes.FIREBALL,
        DamageTypes.FIREWORKS, DamageTypes.INDIRECT_MAGIC, DamageTypes.MAGIC, DamageTypes.MOB_ATTACK,
        DamageTypes.MOB_PROJECTILE, DamageTypes.PLAYER_EXPLOSION, DamageTypes.SONIC_BOOM, DamageTypes.STING,
        DamageTypes.THROWN, DamageTypes.TRIDENT, DamageTypes.UNATTRIBUTED_FIREBALL, DamageTypes.WIND_CHARGE,
        DamageTypes.WITHER, DamageTypes.WITHER_SKULL, DamageTypes.PLAYER_ATTACK, DamageTypes.SPEAR,
        DamageTypes.MACE_SMASH,
    };

    public AnimalPanic(float speedMultiplier)
        : this(speedMultiplier, static (_, _) => true, mob => LandRandomPos.GetPos(mob, PanicDistanceHorizontal, PanicDistanceVertical))
    {
    }

    public AnimalPanic(float speedMultiplier, int flyHeight)
        : this(speedMultiplier, static (_, _) => true, mob =>
        {
            var view = mob.GetViewVector(0.0f);
            return AirAndWaterRandomPos.GetPos(mob, PanicDistanceHorizontal, PanicDistanceVertical, flyHeight,
                view.X, view.Z, Math.PI / 2.0);
        })
    {
    }

    public AnimalPanic(float speedMultiplier, Func<PathfinderMob, DamageSource, bool> panicCausingDamageTypes)
        : this(speedMultiplier, panicCausingDamageTypes,
            mob => LandRandomPos.GetPos(mob, PanicDistanceHorizontal, PanicDistanceVertical))
    {
    }

    public AnimalPanic(float speedMultiplier, Func<PathfinderMob, DamageSource, bool> panicCausingDamageTypes,
        Func<E, Vec3?> positionGetter)
        : base(new Dictionary<MemoryModuleType, MemoryStatus>
        {
            [MemoryModuleType.IsPanicking] = MemoryStatus.Registered,
            [MemoryModuleType.HurtBy] = MemoryStatus.Registered,
        }, 100, 120)
    {
        _speedMultiplier = speedMultiplier;
        _panicCausingDamageTypes = panicCausingDamageTypes;
        _positionGetter = positionGetter;
    }

    protected override bool CheckExtraStartConditionsTyped(ServerLevel level, E body)
    {
        var brain = body.GetBrain();
        var hurtBy = brain.GetMemory(MemoryModuleType.HurtBy);
        if (hurtBy.IsPresent && _panicCausingDamageTypes(body, hurtBy.Get())) return true;
        return brain.HasMemoryValue(MemoryModuleType.IsPanicking);
    }

    protected override bool CanStillUseTyped(ServerLevel level, E body, long timestamp) => true;

    protected override void StartTyped(ServerLevel level, E body, long timestamp)
    {
        body.GetBrain().SetMemory(MemoryModuleType.IsPanicking, true);
        body.GetBrain().EraseMemory(MemoryModuleType.WalkTarget);
        body.GetNavigation().Stop();
    }

    protected override void StopTyped(ServerLevel level, E body, long timestamp)
        => body.GetBrain().EraseMemory(MemoryModuleType.IsPanicking);

    protected override void TickTyped(ServerLevel level, E body, long timestamp)
    {
        if (!body.GetNavigation().IsDone()) return;
        var panicTo = GetPanicPos(body, level);
        if (panicTo is { } targetPos)
            body.GetBrain().SetMemory(MemoryModuleType.WalkTarget, new WalkTarget(targetPos, _speedMultiplier, 0));
    }

    private Vec3? GetPanicPos(E body, ServerLevel level)
    {
        if (body.IsOnFire && LookForWater(level, body) is { } water)
            return Vec3.AtBottomCenterOf(water);
        return _positionGetter(body);
    }

    private static BlockPos? LookForWater(ServerLevel level, PathfinderMob mob)
    {
        var origin = mob.BlockPosition();
        for (var dy = -1; dy <= 1; dy++)
        for (var dx = -PanicDistanceHorizontal; dx <= PanicDistanceHorizontal; dx++)
        for (var dz = -PanicDistanceHorizontal; dz <= PanicDistanceHorizontal; dz++)
        {
            var candidate = origin.Offset(dx, dy, dz);
            if (level.GetFluidState(candidate).IsWater) return candidate;
        }
        return null;
    }

    public static bool IsPanicCause(DamageSource source)
    {
        foreach (var key in PanicCauses)
            if (source.Is(key)) return true;
        return false;
    }
}
