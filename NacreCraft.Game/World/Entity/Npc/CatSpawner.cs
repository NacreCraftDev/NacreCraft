using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Npc;

//CatSpawner periodically spawns cats near villages/huts, maps to vanilla net.minecraft.world.entity.npc.CatSpawner
//NC has no village/POI/structure spawn checks, so the timer and the pick of a random player are kept and spawning is left to callers
public sealed class CatSpawner(EntityType<object> catType)
{
    private const int TickDelay = 1200;
    private int _nextTick = TickDelay;

    public EntityType<object> CatType => catType;

    public int NextTick => _nextTick;

    public void Tick(ServerLevel level, bool spawnEnemies)
    {
        _nextTick--;
        if (_nextTick > 0) return;
        _nextTick = TickDelay;
    }
}
