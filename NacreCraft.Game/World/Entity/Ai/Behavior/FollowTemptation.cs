using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Primitives;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;
using MemoryStatus = NacreCraft.Game.World.Entity.Ai.Memory.MemoryStatus;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//FollowTemptation follows the player holding a tempting item, maps to vanilla net.minecraft.world.entity.ai.behavior.FollowTemptation
public sealed class FollowTemptation : Behavior<PathfinderMob>
{
    public const int TemptationCooldown = 100;
    public const double DefaultCloseEnoughDist = 2.5;
    public const double BackedUpCloseEnoughDist = 3.5;

    private readonly Func<LivingEntity, float> _speedModifier;
    private readonly Func<LivingEntity, double> _closeEnoughDistance;
    private readonly bool _lookInTheEyes;

    public FollowTemptation(Func<LivingEntity, float> speedModifier)
        : this(speedModifier, _ => DefaultCloseEnoughDist)
    {
    }

    public FollowTemptation(Func<LivingEntity, float> speedModifier, Func<LivingEntity, double> closeEnoughDistance)
        : this(speedModifier, closeEnoughDistance, false)
    {
    }

    public FollowTemptation(Func<LivingEntity, float> speedModifier, Func<LivingEntity, double> closeEnoughDistance,
        bool lookInTheEyes)
        : base(new Dictionary<MemoryModuleType, MemoryStatus>
        {
            [MemoryModuleType.LookTarget] = MemoryStatus.Registered,
            [MemoryModuleType.WalkTarget] = MemoryStatus.Registered,
            [MemoryModuleType.TemptationCooldownTicks] = MemoryStatus.ValueAbsent,
            [MemoryModuleType.IsTempted] = MemoryStatus.ValueAbsent,
            [MemoryModuleType.TemptingPlayer] = MemoryStatus.ValuePresent,
            [MemoryModuleType.BreedTarget] = MemoryStatus.ValueAbsent,
            [MemoryModuleType.IsPanicking] = MemoryStatus.ValueAbsent,
        })
    {
        _speedModifier = speedModifier;
        _closeEnoughDistance = closeEnoughDistance;
        _lookInTheEyes = lookInTheEyes;
    }

    protected float GetSpeedModifier(PathfinderMob body) => _speedModifier(body);

    private Optional<Player> GetTemptingPlayer(PathfinderMob body)
        => body.GetBrain().GetMemory(MemoryModuleType.TemptingPlayer);

    protected override bool TimedOut(long timestamp) => false;

    protected override bool CanStillUseTyped(ServerLevel level, PathfinderMob body, long timestamp)
        => GetTemptingPlayer(body).IsPresent && !body.GetBrain().HasMemoryValue(MemoryModuleType.BreedTarget)
           && !body.GetBrain().HasMemoryValue(MemoryModuleType.IsPanicking);

    protected override void StartTyped(ServerLevel level, PathfinderMob body, long timestamp)
        => body.GetBrain().SetMemory(MemoryModuleType.IsTempted, true);

    protected override void StopTyped(ServerLevel level, PathfinderMob body, long timestamp)
    {
        var brain = body.GetBrain();
        brain.SetMemory(MemoryModuleType.TemptationCooldownTicks, TemptationCooldown);
        brain.EraseMemory(MemoryModuleType.IsTempted);
        brain.EraseMemory(MemoryModuleType.WalkTarget);
        brain.EraseMemory(MemoryModuleType.LookTarget);
    }

    protected override void TickTyped(ServerLevel level, PathfinderMob body, long timestamp)
    {
        var player = GetTemptingPlayer(body).Get();
        var brain = body.GetBrain();
        brain.SetMemory(MemoryModuleType.LookTarget, new EntityTracker(player, true));
        var closeEnough = _closeEnoughDistance(body);
        if (body.Pos.DistanceToSqr(player.Pos) < closeEnough * closeEnough)
            brain.EraseMemory(MemoryModuleType.WalkTarget);
        else
            brain.SetMemory(MemoryModuleType.WalkTarget,
                new WalkTarget(new EntityTracker(player, _lookInTheEyes, _lookInTheEyes), GetSpeedModifier(body), 2));
    }
}
