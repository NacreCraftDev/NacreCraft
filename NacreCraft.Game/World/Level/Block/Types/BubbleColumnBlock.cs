using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Particle;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//BubbleColumnBlock, maps to vanilla net.minecraft.world.level.block.BubbleColumnBlock
//A water source cell that pushes entities up or drags them down depending on the block underneath; the column keeps
//its original drag flag up through consecutive bubble columns and turns back to water when its support is removed
public class BubbleColumnBlock : BlockBehaviour, BucketPickup
{
    //DragDown whether the column drags entities down, maps to vanilla DRAG_DOWN / BlockStateProperties.DRAG
    public static readonly BooleanProperty DragDown = new("drag");

    //CheckPeriod delay of the support reschedule, maps to vanilla CHECK_PERIOD
    private const int CheckPeriod = 5;

    //EnablesBubbleColumnPushUp blocks that start an upward column, maps to vanilla BlockTags.ENABLES_BUBBLE_COLUMN_PUSH_UP
    private static readonly TagKey<NacreCraft.Registry.Block> EnablesBubbleColumnPushUp =
        TagKey<NacreCraft.Registry.Block>.Create(Registries.BLOCK,
            Identifier.WithDefaultNamespace("enables_bubble_column_push_up"));

    //EnablesBubbleColumnDragDown blocks that start a downward column, maps to vanilla BlockTags.ENABLES_BUBBLE_COLUMN_DRAG_DOWN
    private static readonly TagKey<NacreCraft.Registry.Block> EnablesBubbleColumnDragDown =
        TagKey<NacreCraft.Registry.Block>.Create(Registries.BLOCK,
            Identifier.WithDefaultNamespace("enables_bubble_column_drag_down"));

    private readonly string _name;

    public BubbleColumnBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow drag in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["drag"] = DragDown,
    };

    //Default state drags down, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(DragDown, true);

    //Bubble columns are replaceable, have no collision and do not occlude light, maps to vanilla Properties
    public override bool CanBeReplaced => true;

    public override bool HasCollision => false;

    public override bool CanOcclude => false;

    public override bool HasFluidState => true;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //GetFluidState a bubble column is always a water source, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state) => Fluids.Water.GetSourceState(false);

    //GetShape bubble columns are invisible, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => Shapes.Empty();

    //OnEntityInside pushes or drags the entity depending on whether the cell above is free, maps to vanilla entityInside
    //Vanilla checks the precise flag; this callback only runs on the server entity movement path, which is the precise case
    public override void OnEntityInside(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Entity? entity)
    {
        if (entity is null) return;
        var abovePos = pos.Offset(Direction.Up);
        var aboveState = level.GetBlockState(abovePos);
        var nothingAbove = aboveState is { } above
            && above.GetCollisionShape(level as BlockGetter ?? EmptyBlockGetter.Instance, abovePos,
                CollisionContext.Empty).IsEmpty
            && above.FluidState.IsEmpty;
        var dragDown = state.GetValue(DragDown);
        var movement = entity.Velocity;
        double y;
        if (nothingAbove)
        {
            y = dragDown ? Math.Max(-0.9, movement.Y - 0.03) : Math.Min(1.8, movement.Y + 0.1);
            entity.SetDeltaMovement(new Vec3(movement.X, y, movement.Z));
            SendBubbleColumnParticles(level, pos);
        }
        else
        {
            y = dragDown ? Math.Max(-0.3, movement.Y - 0.03) : Math.Min(0.7, movement.Y + 0.06);
            entity.SetDeltaMovement(new Vec3(movement.X, y, movement.Z));
            entity.ResetFallDistance();
        }
    }

    //SendBubbleColumnParticles the splash and bubble burst at the surface, maps to vanilla Entity.sendBubbleColumnParticles
    private static void SendBubbleColumnParticles(ServerLevel level, BlockPos pos)
    {
        var splash = FindParticle("splash");
        var bubble = FindParticle("bubble");
        if (splash is null && bubble is null) return;
        var random = level.Random;
        for (var i = 0; i < 2; i++)
        {
            var x = pos.X + random.NextDouble();
            var z = pos.Z + random.NextDouble();
            var at = new Vec3(x, pos.Y + 1, z);
            if (splash is not null) level.SendParticles(splash, at, 1);
            if (bubble is not null) level.SendParticles(bubble, at, 1);
        }
    }

    private static ParticleOptions? FindParticle(string path)
        => ParticleTypes.Find(Identifier.WithDefaultNamespace(path)) is SimpleParticleType simple
            ? simple.Options
            : null;

    //Tick refreshes the column from the block below, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
        => UpdateColumn(this, level, pos, state,
            level.GetBlockState(pos.Offset(Direction.Down)) ?? Blocks.AIR.DefaultBlockState);

    //UpdateColumn refreshes the column when the cell itself changed, maps to vanilla updateColumn overload
    public static void UpdateColumn(NacreCraft.Registry.Block bubbleColumn, ServerLevel level, BlockPos occupyAt,
        BlockState belowState)
        => UpdateColumn(bubbleColumn, level, occupyAt,
            level.GetBlockState(occupyAt) ?? Blocks.AIR.DefaultBlockState, belowState);

    //UpdateColumn rewrites this cell and the consecutive bubble columns above it, maps to vanilla updateColumn
    public static void UpdateColumn(NacreCraft.Registry.Block bubbleColumn, ServerLevel level, BlockPos occupyAt,
        BlockState occupyState, BlockState belowState)
    {
        if (!CanOccupy(bubbleColumn, occupyState)) return;
        var columnState = GetColumnState(bubbleColumn, belowState, occupyState);
        level.SetBlock(occupyAt, columnState, BlockUpdateFlags.Clients);
        var pos = occupyAt.Offset(Direction.Up);
        while (level.GetBlockState(pos) is { } state && CanOccupy(bubbleColumn, state))
        {
            if (!level.SetBlock(pos, columnState, BlockUpdateFlags.Clients)) return;
            pos = pos.Offset(Direction.Up);
        }
    }

    //CanOccupy whether the cell is part of a bubble column: a bubble column itself, or a full water source
    //maps to vanilla canOccupy; the fluid tag bubble_column_can_occupy contains only water
    private static bool CanOccupy(NacreCraft.Registry.Block bubbleColumn, BlockState occupyState)
    {
        if (ReferenceEquals(occupyState.Owner, bubbleColumn)) return true;
        var fluid = occupyState.FluidState;
        return occupyState.Owner is LiquidBlock && fluid.IsWater && fluid.IsSource && fluid.Amount >= 8;
    }

    //GetColumnState decides the drag flag from the block underneath and turns the cell back to water when support is gone
    //maps to vanilla getColumnState
    private static BlockState GetColumnState(NacreCraft.Registry.Block bubbleColumn, BlockState belowState,
        BlockState occupyState)
    {
        if (ReferenceEquals(belowState.Owner, bubbleColumn)) return belowState;
        if (IsTagged(belowState, EnablesBubbleColumnPushUp))
            return bubbleColumn.DefaultBlockState.SetValue(DragDown, false);
        if (IsTagged(belowState, EnablesBubbleColumnDragDown))
            return bubbleColumn.DefaultBlockState.SetValue(DragDown, true);
        if (ReferenceEquals(occupyState.Owner, bubbleColumn)) return Blocks.WATER.DefaultBlockState;
        return occupyState;
    }

    private static bool IsTagged(BlockState state, TagKey<NacreCraft.Registry.Block> tag)
        => state.Owner is BlockBehaviour behaviour && behaviour.IsInTag(tag);

    //EnablesColumn whether the block starts or sustains a bubble column, used by LiquidBlock scheduling
    public static bool EnablesColumn(BlockState state)
        => IsTagged(state, EnablesBubbleColumnPushUp) || IsTagged(state, EnablesBubbleColumnDragDown)
           || state.Owner.Id.Path is "magma_block" or "soul_sand";

    //UpdateShape reschedules the column when its support changes or the water above changes, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        if (!CanSurvive(level, pos, state)
            || directionToNeighbour == Direction.Down
            || (directionToNeighbour == Direction.Up
                && !ReferenceEquals(neighbourState.Owner, this)
                && CanOccupy(this, neighbourState)))
        {
            level.ScheduleTick(pos, this, CheckPeriod);
        }
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //CanSurvive the cell below must be a bubble column or a block that starts a column, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var belowPos = pos.Offset(Direction.Down);
        if (level.GetBlockState(belowPos) is not { } belowState) return false;
        return ReferenceEquals(belowState.Owner, this)
            || IsTagged(belowState, EnablesBubbleColumnPushUp)
            || IsTagged(belowState, EnablesBubbleColumnDragDown);
    }

    //PickupBlock an empty bucket takes the column away and returns a water bucket, maps to vanilla pickupBlock
    public ItemStack PickupBlock(LivingEntity? user, ServerLevel level, BlockPos pos, BlockState state)
    {
        level.SetBlock(pos, Blocks.AIR.DefaultBlockState,
            BlockUpdateFlags.Neighbours | BlockUpdateFlags.Clients | BlockUpdateFlags.Immediate);
        var bucket = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("water_bucket"));
        return bucket is null
            ? ItemStack.Empty
            : new ItemStack(bucket.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
    }

    //GetPickupSound bubble columns use the water pickup sound, maps to vanilla getPickupSound
    public Optional<SoundEvent> GetPickupSound() => Fluids.Water.GetPickupSound();
}
