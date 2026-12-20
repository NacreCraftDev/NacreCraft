using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Codec;
using GameAnimal = NacreCraft.Game.World.Entity.Animal.Animal;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;
using MemoryStatus = NacreCraft.Game.World.Entity.Ai.Memory.MemoryStatus;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//AnimalMakeLove makes two animals of the same type approach and breed, maps to vanilla net.minecraft.world.entity.ai.behavior.AnimalMakeLove
public sealed class AnimalMakeLove : Behavior<GameAnimal>
{
    private const int BreedRange = 3;
    private readonly NacreCraft.Registry.EntityType<object> _partnerType;
    private readonly float _speedModifier;
    private readonly int _closeEnoughDistance;
    private long _spawnChildAtTime;

    public AnimalMakeLove(NacreCraft.Registry.EntityType<object> partnerType)
        : this(partnerType, 1.0f, 2)
    {
    }

    public AnimalMakeLove(NacreCraft.Registry.EntityType<object> partnerType, float speedModifier, int closeEnoughDistance)
        : base(new Dictionary<MemoryModuleType, MemoryStatus>
        {
            [MemoryModuleType.NearestVisibleLivingEntities] = MemoryStatus.ValuePresent,
            [MemoryModuleType.BreedTarget] = MemoryStatus.ValueAbsent,
            [MemoryModuleType.WalkTarget] = MemoryStatus.Registered,
            [MemoryModuleType.LookTarget] = MemoryStatus.Registered,
            [MemoryModuleType.IsPanicking] = MemoryStatus.ValueAbsent,
        }, 110)
    {
        _partnerType = partnerType;
        _speedModifier = speedModifier;
        _closeEnoughDistance = closeEnoughDistance;
    }

    protected override bool CheckExtraStartConditionsTyped(ServerLevel level, GameAnimal body)
        => body.IsInLove && FindValidBreedPartner(body).IsPresent;

    protected override void StartTyped(ServerLevel level, GameAnimal body, long timestamp)
    {
        var partner = FindValidBreedPartner(body).Get()!;
        body.GetBrain().SetMemory(MemoryModuleType.BreedTarget, partner);
        partner.GetBrain().SetMemory(MemoryModuleType.BreedTarget, body);
        BehaviorUtils.LockGazeAndWalkToEachOther(body, partner, _speedModifier, _closeEnoughDistance);
        var duration = 60 + body.GetRandom().NextInt(50);
        _spawnChildAtTime = timestamp + duration;
    }

    protected override bool CanStillUseTyped(ServerLevel level, GameAnimal body, long timestamp)
    {
        if (!HasBreedTargetOfRightType(body)) return false;
        var partner = GetBreedTarget(body);
        return partner.IsAlive() && body.CanMate(partner) && BehaviorUtils.EntityIsVisible(body.GetBrain(), partner)
               && timestamp <= _spawnChildAtTime && !body.IsPanicking() && !partner.IsPanicking();
    }

    protected override void TickTyped(ServerLevel level, GameAnimal body, long timestamp)
    {
        var partner = GetBreedTarget(body);
        BehaviorUtils.LockGazeAndWalkToEachOther(body, partner, _speedModifier, _closeEnoughDistance);
        if (body.Pos.DistanceToSqr(partner.Pos) < BreedRange * BreedRange && timestamp >= _spawnChildAtTime)
        {
            body.SpawnChildFromBreeding(level, partner);
            body.GetBrain().EraseMemory(MemoryModuleType.BreedTarget);
            partner.GetBrain().EraseMemory(MemoryModuleType.BreedTarget);
        }
    }

    protected override void StopTyped(ServerLevel level, GameAnimal body, long timestamp)
    {
        body.GetBrain().EraseMemory(MemoryModuleType.BreedTarget);
        body.GetBrain().EraseMemory(MemoryModuleType.WalkTarget);
        body.GetBrain().EraseMemory(MemoryModuleType.LookTarget);
        _spawnChildAtTime = 0L;
    }

    private GameAnimal GetBreedTarget(GameAnimal body)
        => (GameAnimal)body.GetBrain().GetMemory(MemoryModuleType.BreedTarget).Get();

    private bool HasBreedTargetOfRightType(GameAnimal body)
    {
        var brain = body.GetBrain();
        if (!brain.HasMemoryValue(MemoryModuleType.BreedTarget)) return false;
        var target = brain.GetMemory(MemoryModuleType.BreedTarget).Get();
        return ReferenceEquals(target.Type, _partnerType);
    }

    private Optional<GameAnimal> FindValidBreedPartner(GameAnimal body)
    {
        var visible = body.GetBrain().GetMemory(MemoryModuleType.NearestVisibleLivingEntities);
        if (!visible.IsPresent) return Optional<GameAnimal>.Empty();
        var match = visible.Get().FindClosest(entity =>
            entity is GameAnimal animal && ReferenceEquals(animal.Type, _partnerType)
            && body.CanMate(animal) && !animal.IsPanicking());
        return match.IsPresent && match.Get() is GameAnimal animal ? Optional<GameAnimal>.Of(animal) : Optional<GameAnimal>.Empty();
    }
}
