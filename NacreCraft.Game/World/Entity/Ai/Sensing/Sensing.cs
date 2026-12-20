using NacreCraft.Game.World.Entity;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//Sensing line-of-sight result cache for one mob tick, maps to vanilla net.minecraft.world.entity.ai.sensing.Sensing
public sealed class Sensing
{
    private readonly Mob _mob;
    private readonly HashSet<int> _seen = new();
    private readonly HashSet<int> _unseen = new();

    public Sensing(Mob mob) => _mob = mob;

    //Tick clears the per-tick cache so each AI step samples line of sight afresh
    public void Tick()
    {
        _seen.Clear();
        _unseen.Clear();
    }

    public bool HasLineOfSight(NacreCraft.Registry.Entity? target)
    {
        if (target is null) return false;
        var targetId = target.EntityId;
        if (_seen.Contains(targetId)) return true;
        if (_unseen.Contains(targetId)) return false;
        var hasLineOfSight = _mob.HasLineOfSight(target);
        if (hasLineOfSight) _seen.Add(targetId);
        else _unseen.Add(targetId);
        return hasLineOfSight;
    }
}
