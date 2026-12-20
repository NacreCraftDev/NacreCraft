using NacreCraft.Game.Util;
using NacreCraft.Game.World.Particle;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.Block;

//UntintedParticleLeavesBlock, maps to vanilla net.minecraft.world.level.block.UntintedParticleLeavesBlock
//Leaves that drop an un-tinted falling leaf particle; the concrete particle follows the block name for the vanilla
//cherry/pale oak leaves, while azalea-family leaves use the fixed tinted-leaves color
public class UntintedParticleLeavesBlock : LeavesBlock
{
    private readonly ParticleOptions? _leafParticle;

    public UntintedParticleLeavesBlock(string name) : base(name, DefaultChanceFor(name))
    {
    }

    public UntintedParticleLeavesBlock(string name, float leafParticleChance)
        : base(name, leafParticleChance)
    {
    }

    public UntintedParticleLeavesBlock(string name, ParticleOptions? leafParticle, float leafParticleChance)
        : base(name, leafParticleChance)
        => _leafParticle = leafParticle;

    //SpawnFallingLeavesParticle spawns this variant's falling leaf particle, maps to vanilla spawnFallingLeavesParticle
    protected override void SpawnFallingLeavesParticle(ServerLevel level, BlockPos pos, RandomSource random)
    {
        var particle = ResolveParticle();
        if (particle is not null) ParticleUtils.SpawnParticleBelow(level, pos, random, particle);
    }

    //ResolveParticle the configured particle, or the vanilla default derived from the block name
    private ParticleOptions? ResolveParticle()
    {
        if (_leafParticle is not null) return _leafParticle;
        if (BlockName is "cherry_leaves" or "pale_oak_leaves")
            return ParticleTypes.Find(Identifier.WithDefaultNamespace(BlockName)) is SimpleParticleType simple
                ? simple.Options
                : null;
        if (ParticleTypes.Find(Identifier.WithDefaultNamespace("tinted_leaves")) is ColorParticleType tinted)
            return new ColorParticleOption(tinted, -9399763);
        return null;
    }

    //DefaultChanceFor the vanilla leaf_particle_chance for the named leaf blocks
    private static float DefaultChanceFor(string name) => name switch
    {
        "cherry_leaves" => 0.1f,
        "pale_oak_leaves" => 0.02f,
        _ => 0.01f,
    };
}
