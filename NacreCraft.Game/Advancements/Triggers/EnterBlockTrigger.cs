using NacreCraft.Game.Server;
using NacreCraft.Registry;
using NacreCraft.Registry.State;

namespace NacreCraft.Game.Advancements.Triggers;

//EnterBlockTrigger the player entered a block, maps to vanilla net.minecraft.advancements.triggers.EnterBlockTrigger
public sealed class EnterBlockTrigger(string name) : CriterionTrigger(name)
{
    public void Trigger(ServerPlayer player, BlockState state)
        => Trigger<Instance>(player, instance => instance.Matches(state.Owner));

    public sealed class Instance : CriterionTriggerInstance
    {
        private readonly Identifier? _blockId;

        public Instance(Identifier? blockId = null) => _blockId = blockId;

        public bool Matches(Block block) => _blockId is null || _blockId == block.Id;
    }
}
