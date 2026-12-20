using NacreCraft.Codec;
using NacreCraft.Game.Util;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Particle;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.Block;

//TintedParticleLeavesBlock, maps to vanilla net.minecraft.world.level.block.TintedParticleLeavesBlock
//Leaves that drop a tinted-leaves particle colored by the biome foliage color
public class TintedParticleLeavesBlock : LeavesBlock
{
    //CODEC tinted particle leaves codec carrying the leaf particle chance, maps to vanilla TintedParticleLeavesBlock.CODEC
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC =
        BlockCodecs.Wrap(RecordCodecBuilder.Of2<TintedParticleLeavesBlock, float, BlockPropertiesUnit>(
            BlockCodecs.FloatRange(0f, 1f).FieldOf("leaf_particle_chance")
                .ForGetter((TintedParticleLeavesBlock block) => block.LeafParticleChance),
            BlockCodecs.PropertiesField<TintedParticleLeavesBlock>(),
            (leafParticleChance, _) => new TintedParticleLeavesBlock("tinted_particle_leaves", leafParticleChance)));

    public TintedParticleLeavesBlock(string name) : base(name, 0.01f)
    {
    }

    public TintedParticleLeavesBlock(string name, float leafParticleChance)
        : base(name, leafParticleChance)
    {
    }

    //SpawnFallingLeavesParticle spawns a tinted-leaves particle using the biome leaf tint color
    //maps to vanilla spawnFallingLeavesParticle
    protected override void SpawnFallingLeavesParticle(ServerLevel level, BlockPos pos, RandomSource random)
    {
        var particle = CreateTintedLeavesParticle(GetLeafTintColor(level, pos));
        if (particle is not null) ParticleUtils.SpawnParticleBelow(level, pos, random, particle);
    }

    //GetLeafTintColor the leaf tint color at a position: the biome foliage color override when present, otherwise the
    //foliage colormap sampled with the biome temperature and downfall; maps to vanilla Level.getClientLeafTintColor
    protected virtual int GetLeafTintColor(ServerLevel level, BlockPos pos)
    {
        var biome = level.GetBiome(pos)?.Value;
        if (biome is null) return FoliageColor.FoliageDefault;
        if (biome.Effects.FoliageColor.IsPresent) return biome.Effects.FoliageColor.Get();
        return FoliageColor.Get(biome.Climate.Temperature, biome.Climate.Downfall);
    }
}
