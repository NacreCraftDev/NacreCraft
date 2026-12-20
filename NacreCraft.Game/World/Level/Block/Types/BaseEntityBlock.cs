using NacreCraft.Game.World.Inventory;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//BaseEntityBlock block type, maps to vanilla net.minecraft.world.level.block.BaseEntityBlock
//A block carrying a block entity; NewBlockEntity is the vanilla name and is bridged into NC's CreateBlockEntity hook
//Properties and states still come from the embedded block table
public abstract class BaseEntityBlock : BlockBehaviour, EntityBlock
{
    private readonly string _name;

    public BaseEntityBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //NewBlockEntity creates the block entity when the block is placed, maps to vanilla EntityBlock.newBlockEntity
    public abstract BlockEntity? NewBlockEntity(BlockPos pos, BlockState state);

    //CreateBlockEntity forwards NC's placement hook to the vanilla-named factory
    public override BlockEntity? CreateBlockEntity(BlockPos pos, BlockState state) => NewBlockEntity(pos, state);

    //HasBlockEntity every EntityBlock has a block entity, maps to vanilla BlockState.hasBlockEntity
    public override bool HasBlockEntity => true;

    //TriggerEvent forwards a block event to the block entity, maps to vanilla BaseEntityBlock.triggerEvent
    //Vanilla calls BlockEntity.triggerEvent; NC's BlockEntity has no such method, so the optional IBlockEntityTriggerEvent contract is used
    public override bool TriggerEvent(ServerLevel level, BlockPos pos, BlockState state, int paramA, int paramB)
    {
        if (base.TriggerEvent(level, pos, state, paramA, paramB)) return true;
        return level.GetBlockEntity<BlockEntity>(pos) is IBlockEntityTriggerEvent trigger
            && trigger.TriggerEvent(paramA, paramB);
    }

    //GetMenuProvider returns the block entity when it implements MenuProvider, maps to vanilla BaseEntityBlock.getMenuProvider
    //NC's BlockBehaviour has no menu provider lookup hook yet; this virtual method exposes the vanilla result for callers that need it
    public virtual MenuProvider? GetMenuProvider(BlockState state, ServerLevel level, BlockPos pos)
        => level.GetBlockEntity<BlockEntity>(pos) is MenuProvider menuProvider ? menuProvider : null;

    //CreateTickerHelper returns the ticker only when the actual block entity type matches the expected one, maps to vanilla createTickerHelper
    //NC's BlockEntityType is non-generic, so the check is a reference comparison of the singleton types
    public static BlockEntityTicker<T>? CreateTickerHelper<T>(BlockEntityType actual, BlockEntityType expected,
        BlockEntityTicker<T>? ticker) where T : BlockEntity
        => ReferenceEquals(expected, actual) ? ticker : null;
}
