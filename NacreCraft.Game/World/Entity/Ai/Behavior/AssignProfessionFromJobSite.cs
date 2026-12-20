using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Registry;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;
using Villager = NacreCraft.Game.World.Entity.Npc.Villager.Villager;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//AssignProfessionFromJobSite gives an unemployed villager a random acquirable profession
//Maps to vanilla net.minecraft.world.entity.ai.behavior.AssignProfessionFromJobSite
public static class AssignProfessionFromJobSite
{
    public static BehaviorControl Create() => new AssignProfessionTrigger();

    private sealed class AssignProfessionTrigger : OneShot
    {
        public override bool Trigger(ServerLevel level, LivingEntity body, long timestamp)
        {
            if (body is not Villager villager) return false;
            var data = villager.GetVillagerData();
            if (!data.Profession.Is(VillagerProfession.NONE)) return false;
            var jobSite = villager.GetBrain().GetMemory(MemoryModuleType.JobSite);
            if (!jobSite.IsPresent) return false;
            var manager = level.PoiManagerOrNull;
            if (manager is null) return false;
            var poiType = manager.GetType(jobSite.Get().Pos);
            if (poiType is null) return false;
            var poiHolder = BuiltInRegistries.POINT_OF_INTEREST_TYPE.WrapAsHolder(poiType);

            var candidates = new List<Holder<VillagerProfession>>();
            foreach (var (key, profession) in BuiltInRegistries.VILLAGER_PROFESSION.EntrySet)
            {
                if (key == VillagerProfession.NONE || key == VillagerProfession.NITWIT) continue;
                var holder = BuiltInRegistries.VILLAGER_PROFESSION.WrapAsHolder(profession);
                if (profession.AcquirableJobSite(poiHolder)) candidates.Add(holder);
            }
            if (candidates.Count == 0) return false;
            var chosen = candidates[villager.GetRandom().NextInt(candidates.Count)];
            villager.SetVillagerData(data.WithProfession(chosen));
            return true;
        }
    }
}
