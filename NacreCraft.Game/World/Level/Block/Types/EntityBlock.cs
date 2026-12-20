using NacreCraft.Game.World.Level.GameEvents;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//BlockEntityTicker block entity tick callback, maps to vanilla net.minecraft.world.level.block.entity.BlockEntityTicker
//NC ticks every block entity through BlockEntity.Tick centrally, this delegate exists so EntityBlock keeps vanilla's shape
public delegate void BlockEntityTicker<T>(ServerLevel level, BlockPos pos, BlockState state, T blockEntity)
    where T : BlockEntity;

//EntityBlock behavior contract, maps to vanilla net.minecraft.world.level.block.EntityBlock
//Blocks that carry a block entity implement it; BaseEntityBlock forwards NewBlockEntity into NC's CreateBlockEntity hook
public interface EntityBlock
{
    //NewBlockEntity creates the block entity for a freshly placed block, maps to vanilla newBlockEntity
    BlockEntity? NewBlockEntity(BlockPos pos, BlockState state);

    //GetTicker returns the per-block entity ticker, maps to vanilla getTicker
    //NC has no per-block ticker table: BlockEntityManager calls BlockEntity.Tick uniformly, so the default is null
    BlockEntityTicker<BlockEntity>? GetTicker(ServerLevel level, BlockState state, BlockEntityType type) => null;

    //GetListener returns the game event listener owned by the block entity, maps to vanilla getListener
    //Uses NC's GameEventListenerProvider contract when the block entity implements it
    GameEventListener? GetListener(ServerLevel level, BlockEntity blockEntity)
        => blockEntity is GameEventListenerProvider<GameEventListener> provider ? provider.Listener : null;
}

//IBlockEntityTriggerEvent optional block entity event hook, maps to vanilla BlockEntity.triggerEvent
//NC's BlockEntity base carries no triggerEvent method yet, so block entities that need block events implement this interface
public interface IBlockEntityTriggerEvent
{
    //TriggerEvent handles a block event dispatched to the owning block, maps to vanilla BlockEntity.triggerEvent
    bool TriggerEvent(int paramA, int paramB);
}
