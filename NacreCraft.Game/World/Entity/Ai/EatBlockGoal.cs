using NacreCraft.Game.World.Level.Block;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai;

//EatBlockGoal makes a mob eat grass and convert grass blocks to dirt, maps to vanilla net.minecraft.world.entity.ai.goal.EatBlockGoal
//The game rule check is skipped because the mob-griefing rule is not wired into the level yet
public class EatBlockGoal : Goal
{
    private const int EatAnimationTicks = 40;
    private readonly Mob _mob;
    private int _eatAnimationTick;

    public EatBlockGoal(Mob mob)
    {
        _mob = mob;
        SetFlags(Flag.Move | Flag.Look | Flag.Jump);
    }

    public override bool CanUse()
    {
        if (_mob.GetRandom().NextInt(AdjustedTickDelay(_mob is AgeableMob { IsBaby: true } ? 50 : 1000)) != 0) return false;
        if (_mob.Level is not ServerLevel level) return false;
        var pos = _mob.BlockPosition();
        return IsEdible(level.GetBlockState(pos)) || level.GetBlockState(pos.Offset(0, -1, 0)) is { } below
            && below.Is(Blocks.GRASS_BLOCK);
    }

    private static bool IsEdible(BlockState? state)
        => state is { } value && (value.Is(BlockTags.EdibleForSheep) || value.Is(Blocks.SHORT_GRASS));

    public override void Start()
    {
        _eatAnimationTick = AdjustedTickDelay(EatAnimationTicks);
        _mob.GetNavigation().Stop();
    }

    public override void Stop() => _eatAnimationTick = 0;

    public override bool CanContinueToUse() => _eatAnimationTick > 0;

    public int GetEatAnimationTick() => _eatAnimationTick;

    public override void Tick()
    {
        _eatAnimationTick = Math.Max(0, _eatAnimationTick - 1);
        if (_eatAnimationTick != AdjustedTickDelay(4)) return;
        if (_mob.Level is not ServerLevel level) return;
        var pos = _mob.BlockPosition();
        if (IsEdible(level.GetBlockState(pos)))
        {
            level.SetBlock(pos, Blocks.AIR.DefaultBlockState, 2);
            _mob.Ate();
            return;
        }
        var below = pos.Offset(0, -1, 0);
        if (level.GetBlockState(below) is { } belowState && belowState.Is(Blocks.GRASS_BLOCK))
        {
            level.SetBlock(below, Blocks.DIRT.DefaultBlockState, 2);
            _mob.Ate();
        }
    }
}

