using NacreCraft.Game.Core.Cauldron;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.Block;

//AbstractCauldronBlock base of cauldron blocks, maps to vanilla net.minecraft.world.level.block.AbstractCauldronBlock
//Properties and states still come from the embedded block table; this class adds the item interaction dispatch
public class AbstractCauldronBlock : BlockBehaviour
{
    public const int FLOOR_LEVEL = 4;

    protected static readonly VoxelShape SHAPE_INSIDE = NacreCraft.Registry.Block.Column(12.0, 4.0, 16.0);

    protected static readonly VoxelShape SHAPE = Shapes.Join(Shapes.Block(),
        Shapes.Or(NacreCraft.Registry.Block.Column(16.0, 0.0, 3.0),
            NacreCraft.Registry.Block.Column(8.0, 16.0, 0.0, 3.0),
            NacreCraft.Registry.Block.Column(12.0, 0.0, 3.0),
            SHAPE_INSIDE), BooleanOps.OnlyFirst);

    private readonly string _name;

    public AbstractCauldronBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //GetContentHeight fluid surface height inside the cauldron, maps to vanilla getContentHeight
    protected virtual double GetContentHeight(BlockState state) => 0.0;

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => SHAPE;

    public override VoxelShape GetInteractionShape(BlockState state, BlockGetter level, BlockPos pos)
        => SHAPE_INSIDE;

    public override bool HasAnalogOutputSignal => true;

    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    //InteractionMap the per-cauldron-type item interaction dispatcher, maps to vanilla interactionMap
    public virtual CauldronInteraction.Dispatcher InteractionMap() => CauldronInteractions.EMPTY;

    //IsFull whether the cauldron reached its maximum fill, false by default, maps to vanilla isFull
    public virtual bool IsFull(BlockState state) => false;

    //CanReceiveStalactiteDrip whether the cauldron accepts a stalactite drip of the given fluid, maps to vanilla canReceiveStalactiteDrip
    public virtual bool CanReceiveStalactiteDrip(Fluid fluid) => false;

    //ReceiveStalactiteDrip applies a stalactite drip to the cauldron, no behavior by default, maps to vanilla receiveStalactiteDrip
    public virtual void ReceiveStalactiteDrip(BlockState state, ServerLevel level, BlockPos pos, Fluid fluid) { }

    //Tick fills the cauldron from a free-hanging stalactite above it, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        var stalactitePos = PointedDripstoneBlock.FindStalactiteTipAboveCauldron(level, pos);
        if (stalactitePos is null) return;
        var fluid = PointedDripstoneBlock.GetCauldronFillFluidType(level, stalactitePos.Value);
        if (!fluid.IsEmpty && CanReceiveStalactiteDrip(fluid))
            ReceiveStalactiteDrip(state, level, pos, fluid);
    }

    //UseOn dispatches the held item through the cauldron interaction map, maps to vanilla useItemOn's cauldron branch
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
        Direction face, InteractionHand hand)
    {
        var itemStack = player.GetItemInHand(hand);
        var result = InteractionMap().Get(itemStack)(state, level, pos, player, hand, itemStack);
        return result.ConsumesAction;
    }
}
