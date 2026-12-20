using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster;

//Silverfish a small hostile mob that wakes nearby infested blocks and can hide in stone, maps to vanilla net.minecraft.world.entity.monster.Silverfish
//Friend waking is reduced to a bounded infested-block scan; sounds, particles and spawn rules are not wired
public class Silverfish : Monster
{
    private SilverfishWakeUpFriendsGoal? _friendsGoal;

    public Silverfish(EntityType<object> type) : base(type)
    {
    }

    protected override void RegisterGoals()
    {
        _friendsGoal = new SilverfishWakeUpFriendsGoal(this);
        GoalSelector.AddGoal(1, new FloatGoal(this));
        GoalSelector.AddGoal(3, _friendsGoal);
        GoalSelector.AddGoal(4, new MeleeAttackGoal(this, 1.0, false));
        GoalSelector.AddGoal(5, new SilverfishMergeWithStoneGoal(this));
        TargetSelector.AddGoal(1, new HurtByTargetGoal(this).SetAlertOthers());
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(Player), true));
    }

    public override bool HurtServer(ServerLevel level, DamageSource source, float amount)
    {
        if (source.DirectEntity is not null || source.CausingEntity is not null) _friendsGoal?.NotifyHurt();
        return base.HurtServer(level, source, amount);
    }

    //IsInfestedHost whether the block has an infested counterpart, maps to vanilla InfestedBlock.isCompatibleHostBlock
    public static bool IsInfestedHost(BlockState? state)
        => state is { } value && HostToInfested.ContainsKey(value.Owner.Id.Path);

    //InfestedState the infested block state for a host block, maps to vanilla infestedStateByHost
    public static BlockState InfestedState(BlockState host)
    {
        var path = HostToInfested.TryGetValue(host.Owner.Id.Path, out var infested) ? infested : "infested_stone";
        var block = BuiltInRegistries.BLOCK.GetValue(Identifier.WithDefaultNamespace(path));
        return block?.DefaultBlockState ?? host;
    }

    private static readonly Dictionary<string, string> HostToInfested = new(StringComparer.Ordinal)
    {
        ["stone"] = "infested_stone",
        ["cobblestone"] = "infested_cobblestone",
        ["stone_bricks"] = "infested_stone_bricks",
        ["mossy_stone_bricks"] = "infested_mossy_stone_bricks",
        ["cracked_stone_bricks"] = "infested_cracked_stone_bricks",
        ["chiseled_stone_bricks"] = "infested_chiseled_stone_bricks",
        ["deepslate"] = "infested_deepslate",
    };

    public EntityDimensions GetDefaultDimensions(Pose pose)
        => EntityDimensions.Scalable((float)Width, (float)Height);

    public override SoundEvent? GetAmbientSound() => SoundEvents.SilverfishAmbient;
    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => SoundEvents.SilverfishHurt;
    public override SoundEvent? GetDeathSound() => SoundEvents.SilverfishDeath;
    public override SoundEvent? GetStepSound() => SoundEvents.SilverfishStep;

    //SilverfishWakeUpFriendsGoal wakes infested blocks around the silverfish shortly after it is hurt
    private sealed class SilverfishWakeUpFriendsGoal : Goal
    {
        private readonly Silverfish _silverfish;
        private int _lookForFriends;

        public SilverfishWakeUpFriendsGoal(Silverfish silverfish) => _silverfish = silverfish;

        public void NotifyHurt()
        {
            if (_lookForFriends == 0) _lookForFriends = AdjustedTickDelay(20);
        }

        public override bool CanUse() => _lookForFriends > 0;

        public override void Tick()
        {
            _lookForFriends--;
            if (_silverfish.Level is not ServerLevel level) return;
            var origin = _silverfish.BlockPosition();
            var spawned = 0;
            for (var dx = -10; dx <= 10 && spawned < 8; dx++)
            for (var dy = -10; dy <= 10 && spawned < 8; dy++)
            for (var dz = -10; dz <= 10 && spawned < 8; dz++)
            {
                var pos = origin.Offset(dx, dy, dz);
                var state = level.GetBlockState(pos);
                if (!IsInfestedHost(state)) continue;
                level.SetBlock(pos, Blocks.AIR.DefaultBlockState, 3);
                var friend = (Silverfish?)EntityTypes.SILVERFISH.Create(level);
                if (friend is null) continue;
                friend.SetPos(pos.X + 0.5, pos.Y, pos.Z + 0.5);
                level.AddEntity(friend);
                spawned++;
            }
        }
    }

    //SilverfishMergeWithStoneGoal hides the silverfish in a nearby host block, maps to vanilla SilverfishMergeWithStoneGoal
    private sealed class SilverfishMergeWithStoneGoal : RandomStrollGoal
    {
        private readonly Silverfish _silverfish;
        private Direction _selectedDirection;
        private bool _doMerge;

        public SilverfishMergeWithStoneGoal(Silverfish silverfish) : base(silverfish, 1.0, 10)
        {
            _silverfish = silverfish;
            SetFlags(Flag.Move);
        }

        public override bool CanUse()
        {
            if (Mob.GetTarget() is not null || !Mob.GetNavigation().IsDone()) return false;
            if (Mob.GetRandom().NextInt(ReducedTickDelay(10)) == 0)
            {
                _selectedDirection = Direction.Values[Mob.GetRandom().NextInt(Direction.Values.Length)];
                var pos = Mob.BlockPosition().Offset(_selectedDirection);
                if (IsInfestedHost(Mob.Level is ServerLevel level ? level.GetBlockState(pos) : null))
                {
                    _doMerge = true;
                    return true;
                }
            }
            _doMerge = false;
            return base.CanUse();
        }

        public override bool CanContinueToUse() => !_doMerge && base.CanContinueToUse();

        public override void Start()
        {
            if (!_doMerge)
            {
                base.Start();
                return;
            }
            if (Mob.Level is not ServerLevel serverLevel) return;
            var pos = Mob.BlockPosition().Offset(_selectedDirection);
            if (serverLevel.GetBlockState(pos) is not { IsAir: false } state) return;
            serverLevel.SetBlock(pos, InfestedState(state), 3);
            Mob.Discard();
        }
    }
}
