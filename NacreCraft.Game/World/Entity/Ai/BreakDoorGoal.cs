using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai;

//BreakDoorGoal lets a zombie break a closed door on its path, maps to vanilla net.minecraft.world.entity.ai.goal.BreakDoorGoal
//Vanilla uses door block-entity progress and difficulty predicates; NC tracks a simple 240 tick timer and checks the door tag
public class BreakDoorGoal : Goal
{
    private const int BreakTime = 240;
    private readonly Mob _mob;
    private BlockPos? _doorPos;
    private int _remaining;

    protected Mob Mob => _mob;

    public BreakDoorGoal(Mob mob)
    {
        _mob = mob;
        SetFlags(Flag.Move);
    }

    public override bool CanUse()
    {
        if (_mob.Level is not ServerLevel level) return false;
        if (_mob.GetTarget() is null || !_mob.GetNavigation().IsInProgress()) return false;
        _doorPos = FindDoor(level);
        if (_doorPos is null) return false;
        _remaining = BreakTime;
        return true;
    }

    private BlockPos? FindDoor(ServerLevel level)
    {
        var origin = _mob.BlockPosition();
        foreach (var direction in Direction.Values)
        {
            if (direction.AxisValue == Direction.Axis.Y) continue;
            var pos = origin.Offset(direction);
            if (!IsDoor(level.GetBlockState(pos)) && !IsDoor(level.GetBlockState(pos.Offset(0, 1, 0))))
                continue;
            return pos;
        }
        return null;
    }

    private static bool IsDoor(BlockState? state)
        => state is { } value
           && (value.Is(BlockTags.Doors) || value.Owner.Id.Path.EndsWith("_door", StringComparison.Ordinal));

    public override bool CanContinueToUse()
        => _doorPos is not null && _remaining > 0 && _mob.Level is ServerLevel level && IsDoor(level.GetBlockState(_doorPos.Value));

    public override void Tick()
    {
        if (_doorPos is null || _mob.Level is not ServerLevel level) return;
        if (--_remaining > 0) return;
        if (level.GameRules?.GetBool(GameRules.MobGriefing) != false)
            level.SetBlock(_doorPos.Value, Blocks.AIR.DefaultBlockState, 3);
        _doorPos = null;
        _remaining = 0;
    }

    public override void Stop()
    {
        _doorPos = null;
        _remaining = 0;
    }
}
