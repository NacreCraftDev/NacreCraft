using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Npc.Villager;
using NacreCraft.Game.World.Entity.Raid;
using NacreCraft.Game.World.Level;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster.Illager;

//AbstractIllager shared illager raider base class, maps to vanilla net.minecraft.world.entity.monster.illager.AbstractIllager
//Door opening and cross-illager team checks are not wired yet
public abstract class AbstractIllager : Raider
{
    public enum IllagerArmPose
    {
        Crossed,
        Attacking,
        Spellcasting,
        BowAndArrow,
        CrossbowHold,
        CrossbowCharge,
        Celebrating,
        Neutral,
    }

    protected AbstractIllager(EntityType<object> type) : base(type)
    {
    }

    public virtual IllagerArmPose GetArmPose() => IllagerArmPose.Crossed;

    public override bool CanAttack(LivingEntity? target)
    {
        if (target is AbstractVillager && target.IsBaby) return false;
        return base.CanAttack(target);
    }

    protected class RaiderOpenDoorGoal : Goal
    {
        private readonly AbstractIllager _mob;
        private BlockPos? _doorPos;

        public RaiderOpenDoorGoal(AbstractIllager mob)
        {
            _mob = mob;
        }

        public override bool CanUse()
        {
            if (!_mob.HasActiveRaid() || _mob.Level is not ServerLevel level) return false;
            _doorPos = FindClosedDoor(level);
            return _doorPos is not null;
        }

        private BlockPos? FindClosedDoor(ServerLevel level)
        {
            var origin = _mob.BlockPosition();
            foreach (var direction in new[] { Direction.North, Direction.South, Direction.East, Direction.West })
            {
                var pos = origin.Offset(direction);
                foreach (var candidate in new[] { pos, pos.Offset(0, 1, 0) })
                {
                    var state = level.GetBlockState(candidate);
                    if (state is { } value && IsDoor(value) && !value.GetValue(BlockStateProperties.Open))
                        return candidate;
                }
            }
            return null;
        }

        private static bool IsDoor(BlockState state)
            => state.Owner.Id.Path.EndsWith("_door", StringComparison.Ordinal);

        public override void Start()
        {
            if (_doorPos is not { } pos || _mob.Level is not ServerLevel level) return;
            if (level.GetBlockState(pos) is not { } state || !IsDoor(state)) return;
            level.SetBlock(pos, state.Cycle(BlockStateProperties.Open), 3);
        }

        public override void Stop()
        {
            if (_doorPos is not { } pos || _mob.Level is not ServerLevel level) return;
            if (level.GetBlockState(pos) is not { } state || !IsDoor(state)
                || !state.GetValue(BlockStateProperties.Open)) return;
            level.SetBlock(pos, state.Cycle(BlockStateProperties.Open), 3);
            _doorPos = null;
        }
    }
}
