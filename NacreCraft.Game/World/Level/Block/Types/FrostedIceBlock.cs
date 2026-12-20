using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//FrostedIceBlock frosted ice, maps to vanilla net.minecraft.world.level.block.FrostedIceBlock
//Ice that ages in stages when lit and melts away without enough neighboring frosted ice
public class FrostedIceBlock : IceBlock
{
    //MAX_AGE highest age before the block melts, maps to vanilla MAX_AGE
    public const int MaxAge = 3;

    //AGE current aging stage 0-3, maps to vanilla AGE
    public static readonly IntegerProperty Age = BlockStateProperties.Age3;

    private const int NeighborsToAge = 4;
    private const int NeighborsToMelt = 2;

    public FrostedIceBlock(string name) : base(name) { }

    //Properties states follow age in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["age"] = Age,
    };

    //Default state is age 0, maps to vanilla constructor
    protected override BlockState CreateDefaultState() => base.CreateDefaultState().SetValue(Age, 0);

    //RandomTicks frosted ice only ages through scheduled ticks, unlike plain ice it is not registered with random ticks
    public override bool RandomTicks => false;

    //OnPlace schedules the first aging tick 60-120 ticks out, maps to vanilla onPlace
    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
        => level.ScheduleTick(pos, this, Mth.NextInt(level.Random, 60, 120));

    //Tick ages and melts the ice based on brightness and neighbor count, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (random.NextInt(3) == 0 || FewerNeighboursThan(level, pos, NeighborsToAge))
        {
            var brightness = level.Dimension == LevelKeys.END.Identifier
                ? level.GetLightValue(LightLayer.Block, pos)
                : level.GetMaxLocalRawBrightness(pos);
            if (brightness > 11 - state.GetValue(Age) - state.GetLightDampening()
                && SlightlyMelt(state, level, pos))
            {
                foreach (var direction in Direction.Values)
                {
                    var neighborPos = pos.Offset(direction);
                    if (level.GetBlockState(neighborPos) is not { } neighbour) continue;
                    if (!neighbour.Is(this) || SlightlyMelt(neighbour, level, neighborPos)) continue;
                    level.ScheduleTick(neighborPos, this, Mth.NextInt(random, 20, 40));
                }
                return;
            }
        }
        level.ScheduleTick(pos, this, Mth.NextInt(random, 20, 40));
    }

    //SlightlyMelt advances the age or melts at the maximum age, maps to vanilla slightlyMelt
    //Returns true when the block melted, false when it only aged
    private bool SlightlyMelt(BlockState state, ServerLevel level, BlockPos pos)
    {
        var age = state.GetValue(Age);
        if (age < MaxAge)
        {
            level.SetBlock(pos, state.SetValue(Age, age + 1), 2);
            return false;
        }
        Melt(state, level, pos);
        return true;
    }

    //NeighborChanged melts the block when a frosted ice neighbor changes and too few neighbors remain, maps to vanilla neighborChanged
    public override void NeighborChanged(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Block changedBlock, bool movedByPiston)
    {
        if (changedBlock.DefaultBlockState.Is(this) && FewerNeighboursThan(level, pos, NeighborsToMelt))
            Melt(state, level, pos);
        base.NeighborChanged(level, pos, state, changedBlock, movedByPiston);
    }

    //FewerNeighboursThan whether fewer than limit neighbors are frosted ice, maps to vanilla fewerNeigboursThan
    private bool FewerNeighboursThan(ServerLevel level, BlockPos pos, int limit)
    {
        var result = 0;
        foreach (var direction in Direction.Values)
        {
            var neighborPos = pos.Offset(direction);
            if (level.GetBlockState(neighborPos) is { } neighbour && neighbour.Is(this))
                result++;
            if (result >= limit) return false;
        }
        return true;
    }

    //GetCloneItemStack frosted ice gives no item when picked, maps to vanilla getCloneItemStack
    //The pick-block path dispatches this hook through the block clone-stack lookup
    public override ItemStack GetCloneItemStack(BlockState state) => ItemStack.Empty;
}
