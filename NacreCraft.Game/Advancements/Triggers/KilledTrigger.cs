using NacreCraft.Game.Server;
using NacreCraft.Registry;

namespace NacreCraft.Game.Advancements.Triggers;

//KilledTrigger player killed an entity or an entity killed the player, maps to vanilla net.minecraft.advancements.triggers.KilledTrigger
public sealed class KilledTrigger(string name) : CriterionTrigger(name)
{
    public void Trigger(ServerPlayer player, NacreCraft.Registry.Entity? entity)
        => Trigger<Instance>(player, instance => instance.Matches(entity));

    public sealed class Instance : CriterionTriggerInstance
    {
        private readonly HashSet<Identifier>? _entityIds;

        public Instance(IEnumerable<Identifier>? entityIds = null)
            => _entityIds = entityIds is null ? null : new HashSet<Identifier>(entityIds);

        public bool Matches(NacreCraft.Registry.Entity? entity)
            => _entityIds is not { Count: > 0 } || entity is not null && _entityIds.Contains(entity.Id);
    }
}
