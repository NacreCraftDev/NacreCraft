using NacreCraft.Game.World.Particle;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.Block;

//MyceliumBlock mycelium, maps to vanilla net.minecraft.world.level.block.MyceliumBlock
//Spreads over dirt like grass and reverts to dirt when covered; emits mycelium particles above the block
public class MyceliumBlock : SpreadingSnowyBlock
{
    private readonly string _name;

    public MyceliumBlock(string name) : base(name, "dirt") => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (random.NextInt(10) != 0) return;
        level.SendParticles(ParticleTypes.Mycelium,
            new Vec3(pos.X + random.NextDouble(), pos.Y + 1.1, pos.Z + random.NextDouble()), 1);
    }
}
