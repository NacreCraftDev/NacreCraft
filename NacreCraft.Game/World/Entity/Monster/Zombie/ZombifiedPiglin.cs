using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster.Zombie;

//ZombifiedPiglin a neutral undead piglin, maps to vanilla net.minecraft.world.entity.monster.zombie.ZombifiedPiglin
//Piglin allies, anger alerts and sounds are not wired; persistent anger and player targeting are kept
public class ZombifiedPiglin : Zombie, NeutralMob
{
    private long _persistentAngerEndTime = NeutralMob.NoAngerEndTime;
    private EntityReference<LivingEntity>? _persistentAngerTarget;

    public ZombifiedPiglin(EntityType<object> type) : base(type)
    {
    }

    protected override void RegisterGoals()
    {
        base.RegisterGoals();
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(Player), 10, true, false,
            (target, level) => IsAngryAt(target, level)));
    }

    protected override bool ShouldBurnInDay => false;

    public override SoundEvent? GetAmbientSound() => SoundEvents.ZombifiedPiglinAmbient;
    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => SoundEvents.ZombifiedPiglinHurt;
    public override SoundEvent? GetDeathSound() => SoundEvents.ZombifiedPiglinDeath;

    public override void Tick()
    {
        base.Tick();
        if (Level is ServerLevel level) ((NeutralMob)this).UpdatePersistentAnger(level, true);
    }

    private bool IsAngryAt(LivingEntity target, ServerLevel level)
        => ((NeutralMob)this).IsAngryAt(target, level);

    public void StartPersistentAngerTimer()
        => ((NeutralMob)this).SetTimeToRemainAngry(GetRandom().NextInt(20 * 39 - 20 * 20 + 1) + 20 * 20);

    public long GetPersistentAngerEndTime() => _persistentAngerEndTime;

    public void SetPersistentAngerEndTime(long endTime) => _persistentAngerEndTime = endTime;

    public EntityReference<LivingEntity>? GetPersistentAngerTarget() => _persistentAngerTarget;

    public void SetPersistentAngerTarget(EntityReference<LivingEntity>? persistentAngerTarget)
        => _persistentAngerTarget = persistentAngerTarget;

    ServerLevel NeutralMob.Level => (ServerLevel)Level!;

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutLong("AngerEndTime", _persistentAngerEndTime);
        _persistentAngerTarget?.Store(tag, "AngryAt");
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        _persistentAngerEndTime = tag.GetLongOr("AngerEndTime", NeutralMob.NoAngerEndTime);
        _persistentAngerTarget = EntityReference<LivingEntity>.Read(tag, "AngryAt");
    }
}
