using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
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

//Pillager crossbow-armed illager raider and patrol member, maps to vanilla net.minecraft.world.entity.monster.illager.Pillager
//Crossbow charge state, inventory pickup and multishot/firework ammo are simplified to arrow shots
public class Pillager : AbstractIllager, CrossbowAttackMob
{
    private static readonly EntityDataAccessor<bool> DataChargingCrossbow = new(17, EntityDataSerializers.BooleanId);

    private int _crossbowCooldown;

    public Pillager(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataChargingCrossbow, false);
        EquipDefaultWeapon();
    }

    protected override void RegisterGoals()
    {
        base.RegisterGoals();
        GoalSelector.AddGoal(0, new FloatGoal(this));
        GoalSelector.AddGoal(2, new HoldGroundAttackGoal(this, 10.0f));
        GoalSelector.AddGoal(3, new RangedCrossbowAttackGoal(this, 1.0, 8.0f));
        GoalSelector.AddGoal(8, new RandomStrollGoal(this, 0.6));
        GoalSelector.AddGoal(9, new LookAtPlayerGoal(this, typeof(Player), 15.0f, 1.0f));
        GoalSelector.AddGoal(10, new LookAtPlayerGoal(this, typeof(Mob), 15.0f));
        GoalSelector.AddGoal(11, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new HurtByTargetGoal(this));
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(Player), true));
        TargetSelector.AddGoal(3, new NearestAttackableTargetGoal(this, typeof(Villager), false));
    }

    public bool IsChargingCrossbow() => SyncedData.Get(DataChargingCrossbow);

    public void SetChargingCrossbow(bool charging) => SyncedData.Set(DataChargingCrossbow, charging);

    public void OnCrossbowAttackPerformed()
    {
        SetChargingCrossbow(false);
        _crossbowCooldown = 20;
    }

    public override IllagerArmPose GetArmPose()
    {
        if (IsChargingCrossbow()) return IllagerArmPose.CrossbowCharge;
        if (IsAggressive()) return IllagerArmPose.Attacking;
        if (IsCelebrating()) return IllagerArmPose.Celebrating;
        return IllagerArmPose.Neutral;
    }

    public override void ApplyRaidBuffs(ServerLevel level, int wave, bool isCaptain) => EquipDefaultWeapon();

    public void PerformRangedAttack(LivingEntity target, float power)
    {
        if (Level is not ServerLevel level) return;
        SetChargingCrossbow(true);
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
        arrow.Shoot(xd, yd + horizontal * 0.2, zd, 1.6f, 14.0f);
        level.AddEntity(arrow);
        OnCrossbowAttackPerformed();
    }

    public override void Tick()
    {
        base.Tick();
        if (_crossbowCooldown > 0) _crossbowCooldown--;
    }

    public override SoundEvent GetCelebrateSound() => SoundEvents.PillagerCelebrate;

    public override SoundEvent? GetAmbientSound() => SoundEvents.PillagerAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.PillagerHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.PillagerDeath;

    private void EquipDefaultWeapon()
    {
        var crossbow = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("crossbow"));
        if (crossbow is not null)
            SetItemSlot(EquipmentSlot.MAINHAND,
                new ItemStack(crossbow.BuiltInRegistryHolder, 1, DataComponentPatch.Empty));
    }
}
