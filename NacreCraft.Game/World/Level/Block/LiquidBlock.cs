using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//LiquidBlock fluid block, maps to vanilla net.minecraft.world.level.block.LiquidBlock
//The block state level 0-15 maps one-to-one with fluid states: 0 is source, 1-7 decrease stepwise, 8 is falling, 9-15 are never produced
//Fluid tick scheduling enters here; placement and neighbor changes must schedule the tick, otherwise poured water will not move
public abstract class LiquidBlock : BlockBehaviour, BucketPickup
{
    //LevelProperty block state fluid level 0-15, maps to vanilla LiquidBlock.LEVEL
    public static readonly IntegerProperty LevelProperty = new("level", 0, 15);

    //FlowingFluidCodec restricts fluid references to flowing fluid instances, maps to vanilla LiquidBlock.FLOWING_FLUID
    private static readonly Codec<FlowingFluid> FlowingFluidCodec = new FlowingFluidRegistryCodec();

    //CODEC block type codec carrying the flowing fluid, maps to vanilla LiquidBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<LiquidBlock, FlowingFluid, BlockPropertiesUnit>(
            FlowingFluidCodec.FieldOf("fluid").ForGetter<LiquidBlock, FlowingFluid>(b => b.Fluid),
            BlockCodecs.PropertiesField<LiquidBlock>(),
            (fluid, _) => new DecodedLiquidBlock(fluid)));

    //SpreadDirections direction order for lava checking for adjacent water, follows vanilla POSSIBLE_FLOW_DIRECTIONS
    private static readonly Direction[] SpreadDirections =
    {
        Direction.Down, Direction.South, Direction.North, Direction.East, Direction.West,
    };

    private readonly FlowingFluid _fluid;

    //_stateCache maps block level to fluid state: 0 source, 1-7 decreasing, 8 falling
    //Built in the constructor; vanilla likewise prebuilds this table in the constructor, so getting a state is a pure lookup
    private readonly FluidState[] _stateCache = new FluidState[9];

    protected LiquidBlock(FlowingFluid fluid)
    {
        _fluid = fluid;
        _stateCache[0] = fluid.GetSourceState(false);
        for (var level = 1; level < 8; level++)
            _stateCache[level] = fluid.GetFlowingState(8 - level, false);
        _stateCache[8] = fluid.GetFlowingState(8, true);
    }

    //Fluid the fluid this block carries
    public FlowingFluid Fluid => _fluid;

    //DecodedLiquidBlock concrete fluid block instance constructed by the block type codec
    //Its registry id follows the decoded flowing fluid so water and lava decode to their canonical names
    private sealed class DecodedLiquidBlock : LiquidBlock
    {
        public DecodedLiquidBlock(FlowingFluid fluid) : base(fluid) { }

        public override Identifier Id => Fluid.Id;
    }

    public override IDictionary<string, PropertyBase> Properties
        => new Dictionary<string, PropertyBase> { ["level"] = LevelProperty };

    public override bool HasFluidState => true;

    //In vanilla a fluid block is effectively unmineable; 100 is the vanilla destroyTime value
    public override float DestroySpeed => 100f;

    //GetFluidState looks up the fluid state from the block level, maps to vanilla getFluidState
    //level is a 0-15 block property but fluids only recognize 0-8, anything beyond is treated as 8
    public override FluidState GetFluidState(BlockState state)
        => _stateCache[Math.Min(state.GetValue(LevelProperty), 8)];

    //OnPlace schedules the fluid tick after placement, maps to vanilla onPlace
    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState, bool movedByPiston)
    {
        ScheduleFluidTick(level, pos, state);
        TryScheduleBubbleColumn(level, pos, state);
    }

    //NeighborChanged reschedules the fluid tick after a neighbor changes, maps to vanilla neighborChanged
    public override void NeighborChanged(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Block changedBlock, bool movedByPiston)
    {
        ScheduleFluidTick(level, pos, state);
        TryScheduleBubbleColumn(level, pos, state);
    }

    //UpdateShape reschedules the fluid tick when itself or a neighbor is a source, maps to vanilla updateShape
    //A cell next to a source must be watched every tick; missing a single schedule stops the flow
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        var fluidState = GetFluidState(state);
        if (fluidState.IsSource || neighbourState.FluidState.IsSource)
            level.ScheduleTick(pos, fluidState.Type, _fluid.GetTickDelay(level));
        if (directionToNeighbour == Direction.Down)
            TryScheduleBubbleColumn(level, pos, state);
        return state;
    }

    //ShouldBubbleColumnOccupy whether this water source can become a bubble column when supported below
    private static bool ShouldBubbleColumnOccupy(BlockState state)
    {
        var fluid = state.FluidState;
        return fluid.IsWater && fluid.IsSource && fluid.IsFull;
    }

    //TryScheduleBubbleColumn schedules the bubble refresh tick when the block below enables a column, maps to vanilla tryScheduleBubbleBlockColumn
    private void TryScheduleBubbleColumn(ServerLevel level, BlockPos pos, BlockState state)
    {
        if (!ShouldBubbleColumnOccupy(state)) return;
        var belowState = level.GetBlockState(pos.Offset(Direction.Down));
        if (belowState is { } below && BubbleColumnBlock.EnablesColumn(below))
            level.ScheduleTick(pos, this, 20);
    }

    //Tick maintains the bubble column for a supported water source, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!ShouldBubbleColumnOccupy(state)) return;
        var belowState = level.GetBlockState(pos.Offset(Direction.Down)) ?? Blocks.AIR.DefaultBlockState;
        BubbleColumnBlock.UpdateColumn(Blocks.GetBlock("bubble_column"), level, pos, belowState);
    }

    //PickupBlock a source fluid block gives its bucket and turns into air; flowing levels give nothing, maps to vanilla pickupBlock
    public ItemStack PickupBlock(LivingEntity? user, ServerLevel level, BlockPos pos, BlockState state)
    {
        if (state.GetValue(LevelProperty) != 0) return ItemStack.Empty;
        level.SetBlock(pos, Blocks.AIR.DefaultBlockState, 11);
        var bucket = _fluid.GetBucket();
        return bucket is null
            ? ItemStack.Empty
            : new ItemStack(bucket.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
    }

    //GetPickupSound uses the fluid's own pickup sound, maps to vanilla getPickupSound
    public Optional<SoundEvent> GetPickupSound() => _fluid.GetPickupSound();

    //ScheduleFluidTick schedules the fluid tick when it should spread, maps to the vanilla shouldSpreadLiquid check plus scheduleTick
    private void ScheduleFluidTick(ServerLevel level, BlockPos pos, BlockState state)
    {
        if (!ShouldSpreadLiquid(level, pos, state)) return;
        level.ScheduleTick(pos, GetFluidState(state).Type, _fluid.GetTickDelay(level));
    }

    //ShouldSpreadLiquid lava solidifies into stone when it meets water; returning false means it spreads no further this time, maps to vanilla shouldSpreadLiquid
    private bool ShouldSpreadLiquid(ServerLevel level, BlockPos pos, BlockState state)
    {
        if (_fluid.Id.Path is not ("lava" or "flowing_lava")) return true;
        foreach (var direction in SpreadDirections)
        {
            var neighbourPos = pos.Offset(direction.Opposite);
            if (!level.GetFluidState(neighbourPos).IsWater) continue;
            var fluidState = GetFluidState(state);
            var converted = BuiltInRegistries.BLOCK.GetValue(
                Identifier.WithDefaultNamespace(fluidState.IsSource ? "obsidian" : "cobblestone"));
            //If the block table has no obsidian or cobblestone, only smoke is emitted and no conversion happens; unregistered blocks must not be written into the world
            if (converted is not null && !converted.IsAir)
                level.SetBlock(pos, converted.DefaultBlockState, 3);
            level.LevelEvent(1501, pos, 0);
            return false;
        }
        return true;
    }
}

//FlowingFluidRegistryCodec resolves flowing fluids by fluid registry name, maps to vanilla LiquidBlock.FLOWING_FLUID
internal sealed class FlowingFluidRegistryCodec : ScalarCodec<FlowingFluid>
{
    public override DataResult<FlowingFluid> Parse<U>(DynamicOps<U> ops, U input)
        => IdentifierCodec.Instance.Parse(ops, input).FlatMap(id =>
        {
            if (!BuiltInRegistries.FLUID.ContainsKey(id))
                return DataResult<FlowingFluid>.Error(() => $"Unknown fluid: {id}");
            return BuiltInRegistries.FLUID.GetValue(id) is FlowingFluid flowing
                ? DataResult<FlowingFluid>.Success(flowing)
                : DataResult<FlowingFluid>.Error(() => $"Not a flowing fluid: {id}");
        });

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, FlowingFluid value)
    {
        var key = BuiltInRegistries.FLUID.GetKey(value);
        return key is null
            ? DataResult<U>.Error(() => "Fluid is not registered")
            : IdentifierCodec.Instance.EncodeStart(ops, key.Value);
    }
}
