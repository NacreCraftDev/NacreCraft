using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Entity.Monster;

//Giant oversized zombie-like monster, maps to vanilla net.minecraft.world.entity.monster.Giant
public class Giant : Monster
{
    public Giant(EntityType<object> type) : base(type)
    {
    }

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(1, new FloatGoal(this));
        GoalSelector.AddGoal(2, new MeleeAttackGoal(this, 1.0, false));
        GoalSelector.AddGoal(7, new WaterAvoidingRandomStrollGoal(this, 1.0));
        GoalSelector.AddGoal(8, new LookAtPlayerGoal(this, typeof(Player), 8.0f));
        GoalSelector.AddGoal(8, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new HurtByTargetGoal(this));
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(Player), true));
    }

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.GenericHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.GenericDeath;
}
