namespace NacreCraft.Game.World.Entity.Monster;

//CrossbowAttackMob a skeleton-like mob that charges and fires a crossbow, maps to vanilla net.minecraft.world.entity.monster.CrossbowAttackMob
//NC's CrossbowItem has no shooting behavior yet, so the default contract falls back to the mob's ranged attack hook
public interface CrossbowAttackMob : RangedAttackMob
{
    void SetChargingCrossbow(bool isCharging);

    LivingEntity? GetTarget();

    void OnCrossbowAttackPerformed();

    void PerformCrossbowAttack(LivingEntity body, float crossbowPower)
    {
        var target = GetTarget();
        if (target is not null && target.IsAlive()) PerformRangedAttack(target, crossbowPower);
        OnCrossbowAttackPerformed();
    }
}
