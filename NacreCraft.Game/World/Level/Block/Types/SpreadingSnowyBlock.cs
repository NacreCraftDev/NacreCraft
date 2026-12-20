using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//SpreadingSnowyBlock spreading snowy block base, maps to vanilla net.minecraft.world.level.block.SpreadingSnowyBlock
//Randomly turns back into its base block when covered, otherwise spreads to matching base blocks nearby
public class SpreadingSnowyBlock : SnowyBlock
{
    private readonly string _name;
    private readonly string _baseBlockPath;

    public SpreadingSnowyBlock(string name) : this(name, "dirt") { }

    public SpreadingSnowyBlock(string name, string baseBlockPath) : base(name)
    {
        _name = name;
        _baseBlockPath = baseBlockPath;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    public override bool RandomTicks => true;

    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        var baseBlock = Blocks.GetBlock(_baseBlockPath);
        if (baseBlock is null || baseBlock.IsAir) return;
        if (!CanStayAlive(state, level, pos))
        {
            level.SetBlock(pos, baseBlock.DefaultBlockState, 3);
            return;
        }
        if (level.GetMaxLocalRawBrightness(pos.Offset(Direction.Up)) < 9) return;

        var defaultBlockState = DefaultBlockState;
        for (var i = 0; i < 4; i++)
        {
            var testPos = pos.Offset(random.NextInt(3) - 1, random.NextInt(5) - 3, random.NextInt(3) - 1);
            var testState = level.GetBlockState(testPos);
            if (testState is not { } current || !ReferenceEquals(current.Owner, baseBlock)
                || !CanPropagate(defaultBlockState, level, testPos))
                continue;
            var aboveState = level.GetBlockState(testPos.Offset(Direction.Up)) ?? Blocks.AIR.DefaultBlockState;
            var newState = defaultBlockState;
            if (newState.HasProperty(Snowy)) newState = newState.SetValue(Snowy, IsSnowySetting(aboveState));
            level.SetBlock(testPos, newState, 3);
        }
    }

    //CanStayAlive whether the block above lets the snowy block survive, maps to vanilla SpreadingSnowyBlock.canStayAlive
    private static bool CanStayAlive(BlockState state, ServerLevel level, BlockPos pos)
    {
        var above = pos.Offset(Direction.Up);
        var aboveState = level.GetBlockState(above) ?? Blocks.AIR.DefaultBlockState;
        if (aboveState.Owner.Id.Path == "snow"
            && aboveState.HasProperty(BlockStateProperties.Layers)
            && aboveState.GetValue(BlockStateProperties.Layers) == 1)
            return true;
        if (aboveState.FluidState.IsFull) return false;
        var dampening = GetLightDampeningInto(state, aboveState, Direction.Up, aboveState.GetLightDampening());
        return dampening < 15;
    }

    //CanPropagate whether the snowy block can spread into the position, maps to vanilla SpreadingSnowyBlock.canPropagate
    private static bool CanPropagate(BlockState state, ServerLevel level, BlockPos pos)
    {
        var above = pos.Offset(Direction.Up);
        return CanStayAlive(state, level, pos) && !level.GetFluidState(above).IsWater;
    }

    //GetLightDampeningInto mirrors vanilla LightEngine.getLightDampeningInto, which the shared light engine does not expose yet
    private static int GetLightDampeningInto(BlockState fromState, BlockState toState, Direction direction,
        int simpleOpacity)
    {
        var fromEmpty = IsEmptyLightShape(fromState);
        var toEmpty = IsEmptyLightShape(toState);
        if (fromEmpty && toEmpty) return simpleOpacity;
        var fromShape = fromEmpty ? Shapes.Empty() : fromState.Owner.GetOcclusionShape(fromState);
        var toShape = toEmpty ? Shapes.Empty() : toState.Owner.GetOcclusionShape(toState);
        if (Shapes.MergedFaceOccludes(fromShape, toShape, direction)) return 16;
        return simpleOpacity;
    }

    private static bool IsEmptyLightShape(BlockState state)
        => !state.Owner.CanOcclude || !state.Owner.UseShapeForLightOcclusion;
}
