using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using GameItems = NacreCraft.Game.World.Items.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.Enums;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.Block;

//TestBlock test block used by the game test framework and map makers, maps to vanilla net.minecraft.world.level.block.TestBlock
//The mode lives in block state MODE and in TestBlockEntity; redstone triggers it, START schedules a reset tick through TestBlockTick
public class TestBlock : BlockBehaviour, GameMasterBlock
{
    //MODE test block mode property, maps to vanilla MODE
    public static readonly EnumProperty<TestBlockMode> MODE = BlockStateProperties.TestBlockModeProperty;

    private readonly string _name;

    public TestBlock() : this("test_block") { }

    public TestBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    public override bool HasBlockEntity => true;

    //CreateBlockEntity creates the per-block test state, maps to vanilla newBlockEntity
    public override BlockEntity? CreateBlockEntity(BlockPos pos, BlockState state) => new TestBlockEntity(pos, state);

    //GetStateForPlacement uses the default state; the block_state item component is applied after placement like vanilla BlockItem.updateBlockStateFromTag
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos,
        NacreCraft.Primitives.Direction face, NacreCraft.Primitives.Direction horizontalFacing)
        => DefaultBlockState;

    //UseOn lets a game master open the test block, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
        NacreCraft.Primitives.Direction face)
    {
        if (level.GetBlockEntity<TestBlockEntity>(pos) is null) return false;
        return player.HasPermissions((int)PermissionLevel.Gamemasters);
    }

    //Tick resets a START test block after its scheduled tick, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
        => level.GetBlockEntity<TestBlockEntity>(pos)?.Reset();

    //NeighborChanged turns the redstone rising edge into trigger, maps to vanilla neighborChanged
    public override void NeighborChanged(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Block changedBlock, bool movedByPiston)
    {
        var blockEntity = level.GetBlockEntity<TestBlockEntity>(pos);
        if (blockEntity is null || blockEntity.Mode == TestBlockMode.start) return;
        var shouldTrigger = level.HasNeighborSignal(pos);
        var isPowered = blockEntity.IsPowered;
        if (shouldTrigger && !isPowered)
        {
            blockEntity.SetPowered(true);
            blockEntity.Trigger();
        }
        else if (!shouldTrigger && isPowered)
        {
            blockEntity.SetPowered(false);
        }
    }

    //OwnSignal START test block outputs 15 while powered when the block entity reports powered, maps to vanilla ownSignal
    public override int OwnSignal(ServerLevel level, BlockPos pos, BlockState state)
    {
        if (state.GetValue(MODE) != TestBlockMode.start) return 0;
        return level.GetBlockEntity<TestBlockEntity>(pos) is { IsPowered: true } ? 15 : 0;
    }

    //GetCloneItemStack returns a test block stack carrying the current mode, maps to vanilla getCloneItemStack
    public override ItemStack GetCloneItemStack(BlockState state)
    {
        var item = GameItems.ItemForBlock(this);
        if (item is null) return ItemStack.Empty;
        var stack = new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
        return SetModeOnStack(stack, state.GetValue(MODE));
    }

    //SetModeOnStack writes the test block mode into the block_state component, maps to vanilla setModeOnStack
    public static ItemStack SetModeOnStack(ItemStack itemStack, TestBlockMode mode)
    {
        var existing = itemStack.Get<object>(DataComponents.BLOCK_STATE) as BlockItemStateProperties
                       ?? BlockItemStateProperties.Empty;
        itemStack.Set<object>(DataComponents.BLOCK_STATE, existing.With(MODE, mode));
        return itemStack;
    }
}

//Blocks test block registration, maps to the vanilla Blocks.TEST_BLOCK constant
public static partial class Blocks
{
    public static readonly TestBlock TEST_BLOCK = new();

    //RegisterTestBlock puts the test block into the real block table
    private static void RegisterTestBlock(Dictionary<string, BlockBehaviour> real)
        => real[TEST_BLOCK.Id.Path] = TEST_BLOCK;
}
