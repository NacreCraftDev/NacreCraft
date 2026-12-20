using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Entity.Raid;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster;

//Witch a hostile ranged caster that throws splash potions, maps to vanilla net.minecraft.world.entity.monster.Witch
//Potion drinking, raid healing and custom potion attribute modifiers are not wired yet
public class Witch : Raider, RangedAttackMob
{
    private int _attackCooldown;
    private int _attackCounter;

    public Witch(EntityType<object> type) : base(type)
    {
    }

    public override void ApplyRaidBuffs(ServerLevel level, int wave, bool isCaptain)
    {
    }

    public override SoundEvent GetCelebrateSound() => SoundEvents.WitchCelebrate;

    public override bool CanBeLeader() => false;

    protected override void RegisterGoals()
    {
        base.RegisterGoals();
        GoalSelector.AddGoal(0, new FloatGoal(this));
        GoalSelector.AddGoal(1, new RangedBowAttackGoal(this, 1.0, 60, 10.0f));
        GoalSelector.AddGoal(2, new WaterAvoidingRandomStrollGoal(this, 1.0));
        GoalSelector.AddGoal(3, new LookAtPlayerGoal(this, typeof(Player), 8.0f));
        GoalSelector.AddGoal(3, new RandomLookAroundGoal(this));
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
        if (_attackCooldown <= 0 && Pos.DistanceToSqr(target.Pos) < 16.0 * 16.0
            && MonsterSupport.HasLineOfSight(this, target))
        {
            PerformRangedAttack(target, 1.0f);
            _attackCooldown = 60;
        }
    }

    public void PerformRangedAttack(LivingEntity target, float power)
    {
        if (Level is not ServerLevel level) return;
        var splashItem = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("splash_potion"));
        if (splashItem is null) return;
        var potion = _attackCounter++ % 2 == 0 ? Potions.POISON : Potions.SLOWNESS;
        var stack = PotionContents.CreateItemStack(splashItem, potion);
        var potionEntity = new ThrownSplashPotion(EntityTypes.SPLASH_POTION, this, stack)
        {
            Level = level,
            Pos = Pos.Add(0.0, EyeHeight, 0.0),
        };
        var xd = target.Pos.X - Pos.X;
        var yd = target.Pos.Y + target.Height * 0.5 - potionEntity.Pos.Y;
        var zd = target.Pos.Z - Pos.Z;
        var horizontal = Math.Sqrt(xd * xd + zd * zd);
        potionEntity.Shoot(xd, yd + horizontal * 0.2, zd, 0.75f, 8.0f);
        level.AddEntity(potionEntity);
        PlaySound(SoundEvents.WitchThrow, 1f, 1f);
    }

    public override SoundEvent? GetAmbientSound() => SoundEvents.WitchAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.WitchHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.WitchDeath;
}
