using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//NetherrackBlock netherrack, maps to vanilla net.minecraft.world.level.block.NetherrackBlock
//Bone meal converts netherrack next to nylium into the matching nylium type, both types present picks one at random
public class NetherrackBlock : BlockBehaviour, BonemealableBlock
{
    private static readonly TagKey<RegBlock> NyliumTag =
        TagKey<RegBlock>.Create(Registries.BLOCK, Identifier.WithDefaultNamespace("nylium"));

    private readonly string _name;

    public NetherrackBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
    {
        var above = level.GetBlockState(pos.Offset(Direction.Up));
        if (above is not { } aboveState || !aboveState.Owner.PropagatesSkylightDown(aboveState)) return false;
        for (var dx = -1; dx <= 1; dx++)
        for (var dy = -1; dy <= 1; dy++)
        for (var dz = -1; dz <= 1; dz++)
        {
            var candidate = level.GetBlockState(pos.Offset(dx, dy, dz));
            if (candidate is { } candidateState && IsNylium(candidateState)) return true;
        }
        return false;
    }

    private static bool IsNylium(BlockState state)
        => state.Is(NyliumTag) || state.Owner.Id.Path is "crimson_nylium" or "warped_nylium";

    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        var foundRed = false;
        var foundBlue = false;
        for (var dx = -1; dx <= 1 && !(foundBlue && foundRed); dx++)
        for (var dy = -1; dy <= 1 && !(foundBlue && foundRed); dy++)
        for (var dz = -1; dz <= 1; dz++)
        {
            var candidate = level.GetBlockState(pos.Offset(dx, dy, dz));
            if (candidate is not { } candidateState) continue;
            if (candidateState.Owner.Id.Path == "warped_nylium") foundBlue = true;
            if (candidateState.Owner.Id.Path == "crimson_nylium") foundRed = true;
            if (foundBlue && foundRed) break;
        }
        if (foundBlue && foundRed)
            level.SetBlock(pos, random.NextBoolean() ? Blocks.GetState("warped_nylium") : Blocks.GetState("crimson_nylium"), BlockUpdateFlags.All);
        else if (foundBlue)
            level.SetBlock(pos, Blocks.GetState("warped_nylium"), BlockUpdateFlags.All);
        else if (foundRed)
            level.SetBlock(pos, Blocks.GetState("crimson_nylium"), BlockUpdateFlags.All);
    }

    public BonemealableBlock.Type GetType() => BonemealableBlock.Type.NeighborSpreader;
}
