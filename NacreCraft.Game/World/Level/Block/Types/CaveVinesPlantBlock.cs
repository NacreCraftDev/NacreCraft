using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//CaveVinesPlantBlock cave vines body, maps to vanilla net.minecraft.world.level.block.CaveVinesPlantBlock
//A hanging body segment carrying berries; bone meal turns berries on and a body turns into the head when its forward cell opens
public class CaveVinesPlantBlock : GrowingPlantBodyBlock, CaveVines, BonemealableBlock
{
    //BerryLightLevel light emitted while berries are present, maps to vanilla emission(14)
    private const int BerryLightLevel = 14;

    public CaveVinesPlantBlock(string name)
        : base(name, Direction.Down, CaveVines.SHAPE, false)
    {
    }

    //Properties states follow berries in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["berries"] = CaveVines.BERRIES,
    };

    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(CaveVines.BERRIES, false);

    //GetHeadBlock the cave vines head, maps to vanilla getHeadBlock
    protected override NacreCraft.Registry.Block GetHeadBlock() => Blocks.GetBlock("cave_vines");

    //UpdateHeadAfterConvertedFromBody carries berries when the body turns into the head, maps to vanilla override
    protected override BlockState UpdateHeadAfterConvertedFromBody(BlockState bodyState, BlockState headState)
        => headState.SetValue(CaveVines.BERRIES, bodyState.GetValue(CaveVines.BERRIES));

    //GetLightEmission berries emit light level 14, maps to vanilla lightLevel(CaveVines.emission(14))
    public override int GetLightEmission(BlockState state)
        => CaveVines.HasGlowBerries(state) ? BerryLightLevel : 0;

    //UseOn harvests berries with a bare hand, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face,
        InteractionHand hand)
    {
        if (!player.GetItemInHand(hand).IsEmpty()) return false;
        return CaveVines.Use(level, pos, state, player);
    }

    //IsValidBonemealTarget bone meal turns berries on, maps to vanilla override
    public new bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
        => !state.GetValue(CaveVines.BERRIES);

    //IsBonemealSuccess bone meal always succeeds when berries are missing, maps to vanilla override
    public new bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

    //PerformBonemeal sets berries on, maps to vanilla override
    public new void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        if (!state.GetValue(CaveVines.BERRIES))
            level.SetBlock(pos, state.SetValue(CaveVines.BERRIES, true), BlockUpdateFlags.Clients);
    }

    //Explicit BonemealableBlock mapping guarantees the berries behavior wins over the base growing body implementation
    bool BonemealableBlock.IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
        => IsValidBonemealTarget(level, pos, state);

    bool BonemealableBlock.IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        => IsBonemealSuccess(level, random, pos, state);

    void BonemealableBlock.PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        => PerformBonemeal(level, random, pos, state);
}
