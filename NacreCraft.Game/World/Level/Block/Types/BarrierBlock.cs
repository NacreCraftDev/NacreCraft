using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//BarrierBlock block type, maps to vanilla net.minecraft.world.level.block.BarrierBlock
//An invisible unbreakable full cube that is waterloggable; creative players can place and remove water in it
public class BarrierBlock : BlockBehaviour, SimpleWaterloggedBlock
{
    //Waterlogged whether the cell carries a water source, maps to vanilla WATERLOGGED
    public static readonly BooleanProperty Waterlogged = BlockStateProperties.Waterlogged;

    private readonly string _name;

    public BarrierBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["waterlogged"] = Waterlogged,
    };

    //Default state is not waterlogged, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(Waterlogged, false);

    //DestroySpeed barrier is unbreakable, maps to vanilla strength(-1.0f, ...)
    public override float DestroySpeed => -1.0f;

    //PushReaction pistons cannot push a barrier, maps to vanilla pushReaction(BLOCK)
    public override NacreCraft.Registry.Enums.PushReaction PushReaction
        => NacreCraft.Registry.Enums.PushReaction.block;

    //PropagatesSkylightDown barrier lets skylight through unless it holds water, maps to vanilla propagatesSkylightDown
    public override bool PropagatesSkylightDown(BlockState state) => state.FluidState.IsEmpty;

    //GetDrops barrier has no loot table and drops nothing, maps to vanilla noLootTable()
    public override IEnumerable<ItemStack> GetDrops(ServerLevel level, NacreCraft.Registry.Entity? breaker,
        BlockPos pos, BlockState state, BlockEntity? blockEntity, ItemStack tool, float? explosionRadius = null)
        => Array.Empty<ItemStack>();

    //GetStateForPlacement picks up water in the replaced cell, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => DefaultBlockState.SetValue(Waterlogged, level.GetFluidState(pos).Is(Fluids.Water));

    //UpdateShape reschedules the water tick while waterlogged, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(Waterlogged))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetFluidState a waterlogged barrier holds a water source, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(Waterlogged) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    //PickupBlock only creative players may take water out of a barrier, maps to vanilla pickupBlock
    public ItemStack PickupBlock(LivingEntity? user, ServerLevel level, BlockPos pos, BlockState state)
    {
        if (user is not Player player || !IsCreative(player)) return ItemStack.Empty;
        if (!state.GetValue(Waterlogged)) return ItemStack.Empty;
        level.SetBlock(pos, state.SetValue(Waterlogged, false), 3);
        if (state.Owner is BlockBehaviour behaviour && !behaviour.CanSurvive(level, pos, state))
            level.BlockUpdateSink?.DestroyBlock(pos, true, BlockUpdateFlags.UpdateLimitDefault);
        var bucket = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("water_bucket"));
        return bucket is null
            ? ItemStack.Empty
            : new ItemStack(bucket.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
    }

    //CanPlaceLiquid only creative players may place water into a barrier, maps to vanilla canPlaceLiquid
    public bool CanPlaceLiquid(LivingEntity? user, ServerLevel level, BlockPos pos, BlockState state, Fluid type)
        => user is Player player && IsCreative(player) && ReferenceEquals(type, Fluids.Water);

    //IsCreative the player is in creative mode, maps to vanilla Player.isCreative
    //ServerPlayer keeps its mode in GameType while the base Player exposes GameMode, so both are checked
    private static bool IsCreative(Player player)
        => player is NacreCraft.Game.Server.ServerPlayer serverPlayer
            ? serverPlayer.GameType == NacreCraft.Game.World.Level.GameType.Creative
            : player.HasInfiniteMaterials();
}
