using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Npc.Villager;

//VillagerDataHolder an entity carrying VillagerData, maps to vanilla net.minecraft.world.entity.npc.villager.VillagerDataHolder
public interface VillagerDataHolder
{
    VillagerData GetVillagerData();

    void SetVillagerData(VillagerData data);

    bool GetVillagerDataFinalized();

    void SetVillagerDataFinalized(bool finalized);

    void FinalizeVillagerType(ServerLevel level, BlockPos pos)
    {
        if (GetVillagerDataFinalized()) return;
        var key = level.GetBiome(pos) is { } biome ? VillagerType.ByBiome(biome)
            : VillagerType.PLAINS;
        var holder = BuiltInRegistries.VILLAGER_TYPE.Get(key)
                     ?? BuiltInRegistries.VILLAGER_TYPE.GetOrCreateHolder(key.Identifier);
        SetVillagerData(GetVillagerData().WithType(holder));
        SetVillagerDataFinalized(true);
    }
}
