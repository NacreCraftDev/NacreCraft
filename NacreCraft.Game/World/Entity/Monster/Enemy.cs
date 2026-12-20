namespace NacreCraft.Game.World.Entity.Monster;

//Enemy marker interface for hostile mobs, maps to vanilla net.minecraft.world.entity.monster.Enemy
public interface Enemy
{
    public const int XP_REWARD_NONE = 0;
    public const int XP_REWARD_SMALL = 3;
    public const int XP_REWARD_MEDIUM = 5;
    public const int XP_REWARD_LARGE = 10;
    public const int XP_REWARD_HUGE = 20;
    public const int XP_REWARD_BOSS = 50;
}
