using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Monster;
using NacreCraft.Game.World.Entity.Monster.Illager;
using NacreCraft.Game.World.Entity.Raid;
using NacreCraft.Game.World.Level;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.LevelGen;

//PatrolSpawner pillager patrol spawner, maps to vanilla net.minecraft.world.level.levelgen.PatrolSpawner
//Runs once every 12000+ ticks at day and spawns a pillager patrol near a random player with a patrol leader and ominous banner
//NaturalSpawner.isValidEmptySpawnBlock, EnvironmentAttributes.CAN_PILLAGER_PATROL_SPAWN and full chunk-area checks are simplified
public sealed class PatrolSpawner
{
    private int _nextTick;

    public void Tick(ServerLevel level, bool spawnEnemies)
    {
        if (!spawnEnemies) return;
        if (level.GameRules is { } rules && !rules.GetBool(GameRules.SpawnPatrols)) return;
        var random = level.Random;
        _nextTick--;
        if (_nextTick > 0) return;
        _nextTick += 12000 + random.NextInt(1200);
        if (level.DayTime % 24000 >= 12000) return;
        if (random.NextInt(5) != 0) return;
        var players = (Raids.PlayerProvider?.Invoke(level) ?? Array.Empty<ServerPlayer>())
            .Where(player => ReferenceEquals(player.Level, level) && !player.IsSpectator())
            .ToList();
        if (players.Count == 0) return;
        var player = players[random.NextInt(players.Count)];
        if (Raids.IsVillage(level, player.BlockPosition())) return;
        var x = (24 + random.NextInt(24)) * (random.NextBoolean() ? -1 : 1);
        var z = (24 + random.NextInt(24)) * (random.NextBoolean() ? -1 : 1);
        var spawnPos = player.BlockPosition().Offset(x, 0, z);
        if (!level.IsLoaded(spawnPos)) return;
        var difficulty = Difficulty.ByName(level.DifficultyName) ?? Difficulty.Normal;
        var groupSize = Math.Max(1, difficulty.Id) + 1;
        for (var i = 0; i < groupSize; i++)
        {
            var y = level.GetHeight(Heightmap.Types.MotionBlockingNoLeaves, spawnPos.X, spawnPos.Z);
            var memberPos = new BlockPos(spawnPos.X, y, spawnPos.Z);
            if (i == 0)
            {
                if (!SpawnPatrolMember(level, memberPos, random, true)) break;
            }
            else
            {
                SpawnPatrolMember(level, memberPos, random, false);
            }
            spawnPos = spawnPos.Offset(random.NextInt(5) - random.NextInt(5), 0, random.NextInt(5) - random.NextInt(5));
        }
    }

    private static bool SpawnPatrolMember(ServerLevel level, BlockPos pos, RandomSource random, bool isLeader)
    {
        if (level.GetBlockState(pos) is not { IsAir: true }) return false;
        if (!PatrollingMonster.CheckPatrollingMonsterSpawnRules(EntityTypes.PILLAGER, level, EntitySpawnReason.PATROL, pos, random))
            return false;
        if (EntityTypes.PILLAGER.Create(level) is not Pillager mob) return false;
        if (isLeader)
        {
            mob.SetPatrolLeader(true);
            mob.FindPatrolTarget();
        }
        mob.SetPos(pos.X + 0.5, pos.Y, pos.Z + 0.5);
        mob.FinalizeSpawn(level, EntitySpawnReason.PATROL, null);
        mob.OnGround = true;
        level.AddEntity(mob);
        return true;
    }
}
