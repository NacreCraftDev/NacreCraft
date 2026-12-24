using NacreCraft.Game.Server;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using ChestType = NacreCraft.Registry.Enums.ChestType;
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.World.Level.Block;

//TrappedChestBlock trapped chest, maps to vanilla net.minecraft.world.level.block.TrappedChestBlock
//Behaves like a chest for shape, pairing and the menu, and outputs a comparator signal from the number of players using it
public class TrappedChestBlock : AbstractChestBlock
{
    //ChestShape four pixels narrower than a full block, matching the vanilla chest shape
    private static readonly VoxelShape ChestShape = NacreCraft.Registry.Block.Column(14.0, 0.0, 14.0);

    //ExplosionResistance trapped chest blast resistance 2.5, maps to vanilla strength(2.5f)
    public override float ExplosionResistance => 2.5f;

    public TrappedChestBlock(string name) : base(name) { }

    //Properties states follow facing|type|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = BlockStateProperties.HorizontalFacing,
        ["type"] = BlockStateProperties.ChestTypeProperty,
        ["waterlogged"] = BlockStateProperties.Waterlogged,
    };

    //Default state faces north, is a single chest and is not waterlogged
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(BlockStateProperties.HorizontalFacing, NacreCraft.Registry.Enums.Direction.north)
            .SetValue(BlockStateProperties.ChestTypeProperty, ChestType.single)
            .SetValue(BlockStateProperties.Waterlogged, false);

    //DestroySpeed trapped chest hardness 2.5, maps to vanilla strength(2.5f)
    public override float DestroySpeed => 2.5f;

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => ChestShape;

    //NewBlockEntity creates the trapped chest block entity, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new TrappedChestBlockEntity(pos);

    //GetStateForPlacement pairs with a same-facing single neighbour chest into a double chest, maps to vanilla ChestBlock.getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetPlacementState(level, pos, horizontalFacing);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetPlacementState(level, pos, horizontalFacing);

    private BlockState GetPlacementState(ServerLevel level, BlockPos pos, Direction horizontalFacing)
    {
        var facing = horizontalFacing.Opposite;
        return DefaultBlockState
            .SetValue(BlockStateProperties.HorizontalFacing, facing.ToState())
            .SetValue(BlockStateProperties.ChestTypeProperty, GetChestType(level, pos, facing))
            .SetValue(BlockStateProperties.Waterlogged, false);
    }

    //GetChestType the clockwise neighbour with the same facing makes this the left half, counterclockwise makes it the right half
    private static ChestType GetChestType(ServerLevel? level, BlockPos pos, Direction facing)
    {
        if (facing == CandidatePartnerFacing(level, pos, facing.ClockWise)) return ChestType.left;
        if (facing == CandidatePartnerFacing(level, pos, facing.CounterClockWise)) return ChestType.right;
        return ChestType.single;
    }

    private static Direction? CandidatePartnerFacing(ServerLevel? level, BlockPos pos, Direction neighbourDirection)
    {
        if (level is null) return null;
        var state = level.GetBlockState(pos.Offset(neighbourDirection));
        if (state is not { } neighbour || !IsChestBlock(neighbour)) return null;
        if (neighbour.GetValue(BlockStateProperties.ChestTypeProperty) != ChestType.single) return null;
        return neighbour.GetValue(BlockStateProperties.HorizontalFacing).ToPrimitive();
    }

    //IsChestBlock whether the state can pair into a double chest; vanilla accepts any ChestBlock including trapped and copper
    private static bool IsChestBlock(BlockState state)
    {
        if (state.Owner is AbstractChestBlock) return true;
        var path = state.Owner.Id.Path;
        return path == "chest" || path == "trapped_chest" || path.Contains("copper_chest", StringComparison.Ordinal);
    }

    //GetConnectedDirection direction from this half to the other half, maps to vanilla ChestBlock.getConnectedDirection
    public static Direction GetConnectedDirection(BlockState state)
    {
        var facing = state.GetValue(BlockStateProperties.HorizontalFacing).ToPrimitive();
        return state.GetValue(BlockStateProperties.ChestTypeProperty) == ChestType.left
            ? facing.ClockWise
            : facing.CounterClockWise;
    }

    //UpdateShape follows the form when the neighbour chest appears or disappears, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (IsChestBlock(neighbourState) && directionToNeighbour.IsHorizontal)
        {
            var neighbourType = neighbourState.GetValue(BlockStateProperties.ChestTypeProperty);
            var ownType = state.GetValue(BlockStateProperties.ChestTypeProperty);
            if (ownType == ChestType.single && neighbourType != ChestType.single
                && state.GetValue(BlockStateProperties.HorizontalFacing)
                    == neighbourState.GetValue(BlockStateProperties.HorizontalFacing)
                && GetConnectedDirection(neighbourState) == directionToNeighbour.Opposite)
                return state.SetValue(BlockStateProperties.ChestTypeProperty, Opposite(neighbourType));
        }
        else if (GetConnectedDirection(state) == directionToNeighbour)
        {
            return state.SetValue(BlockStateProperties.ChestTypeProperty, ChestType.single);
        }
        return state;
    }

    private static ChestType Opposite(ChestType type)
        => type == ChestType.left ? ChestType.right : ChestType.left;

    //UseOn right-click opens the container; a double chest combines both halves into one six-row menu, maps to vanilla useWithoutItem and getMenuProvider
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
    {
        if (TryGetDouble(level, pos, state) is { } pair)
        {
            player.OpenMenu(new DoubleChestMenuProvider(pair.First, pair.Second));
            player.AwardStat(GameStats.Custom.Get(GameStats.TriggerTrappedChest));
            return true;
        }
        if (level.GetBlockEntity<BlockEntity>(pos) is MenuProvider provider)
        {
            player.OpenMenu(provider);
            player.AwardStat(GameStats.Custom.Get(GameStats.TriggerTrappedChest));
            return true;
        }
        return false;
    }

    //TryGetDouble gets both halves of a double chest, maps to the pairing check of vanilla DoubleBlockCombiner
    private static (ChestBlockEntity First, ChestBlockEntity Second)? TryGetDouble(
        ServerLevel level, BlockPos pos, BlockState state)
    {
        var type = state.GetValue(BlockStateProperties.ChestTypeProperty);
        if (type == ChestType.single) return null;
        var partnerPos = pos.Offset(GetConnectedDirection(state));
        var partnerState = level.GetBlockState(partnerPos);
        if (partnerState is not { } partner || !IsChestBlock(partner)) return null;
        var partnerType = partner.GetValue(BlockStateProperties.ChestTypeProperty);
        if (partnerType == ChestType.single || partnerType == type) return null;
        if (level.GetBlockEntity<ChestBlockEntity>(pos) is not { } self) return null;
        if (level.GetBlockEntity<ChestBlockEntity>(partnerPos) is not { } other) return null;
        return type == ChestType.right ? (self, other) : (other, self);
    }

    //DoubleChestMenuProvider double chest menu, title uses vanilla container.chestDouble
    private sealed class DoubleChestMenuProvider(ChestBlockEntity first, ChestBlockEntity second) : MenuProvider
    {
        public Component DisplayName => Component.Translatable("container.chestDouble");

        public AbstractContainerMenu CreateMenu(int containerId, PlayerInventory inventory, ServerPlayer player)
            => ChestMenu.SixRows(containerId, inventory, new CompoundContainer(first, second));
    }

    //AffectNeighborsAfterRemoval notifies neighbours so comparators re-evaluate after removal, maps to Containers.updateNeighboursAfterDestroy
    public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
        bool movedByPiston)
        => Containers.UpdateNeighboursAfterDestroy(state, level, pos);

    public override bool IsSignalSource => true;

    //OwnSignal signal from the open count clamped to 0..15, maps to vanilla ownSignal
    public override int OwnSignal(ServerLevel level, BlockPos pos, BlockState state)
        => level.GetBlockEntity<ChestBlockEntity>(pos) is { } chest ? Math.Clamp(chest.OpenCount, 0, 15) : 0;

    //GetDirectSignal only gives direct signal upward, maps to vanilla getDirectSignal
    public override int GetDirectSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => direction == Direction.Up ? OwnSignal(level, pos, state) : 0;

    public override bool HasAnalogOutputSignal => true;

    //GetAnalogOutputSignal comparator reads container fullness, maps to vanilla getAnalogOutputSignal
    public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => AbstractContainerMenu.GetRedstoneSignalFromBlockEntity(level.GetBlockEntity<BlockEntity>(pos));
}
