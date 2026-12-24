using NacreCraft.Game.Server;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//TrappedChestBlockEntity trapped chest block entity, maps to vanilla net.minecraft.world.level.block.entity.TrappedChestBlockEntity
//Same 27-slot container as a chest; notifies its own cell and the one below whenever the open count changes so comparators update
public sealed class TrappedChestBlockEntity : ChestBlockEntity
{
    public TrappedChestBlockEntity(BlockPos pos) : base(BlockEntityTypes.TRAPPED_CHEST, pos) { }

    //SignalOpenCount updates comparators when the viewer count changes, maps to vanilla TrappedChestBlockEntity.signalOpenCount
    protected override void SignalOpenCount(ServerLevel level, BlockPos pos, BlockState state, int previous, int current)
    {
        base.SignalOpenCount(level, pos, state, previous, current);
        if (previous == current) return;
        var block = state.Owner;
        level.UpdateNeighborsAt(pos, block);
        level.UpdateNeighborsAt(pos.Offset(Direction.Down), block);
    }
}
