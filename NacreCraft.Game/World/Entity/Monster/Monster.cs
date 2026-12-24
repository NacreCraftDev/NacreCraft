using NacreCraft.Game.World.Level;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Entity.Monster;

//Monster base of hostile mobs, maps to vanilla net.minecraft.world.entity.monster.Monster
//Peaceful despawn and player-rest prevention wait for those systems; the enemy marker interface is implemented
public abstract class Monster : PathfinderMob, Enemy
{
    protected Monster(EntityType<object> type) : base(type)
    {
    }

    //CheckMonsterSpawnRules darkness check used by natural monster spawns, maps to vanilla checkMonsterSpawnRules
    public static bool CheckMonsterSpawnRules(EntityType<object> type, ServerLevel level, EntitySpawnReason spawnReason,
        BlockPos pos, RandomSource random)
    {
        if (spawnReason.IgnoresLightRequirements()) return true;
        if (!SpawnPlacementTypes.OnGround.IsSpawnPositionOk(level, pos, type)) return false;
        return level.GetMaxLocalRawBrightness(pos) < 8;
    }

    //CheckAnyLightMonsterSpawnRules placement-only check for spawners and scripted spawns, maps to vanilla checkAnyLightMonsterSpawnRules
    public static bool CheckAnyLightMonsterSpawnRules(EntityType<object> type, ServerLevel level,
        EntitySpawnReason spawnReason, BlockPos pos, RandomSource random)
        => spawnReason.IgnoresLightRequirements() || SpawnPlacementTypes.OnGround.IsSpawnPositionOk(level, pos, type);

    //BootstrapSpawnPlacements registers the spawn rules of the implemented monsters, maps to the vanilla SpawnPlacements.register calls
    public static void BootstrapSpawnPlacements()
    {
        EntityType<object>[] ground =
        {
            EntityTypes.ZOMBIE, EntityTypes.HUSK, EntityTypes.DROWNED, EntityTypes.ZOMBIE_VILLAGER,
            EntityTypes.ZOMBIFIED_PIGLIN, EntityTypes.SKELETON, EntityTypes.STRAY, EntityTypes.BOGGED,
            EntityTypes.PARCHED, EntityTypes.WITHER_SKELETON, EntityTypes.CREEPER, EntityTypes.SPIDER,
            EntityTypes.CAVE_SPIDER, EntityTypes.ENDERMITE, EntityTypes.SILVERFISH,
            EntityTypes.BLAZE, EntityTypes.ENDERMAN, EntityTypes.GIANT, EntityTypes.RAVAGER,
            EntityTypes.WITCH, EntityTypes.ZOGLIN,
        };
        foreach (var type in ground)
            SpawnPlacements.Register(type, SpawnPlacementTypes.OnGround,
                NacreCraft.Registry.Heightmap.Types.MotionBlockingNoLeaves, CheckMonsterSpawnRules);

        EntityType<object>[] patrollers =
        {
            EntityTypes.PILLAGER, EntityTypes.VINDICATOR, EntityTypes.EVOKER, EntityTypes.ILLUSIONER,
        };
        foreach (var type in patrollers)
            SpawnPlacements.Register(type, SpawnPlacementTypes.OnGround,
                NacreCraft.Registry.Heightmap.Types.MotionBlockingNoLeaves,
                PatrollingMonster.CheckPatrollingMonsterSpawnRules);

        SpawnPlacements.Register(EntityTypes.GUARDIAN, SpawnPlacementTypes.InWater,
            NacreCraft.Registry.Heightmap.Types.MotionBlocking, CheckAnyLightMonsterSpawnRules);
        SpawnPlacements.Register(EntityTypes.ELDER_GUARDIAN, SpawnPlacementTypes.InWater,
            NacreCraft.Registry.Heightmap.Types.MotionBlocking, CheckAnyLightMonsterSpawnRules);

        SpawnPlacements.Register(EntityTypes.SQUID, SpawnPlacementTypes.InWater,
            NacreCraft.Registry.Heightmap.Types.MotionBlocking, CheckAnyLightMonsterSpawnRules);
        SpawnPlacements.Register(EntityTypes.GLOW_SQUID, SpawnPlacementTypes.InWater,
            NacreCraft.Registry.Heightmap.Types.MotionBlocking, CheckAnyLightMonsterSpawnRules);
        SpawnPlacements.Register(EntityTypes.SULFUR_CUBE, SpawnPlacementTypes.OnGround,
            NacreCraft.Registry.Heightmap.Types.MotionBlocking, SulfurCube.CheckSulfurCubeSpawnRules);
        SpawnPlacements.Register(EntityTypes.SLIME, SpawnPlacementTypes.OnGround,
            NacreCraft.Registry.Heightmap.Types.MotionBlockingNoLeaves, Slime.CheckSlimeSpawnRules);
        SpawnPlacements.Register(EntityTypes.MAGMA_CUBE, SpawnPlacementTypes.OnGround,
            NacreCraft.Registry.Heightmap.Types.MotionBlockingNoLeaves, MagmaCube.CheckMagmaCubeSpawnRules);
        SpawnPlacements.Register(EntityTypes.BREEZE, SpawnPlacementTypes.OnGround,
            NacreCraft.Registry.Heightmap.Types.MotionBlockingNoLeaves, CheckAnyLightMonsterSpawnRules);
    }
}
