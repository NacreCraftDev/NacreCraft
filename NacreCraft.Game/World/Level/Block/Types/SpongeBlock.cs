using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//SpongeBlock sponge block, maps to vanilla net.minecraft.world.level.block.SpongeBlock
//On placement or a neighbor change it absorbs nearby water up to six blocks away and turns into a wet sponge
public class SpongeBlock : BlockBehaviour
{
    //MAX_DEPTH maximum traversal depth from the sponge, maps to vanilla MAX_DEPTH
    public const int MaxDepth = 6;

    //MAX_COUNT maximum number of nodes visited, maps to vanilla MAX_COUNT
    public const int MaxCount = 64;

    //MAX_NODES traversal limit compared by vanilla breadthFirstTraversal, maps to the 65 literal
    private const int MaxTraversalNodes = MaxCount + 1;

    //SpongeAbsorbSound sound played when water is absorbed, maps to vanilla SoundEvents.SPONGE_ABSORB
    private static readonly SoundEvent SpongeAbsorbSound = new(Identifier.WithDefaultNamespace("block.sponge.absorb"));

    private readonly string _name;

    public SpongeBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //DestroySpeed sponge hardness 0.6, maps to vanilla strength(0.6f)
    public override float DestroySpeed => 0.6f;

    //OnPlace tries to absorb water when the block is newly placed, maps to vanilla onPlace
    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
    {
        if (oldState.Is(state.Owner)) return;
        TryAbsorbWater(level, pos);
    }

    //NeighborChanged tries to absorb water after any neighbor changes, maps to vanilla neighborChanged
    public override void NeighborChanged(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Block changedBlock, bool movedByPiston)
    {
        TryAbsorbWater(level, pos);
        base.NeighborChanged(level, pos, state, changedBlock, movedByPiston);
    }

    //TryAbsorbWater turns into wet sponge and plays the absorb sound when at least one water cell was removed, maps to vanilla tryAbsorbWater
    protected void TryAbsorbWater(ServerLevel level, BlockPos pos)
    {
        if (!RemoveWaterBreadthFirstSearch(level, pos)) return;
        level.SetBlock(pos, Blocks.GetState("wet_sponge"), 2);
        level.PlaySound(SpongeAbsorbSound, SoundSource.Blocks, pos, 1.0f, 1.0f);
    }

    //RemoveWaterBreadthFirstSearch walks out from the sponge up to depth 6 while absorbing water, maps to vanilla removeWaterBreadthFirstSearch
    //Returns true when more than one node was accepted, meaning at least one water cell was absorbed
    private bool RemoveWaterBreadthFirstSearch(ServerLevel level, BlockPos startPos)
    {
        var nodes = new Queue<(BlockPos Pos, int Depth)>();
        var visited = new HashSet<long>();
        nodes.Enqueue((startPos, 0));
        var count = 0;
        while (nodes.Count > 0)
        {
            var (currentPos, depth) = nodes.Dequeue();
            if (!visited.Add(currentPos.AsLong())) continue;
            var status = ProcessAbsorbNode(level, startPos, currentPos);
            if (status == TraversalStatus.Skip) continue;
            if (status == TraversalStatus.Stop) break;
            if (++count >= MaxTraversalNodes) return count > 1;
            if (depth >= MaxDepth) continue;
            foreach (var direction in Direction.Values)
                nodes.Enqueue((currentPos.Offset(direction), depth + 1));
        }
        return count > 1;
    }

    //ProcessAbsorbNode handles one traversal node, maps to the visitor in vanilla removeWaterBreadthFirstSearch
    private static TraversalStatus ProcessAbsorbNode(ServerLevel level, BlockPos startPos, BlockPos pos)
    {
        if (pos == startPos) return TraversalStatus.Accept;
        var fluidState = level.GetFluidState(pos);
        if (!fluidState.IsWater) return TraversalStatus.Skip;
        if (level.GetBlockState(pos) is not { } state) return TraversalStatus.Skip;

        //A bucket-pickup block loses its water through pickupBlock, e.g. waterlogged blocks and source water
        if (state.Owner is BucketPickup pickup && !pickup.PickupBlock(null, level, pos, state).IsEmpty())
            return TraversalStatus.Accept;

        if (state.Owner is LiquidBlock)
        {
            //Flowing water or a source that did not yield a bucket is cleared directly
            level.SetBlock(pos, Blocks.AIR.DefaultBlockState, 3);
            return TraversalStatus.Accept;
        }

        var path = state.Owner.Id.Path;
        if (path is "kelp" or "kelp_plant" or "seagrass" or "tall_seagrass")
        {
            if (state.Owner is BlockBehaviour behaviour)
            {
                foreach (var drop in behaviour.GetDrops(level, null, pos, state))
                    BlockBehaviour.PopResource(level, pos, drop);
            }
            level.SetBlock(pos, Blocks.AIR.DefaultBlockState, 3);
            return TraversalStatus.Accept;
        }
        return TraversalStatus.Skip;
    }

    //TraversalStatus result of processing one BFS node, maps to vanilla BlockPos.TraversalNodeStatus
    private enum TraversalStatus
    {
        Accept,
        Skip,
        Stop,
    }
}
