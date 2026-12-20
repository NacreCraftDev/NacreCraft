using NacreCraft.Game.Server;
using NacreCraft.Primitives;

namespace NacreCraft.Game.Advancements.Triggers;

//DistanceTrigger the player moved the required distance from an earlier position, maps to vanilla DistanceTrigger
public sealed class DistanceTrigger(string name) : CriterionTrigger(name)
{
    public void Trigger(ServerPlayer player, Vec3 startPosition)
        => Trigger<Instance>(player, instance => instance.Matches(startPosition, player.Position));

    public sealed class Instance : CriterionTriggerInstance
    {
        private readonly double _minDistance;
        private readonly double _maxDistance;

        public Instance(double minDistance = 0.0, double maxDistance = double.MaxValue)
        {
            _minDistance = minDistance;
            _maxDistance = maxDistance;
        }

        public bool Matches(Vec3 start, Vec3 end)
        {
            var distance = start.DistanceTo(end);
            return distance >= _minDistance && distance <= _maxDistance;
        }
    }
}
