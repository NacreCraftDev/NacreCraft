using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity;

//Leashable an entity that can be tied to a leash holder, maps to vanilla net.minecraft.world.entity.Leashable
//The holder state lives on Entity; the elastic physics helpers are reduced to the snap/elastic thresholds because NC has no
//leash rope simulation yet
public interface Leashable
{
    const string LeashTag = "leash";
    const double LeashTooFarDist = 12.0;
    const double LeashElasticDist = 6.0;
    const double MaximumAllowedLeashedDist = 16.0;

    NacreCraft.Registry.Entity? GetLeashHolder()
        => this is NacreCraft.Registry.Entity entity ? entity.GetLeashHolder() : null;

    void SetLeashedTo(NacreCraft.Registry.Entity holder, bool synchronize = true)
    {
        if (this is NacreCraft.Registry.Entity entity) entity.SetLeashedTo(holder, synchronize);
    }

    //DropLeash removes the leash and drops the lead item, maps to vanilla Leashable.dropLeash
    void DropLeash()
    {
        if (this is NacreCraft.Registry.Entity entity) Leashable.DropLeash(entity, dropLead: true);
    }

    //RemoveLeash removes the leash without dropping a lead item, maps to vanilla Leashable.removeLeash
    void RemoveLeash()
    {
        if (this is NacreCraft.Registry.Entity entity) Leashable.DropLeash(entity, dropLead: false);
    }

    bool IsLeashed() => GetLeashHolder() is not null;

    bool MayBeLeashed() => true;

    bool CanBeLeashed() => MayBeLeashed();

    bool CanHaveALeashAttachedTo(NacreCraft.Registry.Entity entity)
    {
        if (ReferenceEquals(this, entity)) return false;
        if (this is NacreCraft.Registry.Entity self && LeashDistanceTo(entity) > LeashSnapDistance()) return false;
        return CanBeLeashed();
    }

    //LeashableInArea collects leashable entities in a 32-block cube around the point, maps to vanilla leashableInArea
    static List<Leashable> LeashableInArea(ServerLevel level, Vec3 pos, Predicate<Leashable> test)
    {
        var box = new AABB(pos.X - 16.0, pos.Y - 16.0, pos.Z - 16.0, pos.X + 16.0, pos.Y + 16.0, pos.Z + 16.0);
        var result = new List<Leashable>();
        foreach (var entity in level.GetEntitiesOfClass<NacreCraft.Registry.Entity>(box))
            if (entity is Leashable leashable && test(leashable)) result.Add(leashable);
        return result;
    }

    //LeashableLeashedTo collects entities currently leashed to the given holder, maps to vanilla leashableLeashedTo
    static List<Leashable> LeashableLeashedTo(NacreCraft.Registry.Entity entity)
        => entity.Level is ServerLevel level
            ? LeashableInArea(level, entity.Pos, leashable => ReferenceEquals(leashable.GetLeashHolder(), entity))
            : new List<Leashable>();

    //DropLeash clears the holder, notifies the hook and optionally spawns the lead item on the server
    static void DropLeash(NacreCraft.Registry.Entity entity, bool dropLead)
    {
        if (entity.GetLeashHolder() is null) return;
        entity.ClearLeashHolder();
        if (entity is Leashable leashable) leashable.OnLeashRemoved();
        if (!dropLead || entity.Level is not ServerLevel level) return;
        var lead = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("lead"));
        if (lead is null) return;
        var stack = new ItemStack(lead.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
        if (entity is LivingEntity living) living.SpawnAtLocation(level, stack);
        else level.AddEntity(new ItemEntity(EntityTypes.ITEM, entity.Pos.X, entity.Pos.Y, entity.Pos.Z, stack));
    }

    double LeashDistanceTo(NacreCraft.Registry.Entity entity)
        => this is NacreCraft.Registry.Entity self ? self.Pos.DistanceTo(entity.Pos) : 0;

    double LeashElasticDistance() => LeashElasticDist;

    double LeashSnapDistance() => LeashTooFarDist;

    void WhenLeashedTo(NacreCraft.Registry.Entity leashHolder)
    {
    }

    void OnLeashRemoved()
    {
    }

    void OnElasticLeashPull()
    {
    }

    void LeashTooFarBehaviour()
    {
        DropLeash();
        OnLeashRemoved();
    }

    void CloseRangeLeashBehaviour(NacreCraft.Registry.Entity leashHolder)
    {
    }

    bool SupportQuadLeash() => false;

    Vec3 GetLeashOffset() => Vec3.Zero;

    //TickLeash checks the distance thresholds, maps to vanilla tickLeash (without the elastic force simulation)
    static void TickLeash(NacreCraft.Storage.ServerLevel level, NacreCraft.Registry.Entity entity)
    {
        if (entity is not Leashable leashable) return;
        var holder = leashable.GetLeashHolder();
        if (holder is null) return;
        var distance = leashable.LeashDistanceTo(holder);
        if (distance > MaximumAllowedLeashedDist)
        {
            leashable.LeashTooFarBehaviour();
        }
        else if (distance > leashable.LeashSnapDistance())
        {
            leashable.OnElasticLeashPull();
        }
        else if (distance > leashable.LeashElasticDistance())
        {
            leashable.CloseRangeLeashBehaviour(holder);
        }
    }
}
