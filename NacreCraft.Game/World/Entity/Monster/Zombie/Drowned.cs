using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Items;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster.Zombie;

//Drowned an underwater zombie that throws tridents, maps to vanilla net.minecraft.world.entity.monster.zombie.Drowned
//Water navigation, swimming goals and the trident item are not wired; the thrown trident and fluid check are kept
public class Drowned : Zombie, RangedAttackMob
{
    public Drowned(EntityType<object> type) : base(type)
    {
    }

    public override bool IsInWater
        => Level is ServerLevel level && level.GetFluidState(BlockPosition()).IsWater;

    protected override bool ShouldBurnInDay => false;

    protected override bool ConvertsInWater => false;

    public override SoundEvent? GetAmbientSound() => SoundEvents.DrownedAmbient;
    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => SoundEvents.DrownedHurt;
    public override SoundEvent? GetDeathSound() => SoundEvents.DrownedDeath;
    public override SoundEvent? GetStepSound() => SoundEvents.DrownedStep;

    protected override void RegisterGoals()
    {
        base.RegisterGoals();
        GoalSelector.AddGoal(4, new RangedBowAttackGoal(this, 1.0, 40, 10.0f));
    }

    public void PerformRangedAttack(LivingEntity target, float power)
    {
        if (Level is not ServerLevel level) return;
        var trident = new ThrownTrident(EntityTypes.TRIDENT, this, ItemStack.Empty)
        {
            Level = level,
            Pos = Pos.Add(0.0, EyeHeight, 0.0),
        };
        var xd = target.Pos.X - Pos.X;
        var yd = target.Pos.Y + target.Height * 0.3333333333333333 - trident.Pos.Y;
        var zd = target.Pos.Z - Pos.Z;
        var horizontal = Math.Sqrt(xd * xd + zd * zd);
        trident.Shoot(xd, yd + horizontal * 0.2, zd, 1.6f, 14f);
        level.AddEntity(trident);
    }
}
