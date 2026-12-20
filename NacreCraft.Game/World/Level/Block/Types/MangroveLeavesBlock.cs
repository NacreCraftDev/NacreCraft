using NacreCraft.Codec;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//MangroveLeavesBlock, maps to vanilla net.minecraft.world.level.block.MangroveLeavesBlock
//Mangrove leaves use the tinted leaf particle and can be bone-mealed into a hanging mangrove propagule below when
//the cell underneath is air
public class MangroveLeavesBlock : TintedParticleLeavesBlock, BonemealableBlock
{
    //CODEC mangrove leaves codec carrying the leaf particle chance, maps to vanilla MangroveLeavesBlock.CODEC
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC =
        BlockCodecs.Wrap(RecordCodecBuilder.Of2<MangroveLeavesBlock, float, BlockPropertiesUnit>(
            BlockCodecs.FloatRange(0f, 1f).FieldOf("leaf_particle_chance")
                .ForGetter((MangroveLeavesBlock block) => block.LeafParticleChance),
            BlockCodecs.PropertiesField<MangroveLeavesBlock>(),
            (leafParticleChance, _) => new MangroveLeavesBlock("mangrove_leaves", leafParticleChance)));

    //PropaguleAge propagule age 0-4, maps to vanilla MangrovePropaguleBlock.AGE
    private static readonly IntegerProperty PropaguleAge = new("age", 0, 4);

    //PropaguleHanging whether the propagule hangs under leaves, maps to vanilla MangrovePropaguleBlock.HANGING
    private static readonly BooleanProperty PropaguleHanging = BlockStateProperties.Hanging;

    public MangroveLeavesBlock(string name) : base(name, 0.01f)
    {
    }

    public MangroveLeavesBlock(string name, float leafParticleChance)
        : base(name, leafParticleChance)
    {
    }

    //IsValidBonemealTarget bone meal works when the cell below is air, maps to vanilla isValidBonemealTarget
    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
        => level.GetBlockState(pos.Offset(Direction.Down)) is { IsAir: true };

    //IsBonemealSuccess bone meal always succeeds when the target is valid, maps to vanilla isBonemealSuccess
    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

    //PerformBonemeal places a fresh hanging mangrove propagule below, maps to vanilla performBonemeal
    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        => level.SetBlock(pos.Offset(Direction.Down), CreateNewHangingPropagule(), BlockUpdateFlags.Clients);

    //GetParticlePos bone meal particles spawn at the cell below, maps to vanilla getParticlePos
    public BlockPos GetParticlePos(BlockPos pos) => pos.Offset(Direction.Down);

    //CreateNewHangingPropagule the hanging propagule state with age zero, maps to vanilla
    //MangrovePropaguleBlock.createNewHangingPropagule
    private static BlockState CreateNewHangingPropagule()
        => Blocks.GetState("mangrove_propagule")
            .TrySetValue(PropaguleAge, 0)
            .TrySetValue(PropaguleHanging, true);
}
