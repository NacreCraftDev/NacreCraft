using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Level;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster;

//Zoglin a hostile zombified hoglin that charges its enemies, maps to vanilla net.minecraft.world.entity.monster.Zoglin
//Baby growth and hoglin conversion are not wired yet
public class Zoglin : Monster
{
    private int _attackCooldown;

    public Zoglin(EntityType<object> type) : base(type)
    {
    }

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(0, new FloatGoal(this));
        GoalSelector.AddGoal(2, new MeleeAttackGoal(this, 1.0, false));
        GoalSelector.AddGoal(5, new WaterAvoidingRandomStrollGoal(this, 1.0));
        GoalSelector.AddGoal(6, new LookAtPlayerGoal(this, typeof(Player), 8.0f));
        GoalSelector.AddGoal(6, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new HurtByTargetGoal(this));
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(Player), true));
    }

    public override void Tick()
    {
        base.Tick();
        if (_attackCooldown > 0) _attackCooldown--;
    }

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level) return;
        var target = GetTarget() ?? MonsterSupport.FindNearestPlayer(this, level, 16.0);
        if (target is not null && !ReferenceEquals(target, GetTarget())) SetTarget(target);
        target = GetTarget();
        if (target is null || !target.IsAlive()) return;
        LookControl.SetLookAt(target);
        if (Pos.DistanceToSqr(target.Pos) < 4.0 && _attackCooldown <= 0)
        {
            _attackCooldown = 20;
            DoHurtTarget(level, target);
        }
    }

    public override SoundEvent? GetAmbientSound() => SoundEvents.ZoglinAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.ZoglinHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.ZoglinDeath;

    public override SoundEvent? GetStepSound() => SoundEvents.ZoglinStep;
}
