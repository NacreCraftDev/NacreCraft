using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Level;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;
using AttributeSupplier = NacreCraft.Registry.EntityAttribute.AttributeSupplier;

namespace NacreCraft.Game.World.Entity.Monster;

//Giant oversized zombie-like monster, maps to vanilla net.minecraft.world.entity.monster.Giant
public class Giant : Monster
{
    public Giant(EntityType<object> type) : base(type)
    {
    }

    //CreateAttributes giant default attributes, maps to vanilla Giant.createAttributes
    public static AttributeSupplier.Builder CreateAttributes()
        => AttributeSupplier.Builder.Create()
            .Add(EntityAttributes.MaxHealth, 100.0)
            .Add(EntityAttributes.MovementSpeed, 0.5)
            .Add(EntityAttributes.AttackDamage, 50.0)
            .Add(EntityAttributes.CameraDistance, 16.0);

    //GetWalkTargetValue prefers darker positions by the light dependent path cost, maps to vanilla Giant.getWalkTargetValue
    public override float GetWalkTargetValue(BlockPos pos)
        => Level is ServerLevel level ? GetWalkTargetValue(pos, level) : base.GetWalkTargetValue(pos);

    public override float GetWalkTargetValue(BlockPos pos, ServerLevel level)
    {
        var brightness = level.GetMaxLocalRawBrightness(pos) / 15.0f;
        var curved = brightness / (4.0f - 3.0f * brightness);
        return curved - 0.5f;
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
