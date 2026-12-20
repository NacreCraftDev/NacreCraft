using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster;

//Endermite a short-lived small hostile mob, maps to vanilla net.minecraft.world.entity.monster.Endermite
//Powder-snow climbing, particles, sounds and spawn rules are not wired; the lifetime timer is kept
public class Endermite : Monster
{
    private const int MaxLife = 2400;

    private int _life;

    public Endermite(EntityType<object> type) : base(type)
    {
    }

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(1, new FloatGoal(this));
        GoalSelector.AddGoal(2, new MeleeAttackGoal(this, 1.0, false));
        GoalSelector.AddGoal(3, new WaterAvoidingRandomStrollGoal(this, 1.0));
        GoalSelector.AddGoal(7, new LookAtPlayerGoal(this, typeof(Player), 8.0f));
        GoalSelector.AddGoal(8, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new HurtByTargetGoal(this).SetAlertOthers());
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(Player), true));
    }

    public int GetLife() => _life;

    public override SoundEvent? GetAmbientSound() => SoundEvents.EndermiteAmbient;
    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => SoundEvents.EndermiteHurt;
    public override SoundEvent? GetDeathSound() => SoundEvents.EndermiteDeath;
    public override SoundEvent? GetStepSound() => SoundEvents.EndermiteStep;

    public override void Tick()
    {
        base.Tick();
        if (Level is not ServerLevel || PersistenceRequired) return;
        if (++_life >= MaxLife) Discard();
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("Lifetime", _life);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        _life = tag.GetIntOr("Lifetime", 0);
    }
}
