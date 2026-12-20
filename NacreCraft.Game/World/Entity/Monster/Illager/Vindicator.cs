using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Entity.Npc.Villager;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster.Illager;

//Vindicator axe-wielding illager raider, maps to vanilla net.minecraft.world.entity.monster.illager.Vindicator
//Johnny-mode custom name handling, door breaking and raid enchantment providers are simplified
public class Vindicator : AbstractIllager
{
    private bool _isJohnny;

    public Vindicator(EntityType<object> type) : base(type)
    {
        EquipDefaultWeapon();
    }

    public bool IsJohnny => _isJohnny;

    protected override void RegisterGoals()
    {
        base.RegisterGoals();
        GoalSelector.AddGoal(0, new FloatGoal(this));
        GoalSelector.AddGoal(2, new VindicatorBreakDoorGoal(this));
        GoalSelector.AddGoal(3, new RaiderOpenDoorGoal(this));
        GoalSelector.AddGoal(4, new HoldGroundAttackGoal(this, 10.0f));
        GoalSelector.AddGoal(5, new MeleeAttackGoal(this, 1.0, false));
        GoalSelector.AddGoal(8, new RandomStrollGoal(this, 0.6));
        GoalSelector.AddGoal(9, new LookAtPlayerGoal(this, typeof(Player), 3.0f, 1.0f));
        GoalSelector.AddGoal(10, new LookAtPlayerGoal(this, typeof(Mob), 8.0f));
        GoalSelector.AddGoal(11, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new HurtByTargetGoal(this));
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(Player), true));
        TargetSelector.AddGoal(3, new NearestAttackableTargetGoal(this, typeof(Villager), true));
    }

    public override IllagerArmPose GetArmPose()
    {
        if (IsAggressive()) return IllagerArmPose.Attacking;
        if (IsCelebrating()) return IllagerArmPose.Celebrating;
        return IllagerArmPose.Crossed;
    }

    public override void ApplyRaidBuffs(ServerLevel level, int wave, bool isCaptain) => EquipDefaultWeapon();

    public override SoundEvent GetCelebrateSound() => SoundEvents.VindicatorCelebrate;

    public override SoundEvent? GetAmbientSound() => SoundEvents.VindicatorAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.VindicatorHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.VindicatorDeath;

    private void EquipDefaultWeapon()
    {
        var axe = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("iron_axe"));
        if (axe is not null)
            SetItemSlot(EquipmentSlot.MAINHAND, new ItemStack(axe.BuiltInRegistryHolder, 1, DataComponentPatch.Empty));
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        if (_isJohnny) tag.PutBoolean("Johnny", true);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        _isJohnny = tag.GetBooleanOr("Johnny", false);
    }

    private sealed class VindicatorBreakDoorGoal : BreakDoorGoal
    {
        public VindicatorBreakDoorGoal(Vindicator mob) : base(mob)
        {
            SetFlags(Flag.Move);
        }

        public override bool CanUse()
            => Mob is Vindicator vindicator && vindicator.HasActiveRaid()
               && vindicator.GetRandom().NextInt(ReducedTickDelay(10)) == 0 && base.CanUse();

        public override bool CanContinueToUse()
            => Mob is Vindicator vindicator && vindicator.HasActiveRaid() && base.CanContinueToUse();
    }
}
