using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Entity.Animal.Sheep;
using NacreCraft.Game.World.Entity.Npc.Villager;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Entity.Monster.Illager;

//Evoker illager spellcaster that calls fang rings and summons vexes, maps to vanilla net.minecraft.world.entity.monster.illager.Evoker
//Wololo sheep conversion and AvoidEntity AI are not wired yet; the summon/attack spell goals follow the vanilla shape
public class Evoker : SpellcasterIllager
{
    public Evoker(EntityType<object> type) : base(type)
    {
    }

    protected override void RegisterGoals()
    {
        base.RegisterGoals();
        GoalSelector.AddGoal(0, new FloatGoal(this));
        GoalSelector.AddGoal(1, new SpellcasterCastingSpellGoal(this));
        GoalSelector.AddGoal(4, new EvokerSummonSpellGoal(this));
        GoalSelector.AddGoal(5, new EvokerAttackSpellGoal(this));
        GoalSelector.AddGoal(6, new EvokerWololoSpellGoal(this));
        GoalSelector.AddGoal(8, new RandomStrollGoal(this, 0.6));
        GoalSelector.AddGoal(9, new LookAtPlayerGoal(this, typeof(Player), 3.0f, 1.0f));
        GoalSelector.AddGoal(10, new LookAtPlayerGoal(this, typeof(Mob), 8.0f));
        GoalSelector.AddGoal(11, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new HurtByTargetGoal(this));
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(Player), true));
        TargetSelector.AddGoal(3, new NearestAttackableTargetGoal(this, typeof(Villager), true));
    }

    internal void CastFangs(ServerLevel level)
    {
        var target = GetTarget();
        if (target is null) return;
        var angleTowardsTarget = MathF.Atan2((float)(target.Pos.Z - Pos.Z), (float)(target.Pos.X - Pos.X));
        if (Pos.DistanceToSqr(target.Pos) < 9.0)
        {
            for (var i = 0; i < 5; i++)
            {
                var angle = angleTowardsTarget + i * MathF.PI * 0.4f;
                CreateFang(level, Pos.X + MathF.Cos(angle) * 1.5, Pos.Z + MathF.Sin(angle) * 1.5, angle, 0);
            }
            for (var i = 0; i < 8; i++)
            {
                var angle = angleTowardsTarget + i * MathF.PI * 0.25f + 1.2566371f;
                CreateFang(level, Pos.X + MathF.Cos(angle) * 2.5, Pos.Z + MathF.Sin(angle) * 2.5, angle, 3);
            }
            return;
        }
        for (var i = 0; i < 16; i++)
        {
            var reach = 1.25 * (i + 1);
            CreateFang(level, Pos.X + MathF.Cos(angleTowardsTarget) * reach,
                Pos.Z + MathF.Sin(angleTowardsTarget) * reach, angleTowardsTarget, i);
        }
    }

    private void CreateFang(ServerLevel level, double x, double z, float angle, int delayTicks)
    {
        var bx = Mth.Floor(x);
        var bz = Mth.Floor(z);
        var y = level.GetHeight(Heightmap.Types.WorldSurface, bx, bz);
        var fang = new EvokerFangs(EntityTypes.EVOKER_FANGS, x, y, z, angle, delayTicks, this) { Level = level };
        level.AddEntity(fang);
    }

    internal void SummonVexes(ServerLevel level)
    {
        for (var i = 0; i < 3; i++)
        {
            var pos = BlockPosition().Offset(-2 + GetRandom().NextInt(5), 1, -2 + GetRandom().NextInt(5));
            if (EntityTypes.VEX.Create(level) is not Vex vex) continue;
            vex.SetPos(pos.X + 0.5, pos.Y, pos.Z + 0.5);
            vex.SetOwner(this);
            vex.SetBoundOrigin(pos);
            vex.SetLimitedLife(20 * (30 + GetRandom().NextInt(90)));
            level.AddEntity(vex);
        }
    }

    public override void ApplyRaidBuffs(ServerLevel level, int wave, bool isCaptain)
    {
    }

    public override SoundEvent GetCelebrateSound() => SoundEvents.EvokerCelebrate;

    public override SoundEvent? GetAmbientSound() => SoundEvents.EvokerAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.EvokerHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.EvokerDeath;

    protected override SoundEvent GetCastingSoundEvent() => SoundEvents.EvokerCastSpell;

    private sealed class EvokerAttackSpellGoal : SpellcasterUseSpellGoal
    {
        private readonly Evoker _evoker;

        public EvokerAttackSpellGoal(Evoker evoker) : base(evoker) => _evoker = evoker;

        protected override int GetCastingTime() => 40;

        protected override int GetCastingInterval() => 100;

        protected override SoundEvent? GetSpellPrepareSound() => SoundEvents.EvokerPrepareAttack;

        protected override IllagerSpell GetSpell() => IllagerSpell.Fangs;

        protected override void PerformSpellCasting()
        {
            if (Caster.Level is ServerLevel level) _evoker.CastFangs(level);
        }
    }

    private sealed class EvokerSummonSpellGoal : SpellcasterUseSpellGoal
    {
        private readonly Evoker _evoker;

        public EvokerSummonSpellGoal(Evoker evoker) : base(evoker) => _evoker = evoker;

        public override bool CanUse()
        {
            if (!base.CanUse() || Caster.Level is not ServerLevel level) return false;
            var vexCount = level.GetEntitiesOfClass<Vex>(_evoker.BoundingBox.Inflate(16.0, 16.0, 16.0)).Count;
            return _evoker.GetRandom().NextInt(8) + 1 > vexCount;
        }

        protected override int GetCastingTime() => 100;

        protected override int GetCastingInterval() => 340;

        protected override SoundEvent? GetSpellPrepareSound() => SoundEvents.EvokerPrepareSummon;

        protected override IllagerSpell GetSpell() => IllagerSpell.SummonVex;

        protected override void PerformSpellCasting()
        {
            if (Caster.Level is ServerLevel level) _evoker.SummonVexes(level);
        }
    }

    private sealed class EvokerWololoSpellGoal : SpellcasterUseSpellGoal
    {
        private readonly Evoker _evoker;
        private Sheep? _wololoTarget;

        public EvokerWololoSpellGoal(Evoker evoker) : base(evoker) => _evoker = evoker;

        public override bool CanUse()
        {
            if (_evoker.GetTarget() is not null || _evoker.IsCastingSpell() || _evoker.TickCount < NextAttackTickCount)
                return false;
            if (_evoker.Level is not ServerLevel level) return false;
            if (level.GameRules is { } rules && !rules.GetBool(GameRules.MobGriefing)) return false;
            var sheep = level.GetEntitiesOfClass<Sheep>(_evoker.BoundingBox.Inflate(16.0, 4.0, 16.0),
                candidate => candidate.GetColor() == DyeColor.Blue);
            if (sheep.Count == 0) return false;
            _wololoTarget = sheep[_evoker.GetRandom().NextInt(sheep.Count)];
            return true;
        }

        public override bool CanContinueToUse()
            => _wololoTarget is { } target && target.IsAlive() && AttackWarmupDelay > 0;

        public override void Stop()
        {
            _wololoTarget = null;
            base.Stop();
        }

        protected override int GetCastWarmupTime() => 40;

        protected override int GetCastingTime() => 60;

        protected override int GetCastingInterval() => 140;

        protected override SoundEvent? GetSpellPrepareSound() => SoundEvents.EvokerPrepareWololo;

        protected override IllagerSpell GetSpell() => IllagerSpell.Wololo;

        protected override void PerformSpellCasting()
        {
            if (_wololoTarget is { } target && target.IsAlive()) target.SetColor(DyeColor.Red);
        }
    }
}
