using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Entity.Npc.Villager;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster.Illager;

//Illusioner bow-armed spellcasting illager that turns invisible and blinds targets, maps to vanilla net.minecraft.world.entity.monster.illager.Illusioner
//Client-side mirror illusion offsets and AvoidEntity AI are not wired yet; mirror and blindness spell goals follow the vanilla shape
public class Illusioner : SpellcasterIllager, RangedAttackMob
{
    public Illusioner(EntityType<object> type) : base(type)
    {
        EquipBow();
    }

    protected override void RegisterGoals()
    {
        base.RegisterGoals();
        GoalSelector.AddGoal(0, new FloatGoal(this));
        GoalSelector.AddGoal(1, new SpellcasterCastingSpellGoal(this));
        GoalSelector.AddGoal(4, new IllusionerMirrorSpellGoal(this));
        GoalSelector.AddGoal(5, new IllusionerBlindnessSpellGoal(this));
        GoalSelector.AddGoal(6, new RangedBowAttackGoal(this, 0.5, 20, 15.0f));
        GoalSelector.AddGoal(8, new RandomStrollGoal(this, 0.6));
        GoalSelector.AddGoal(9, new LookAtPlayerGoal(this, typeof(Player), 3.0f, 1.0f));
        GoalSelector.AddGoal(10, new LookAtPlayerGoal(this, typeof(Mob), 8.0f));
        GoalSelector.AddGoal(11, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new HurtByTargetGoal(this));
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(Player), true));
        TargetSelector.AddGoal(3, new NearestAttackableTargetGoal(this, typeof(Villager), true));
    }

    public void PerformRangedAttack(LivingEntity target, float power)
    {
        if (Level is not ServerLevel level) return;
        var arrow = new Arrow(EntityTypes.ARROW)
        {
            Level = level,
            Pos = Pos.Add(0.0, EyeHeight, 0.0),
        };
        arrow.SetOwner(this);
        var xd = target.Pos.X - Pos.X;
        var yd = target.Pos.Y + target.Height * 0.3333333333333333 - arrow.Pos.Y;
        var zd = target.Pos.Z - Pos.Z;
        var horizontal = Math.Sqrt(xd * xd + zd * zd);
        var difficulty = Difficulty.ByName(level.DifficultyName) ?? Difficulty.Normal;
        arrow.Shoot(xd, yd + horizontal * 0.2, zd, 1.6f, Math.Max(0f, 14f - difficulty.Id * 4f));
        level.AddEntity(arrow);
        PlaySound(SoundEvents.SkeletonShoot, 1f, 1f);
    }

    public override IllagerArmPose GetArmPose()
    {
        if (IsCastingSpell()) return IllagerArmPose.Spellcasting;
        if (IsAggressive()) return IllagerArmPose.BowAndArrow;
        return IllagerArmPose.Crossed;
    }

    public override void ApplyRaidBuffs(ServerLevel level, int wave, bool isCaptain)
    {
    }

    public override SoundEvent GetCelebrateSound() => SoundEvents.IllusionerAmbient;

    public override SoundEvent? GetAmbientSound() => SoundEvents.IllusionerAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.IllusionerHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.IllusionerDeath;

    protected override SoundEvent GetCastingSoundEvent() => SoundEvents.IllusionerCastSpell;

    private void EquipBow()
    {
        var bow = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("bow"));
        if (bow is not null)
            SetItemSlot(EquipmentSlot.MAINHAND, new ItemStack(bow.BuiltInRegistryHolder, 1, DataComponentPatch.Empty));
    }

    private sealed class IllusionerMirrorSpellGoal : SpellcasterUseSpellGoal
    {
        public IllusionerMirrorSpellGoal(Illusioner illusioner) : base(illusioner) { }

        public override bool CanUse() => base.CanUse() && !Caster.HasEffect(MobEffects.INVISIBILITY);

        protected override int GetCastingTime() => 20;

        protected override int GetCastingInterval() => 340;

        protected override SoundEvent? GetSpellPrepareSound() => SoundEvents.IllusionerPrepareMirror;

        protected override IllagerSpell GetSpell() => IllagerSpell.Disappear;

        protected override void PerformSpellCasting()
            => Caster.AddEffect(new MobEffectInstance(MobEffects.INVISIBILITY, 1200, 0, false, true));
    }

    private sealed class IllusionerBlindnessSpellGoal : SpellcasterUseSpellGoal
    {
        public IllusionerBlindnessSpellGoal(Illusioner illusioner) : base(illusioner) { }

        public override bool CanUse()
        {
            if (!base.CanUse() || Caster.Level is not ServerLevel level) return false;
            var difficulty = Difficulty.ByName(level.DifficultyName) ?? Difficulty.Normal;
            return ReferenceEquals(difficulty, Difficulty.Hard);
        }

        protected override int GetCastingTime() => 20;

        protected override int GetCastingInterval() => 180;

        protected override SoundEvent? GetSpellPrepareSound() => SoundEvents.IllusionerPrepareBlindness;

        protected override IllagerSpell GetSpell() => IllagerSpell.Blindness;

        protected override void PerformSpellCasting()
        {
            if (Caster.GetTarget() is { } target)
                target.AddEffect(new MobEffectInstance(MobEffects.BLINDNESS, 100, 0, false, true));
        }
    }
}
