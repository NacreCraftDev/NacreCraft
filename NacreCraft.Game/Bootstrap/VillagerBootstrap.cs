using NacreCraft.Registry;

namespace NacreCraft.Game.Bootstrap;

//VillagerBootstrap fills the villager and point-of-interest registries after blocks and items exist
public static class VillagerBootstrap
{
    private static bool _registered;

    public static void RegisterAll()
    {
        if (_registered) return;
        _registered = true;
        PoiTypes.Bootstrap();
        VillagerType.Bootstrap();
        VillagerProfession.Bootstrap();
    }
}
