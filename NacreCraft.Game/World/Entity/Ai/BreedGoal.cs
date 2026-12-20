using NacreCraft.Storage;
using AnimalEntity = NacreCraft.Game.World.Entity.Animal.Animal;

namespace NacreCraft.Game.World.Entity.Ai;

//BreedGoal makes two in-love animals walk together and breed, maps to vanilla net.minecraft.world.entity.ai.goal.BreedGoal
//The vanilla targeting conditions are reduced to a same-type nearest partner search inside eight blocks
public class BreedGoal : Goal
{
    protected readonly AnimalEntity Animal;
    private readonly Type _partnerType;
    protected AnimalEntity? Partner;
    private readonly double _speedModifier;
    private int _loveTime;

    public BreedGoal(AnimalEntity animal, double speedModifier) : this(animal, speedModifier, animal.GetType())
    {
    }

    public BreedGoal(AnimalEntity animal, double speedModifier, Type partnerType)
    {
        Animal = animal;
        _partnerType = partnerType;
        _speedModifier = speedModifier;
        SetFlags(Flag.Move | Flag.Look);
    }

    public override bool CanUse()
    {
        if (!Animal.IsInLove) return false;
        Partner = GetFreePartner();
        return Partner is not null;
    }

    public override bool CanContinueToUse()
        => Partner is { IsRemoved: false } partner && partner.IsInLove && _loveTime < 60 && !partner.IsPanicking();

    public override void Stop()
    {
        Partner = null;
        _loveTime = 0;
    }

    public override void Tick()
    {
        if (Partner is null) return;
        Animal.GetLookControl().SetLookAt(Partner, 10f, Animal.GetMaxHeadXRot());
        Animal.GetNavigation().MoveTo(Partner, _speedModifier);
        _loveTime++;
        if (_loveTime >= AdjustedTickDelay(60) && Animal.Pos.DistanceToSqr(Partner.Pos) < 9.0) Breed();
    }

    private AnimalEntity? GetFreePartner()
    {
        if (Animal.Level is not ServerLevel level) return null;
        var candidates = level.GetEntitiesOfClass<AnimalEntity>(Animal.BoundingBox.Inflate(8.0, 4.0, 8.0));
        AnimalEntity? partner = null;
        var closest = double.MaxValue;
        foreach (var candidate in candidates)
        {
            if (ReferenceEquals(candidate, Animal) || candidate.GetType() != _partnerType) continue;
            if (!Animal.CanMate(candidate) || candidate.IsPanicking()) continue;
            var distance = Animal.Pos.DistanceToSqr(candidate.Pos);
            if (distance >= closest) continue;
            closest = distance;
            partner = candidate;
        }
        return partner;
    }

    protected virtual void Breed()
    {
        if (Animal.Level is ServerLevel level && Partner is not null)
            Animal.SpawnChildFromBreeding(level, Partner);
    }
}
