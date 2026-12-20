namespace NacreCraft.Game.World.Entity.Monster;

//RangedAttackMob a mob that attacks at range, maps to vanilla net.minecraft.world.entity.monster.RangedAttackMob
public interface RangedAttackMob
{
    //PerformRangedAttack fires one ranged attack at the target, maps to vanilla performRangedAttack
    void PerformRangedAttack(LivingEntity target, float power);
}
