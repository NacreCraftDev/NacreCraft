using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster.Skeleton;

//AbstractSkeleton shared skeleton behavior: arrows and hostile targets, maps to vanilla net.minecraft.world.entity.monster.skeleton.AbstractSkeleton
//Bow charging, equipment population, sun avoidance and freeze conversion are not wired; they are listed in the batch notes
public abstract class AbstractSkeleton : Monster, RangedAttackMob
{
    protected AbstractSkeleton(EntityType<object> type) : base(type)
    {
        EquipMainHand("bow");
    }

    //EquipMainHand puts the named item in the main hand, the item table is name driven in NC
    protected void EquipMainHand(string id)
    {
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace(id));
        if (item is not null)
            SetItemSlot(EquipmentSlot.MAINHAND, new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty));
    }

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(1, new FloatGoal(this));
        GoalSelector.AddGoal(4, new RangedBowAttackGoal(this, 1.0, GetAttackInterval(), 15.0f));
        GoalSelector.AddGoal(5, new WaterAvoidingRandomStrollGoal(this, 1.0));
        GoalSelector.AddGoal(6, new LookAtPlayerGoal(this, typeof(Player), 8.0f));
        GoalSelector.AddGoal(6, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new HurtByTargetGoal(this));
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(Player), true));
    }

    protected virtual int GetAttackInterval() => 40;

    public virtual void PerformRangedAttack(LivingEntity target, float power)
    {
        if (Level is not ServerLevel level) return;
        var arrow = GetArrow();
        arrow.Level = level;
        arrow.Pos = Pos.Add(0.0, EyeHeight, 0.0);
        arrow.SetOwner(this);
        var xd = target.Pos.X - Pos.X;
        var yd = target.Pos.Y + target.Height * 0.3333333333333333 - arrow.Pos.Y;
        var zd = target.Pos.Z - Pos.Z;
        var horizontal = Math.Sqrt(xd * xd + zd * zd);
        arrow.Shoot(xd, yd + horizontal * 0.2, zd, 1.6f, 14f);
        level.AddEntity(arrow);
    }

    protected virtual AbstractArrow GetArrow() => new Arrow(EntityTypes.ARROW);

    public override SoundEvent? GetAmbientSound() => SoundEvents.SkeletonAmbient;

    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => SoundEvents.SkeletonHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.SkeletonDeath;

    public override SoundEvent? GetStepSound() => SoundEvents.SkeletonStep;
}
