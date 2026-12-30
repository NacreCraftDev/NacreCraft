using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster.Spider;

//Spider a hostile melee mob that leaps at players, maps to vanilla net.minecraft.world.entity.monster.spider.Spider
//Wall climbing navigation, light-level target checks and the armadillo/golem goals are degraded; they are listed in the batch notes
public class Spider : Monster
{
    private static readonly EntityDataAccessor<byte> DataFlagsId = new(16, EntityDataSerializers.Byte);

    public Spider(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataFlagsId, (byte)0);
    }

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(1, new FloatGoal(this));
        GoalSelector.AddGoal(3, new LeapAtTargetGoal(this, 0.4f));
        GoalSelector.AddGoal(4, new SpiderAttackGoal(this));
        GoalSelector.AddGoal(5, new WaterAvoidingRandomStrollGoal(this, 0.8));
        GoalSelector.AddGoal(6, new LookAtPlayerGoal(this, typeof(Player), 8.0f));
        GoalSelector.AddGoal(6, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new HurtByTargetGoal(this));
        TargetSelector.AddGoal(2, new SpiderTargetGoal(this, typeof(Player)));
    }

    public override void Tick()
    {
        base.Tick();
        if (Level is ServerLevel) SetClimbing(HorizontalCollision);
    }

    public bool IsClimbing() => (SyncedData.Get(DataFlagsId) & 1) != 0;

    public void SetClimbing(bool climbing)
    {
        var flags = SyncedData.Get(DataFlagsId);
        SyncedData.Set(DataFlagsId, climbing ? (byte)(flags | 1) : (byte)(flags & ~1));
    }

    public EntityDimensions GetDefaultDimensions(Pose pose)
        => EntityDimensions.Scalable((float)Width, (float)Height);

    public override SoundEvent? GetAmbientSound() => SoundEvents.SpiderAmbient;

    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => SoundEvents.SpiderHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.SpiderDeath;

    public override SoundEvent? GetStepSound() => SoundEvents.SpiderStep;

    public override bool CanBeAffected(MobEffectInstance effect)
        => !ReferenceEquals(effect.Effect.Value, MobEffects.POISON.Value) && base.CanBeAffected(effect);

    //SpiderAttackGoal stops attacking while carrying a passenger, maps to vanilla SpiderAttackGoal
    private sealed class SpiderAttackGoal : MeleeAttackGoal
    {
        public SpiderAttackGoal(Spider spider) : base(spider, 1.0, true)
        {
        }

        public override bool CanUse() => !Mob.IsVehicle && base.CanUse();
    }

    //SpiderTargetGoal only picks targets in darkness in vanilla; the light-level check is not wired, so it uses the base search
    private sealed class SpiderTargetGoal : NearestAttackableTargetGoal
    {
        public SpiderTargetGoal(Spider spider, Type targetType) : base(spider, targetType, true)
        {
        }
    }
}
