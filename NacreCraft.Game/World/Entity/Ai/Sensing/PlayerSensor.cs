using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Storage;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//PlayerSensor updates nearest players and visible/attackable player memories
//Maps to vanilla net.minecraft.world.entity.ai.sensing.PlayerSensor
public class PlayerSensor : Sensor<LivingEntity>
{
    public override IReadOnlyCollection<MemoryModuleType> Requires() => new MemoryModuleType[]
    {
        MemoryModuleType.NearestPlayers,
        MemoryModuleType.NearestVisiblePlayer,
        MemoryModuleType.NearestVisibleAttackablePlayer,
        MemoryModuleType.NearestVisibleAttackablePlayers,
    };

    protected override void DoTickTyped(ServerLevel level, LivingEntity body)
    {
        var followDistance = GetFollowDistance(body);
        var nearby = level.GetEntitiesOfClass<Player>(body.BoundingBox.Inflate(followDistance, followDistance, followDistance),
                player => !player.IsSpectator())
            .Where(player => body.Pos.DistanceToSqr(player.Pos) < followDistance * followDistance)
            .OrderBy(player => body.Pos.DistanceToSqr(player.Pos))
            .ToList();
        var brain = body.GetBrain();
        brain.SetMemory(MemoryModuleType.NearestPlayers, nearby);

        var visiblePlayers = nearby.Where(player => IsEntityTargetable(level, body, player)).ToList();
        brain.SetMemory(MemoryModuleType.NearestVisiblePlayer,
            visiblePlayers.Count > 0 ? Optional<Player>.Of(visiblePlayers[0]) : Optional<Player>.Empty());

        var visibleAttackable = visiblePlayers.Where(player => IsEntityAttackable(level, body, player)).ToList();
        brain.SetMemory(MemoryModuleType.NearestVisibleAttackablePlayers, visibleAttackable);
        brain.SetMemory(MemoryModuleType.NearestVisibleAttackablePlayer,
            visibleAttackable.Count > 0
                ? Optional<Player>.Of(visibleAttackable[0])
                : Optional<Player>.Empty());
    }

    protected virtual double GetFollowDistance(LivingEntity body)
        => body.GetAttributeValue(EntityAttributes.FollowRange);
}
