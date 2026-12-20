using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Registry;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;
using MemoryStatus = NacreCraft.Game.World.Entity.Ai.Memory.MemoryStatus;
using Villager = NacreCraft.Game.World.Entity.Npc.Villager.Villager;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//VillagerGoalPackages brain activity packages for villagers, maps to vanilla net.minecraft.world.entity.ai.behavior.VillagerGoalPackages
//Raid/pre-raid/hide packages wait for the raid subsystem; the remaining activities use the implemented POI and stroll behaviors
public static class VillagerGoalPackages
{
    private const float StrollSpeed = 0.4f;

    public static IReadOnlyList<(int Priority, BehaviorControl Behavior)> GetCorePackage(
        Holder<VillagerProfession> profession, float speedModifier) => new (int, BehaviorControl)[]
    {
        (0, new Swim<Villager>(0.8f)),
        (0, new LookAtTargetSink(45, 90)),
        (0, ValidateNearbyPoi.Create(profession.Value.HeldJobSite, MemoryModuleType.JobSite)),
        (0, ValidateNearbyPoi.Create(profession.Value.AcquirableJobSite, MemoryModuleType.PotentialJobSite)),
        (1, new MoveToTargetSink()),
        GetMinimalLookBehavior(),
        (6, AcquirePoi.Create(profession.Value.AcquirableJobSite, MemoryModuleType.JobSite, true,
            MemoryModuleType.PotentialJobSite)),
        (10, AcquirePoi.Create(holder => holder.Is(PoiTypes.HOME), MemoryModuleType.Home, false)),
        (10, AcquirePoi.Create(holder => holder.Is(PoiTypes.MEETING), MemoryModuleType.MeetingPoint, false)),
        (10, AssignProfessionFromJobSite.Create()),
        (99, UpdateActivityFromSchedule.Create()),
    };

    public static IReadOnlyList<(int Priority, BehaviorControl Behavior)> GetWorkPackage(
        Holder<VillagerProfession> profession, float speedModifier) => new (int, BehaviorControl)[]
    {
        (2, SetWalkTargetFromBlockMemory.Create(MemoryModuleType.JobSite, speedModifier, 9, 100, 1200)),
        (5, new RunOne(new (BehaviorControl, int)[]
        {
            (profession.Is(VillagerProfession.FARMER) ? new WorkAtComposter() : new WorkAtPoi(), 7),
            (StrollAroundPoi.Create(MemoryModuleType.JobSite, StrollSpeed, 4), 2),
            (StrollToPoi.Create(MemoryModuleType.JobSite, StrollSpeed, 1, 10), 5),
            (StrollToPoiList.Create(MemoryModuleType.SecondaryJobSite, speedModifier, 1, 6, MemoryModuleType.JobSite), 5),
            (new DoNothing(30, 60), 3),
        })),
        GetMinimalLookBehavior(),
        (99, UpdateActivityFromSchedule.Create()),
    };

    public static IReadOnlyList<(int Priority, BehaviorControl Behavior)> GetPlayPackage(float speedModifier)
        => new (int, BehaviorControl)[]
        {
            (0, new MoveToTargetSink(80, 120)),
            (5, new RunOne(new (BehaviorControl, int)[]
            {
                (RandomStroll.Stroll(speedModifier), 2),
                (SetWalkTargetFromLookTarget.Create(speedModifier, 2), 1),
                (new DoNothing(20, 40), 2),
            })),
            GetFullLookBehavior(),
            (99, UpdateActivityFromSchedule.Create()),
        };

    public static IReadOnlyList<(int Priority, BehaviorControl Behavior)> GetRestPackage(float speedModifier)
        => new (int, BehaviorControl)[]
        {
            (2, SetWalkTargetFromBlockMemory.Create(MemoryModuleType.Home, speedModifier, 1, 150, 1200)),
            (3, ValidateNearbyPoi.Create(holder => holder.Is(PoiTypes.HOME), MemoryModuleType.Home)),
            (5, new RunOne(new (BehaviorControl, int)[]
            {
                (new DoNothing(20, 40), 1),
            })),
            GetMinimalLookBehavior(),
            (99, UpdateActivityFromSchedule.Create()),
        };

    public static IReadOnlyList<(int Priority, BehaviorControl Behavior)> GetMeetPackage(float speedModifier)
        => new (int, BehaviorControl)[]
        {
            (2, SetWalkTargetFromBlockMemory.Create(MemoryModuleType.MeetingPoint, speedModifier, 6, 100, 200)),
            (3, ValidateNearbyPoi.Create(holder => holder.Is(PoiTypes.MEETING), MemoryModuleType.MeetingPoint)),
            (5, new RunOne(new (BehaviorControl, int)[]
            {
                (StrollAroundPoi.Create(MemoryModuleType.MeetingPoint, StrollSpeed, 40), 2),
                (new DoNothing(40, 80), 2),
            })),
            GetFullLookBehavior(),
            (99, UpdateActivityFromSchedule.Create()),
        };

    public static IReadOnlyList<(int Priority, BehaviorControl Behavior)> GetIdlePackage(float speedModifier)
        => new (int, BehaviorControl)[]
        {
            (2, new RunOne(new (BehaviorControl, int)[]
            {
                (RandomStroll.Stroll(speedModifier), 1),
                (SetWalkTargetFromLookTarget.Create(speedModifier, 2), 1),
                (new DoNothing(30, 60), 1),
            })),
            GetFullLookBehavior(),
            (99, UpdateActivityFromSchedule.Create()),
        };

    public static IReadOnlyList<(int Priority, BehaviorControl Behavior)> GetPanicPackage(float speedModifier)
        => new (int, BehaviorControl)[]
        {
            (1, new AnimalPanic<Villager>(speedModifier * 1.5f)),
            GetMinimalLookBehavior(),
        };

    private static (int Priority, BehaviorControl Behavior) GetMinimalLookBehavior()
        => (5, new RunOne(new (BehaviorControl, int)[]
        {
            (SetEntityLookTarget.Create(EntityTypes.VILLAGER, 8f), 2),
            (SetEntityLookTarget.Create(EntityTypes.PLAYER, 8f), 2),
            (new DoNothing(30, 60), 8),
        }));

    private static (int Priority, BehaviorControl Behavior) GetFullLookBehavior()
        => (5, new RunOne(new (BehaviorControl, int)[]
        {
            (SetEntityLookTarget.Create(EntityTypes.VILLAGER, 8f), 2),
            (SetEntityLookTarget.Create(EntityTypes.PLAYER, 8f), 2),
            (new DoNothing(30, 60), 2),
        }));
}
