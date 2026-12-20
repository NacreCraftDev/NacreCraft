using NacreCraft.Game.World.Particle;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//WetSpongeBlock wet sponge block, maps to vanilla net.minecraft.world.level.block.WetSpongeBlock
//Placed in a dimension where water evaporates (the nether) it dries back into a sponge with smoke and sound
public class WetSpongeBlock : BlockBehaviour
{
    //WetSpongeDriesSound sound played when the wet sponge dries, maps to vanilla SoundEvents.WET_SPONGE_DRIES
    private static readonly SoundEvent WetSpongeDriesSound = new(Identifier.WithDefaultNamespace("block.wet_sponge.dries"));

    private readonly string _name;

    public WetSpongeBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //DestroySpeed wet sponge hardness 0.6, maps to vanilla strength(0.6f)
    public override float DestroySpeed => 0.6f;

    //OnPlace dries back into a sponge when water evaporates at this position, maps to vanilla onPlace
    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
    {
        if (!WaterEvaporates(level)) return;
        level.SetBlock(pos, Blocks.GetState("sponge"), 3);
        level.LevelEvent(LevelEvent.ParticlesWaterEvaporating, pos, 0);
        var pitch = (1.0f + level.Random.NextFloat() * 0.2f) * 0.7f;
        level.PlaySound(WetSpongeDriesSound, SoundSource.Blocks, pos, 1.0f, pitch);
    }

    //AnimateTick drips water particles from exposed faces, maps to vanilla animateTick
    //The block animation dispatch invokes this hook on the server and broadcasts the particles to clients
    public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        var direction = Direction.Values[random.NextInt(Direction.Values.Length)];
        if (direction == Direction.Up) return;
        var relativePos = pos.Offset(direction);
        var blockState = level.GetBlockState(relativePos);
        if (state.Owner.CanOcclude && blockState is { } neighbour
            && neighbour.Owner is BlockBehaviour behaviour
            && behaviour.IsFaceSturdy(level, relativePos, neighbour, direction.Opposite))
            return;

        double x = pos.X;
        double y = pos.Y;
        double z = pos.Z;
        if (direction == Direction.Down)
        {
            y -= 0.05;
            x += random.NextDouble();
            z += random.NextDouble();
        }
        else
        {
            y += random.NextDouble() * 0.8;
            if (direction.AxisValue == Direction.Axis.X)
            {
                z += random.NextDouble();
                x += direction == Direction.East ? 1.1 : 0.05;
            }
            else
            {
                x += random.NextDouble();
                z += direction == Direction.South ? 1.1 : 0.05;
            }
        }

        if (ParticleTypes.Find(Identifier.WithDefaultNamespace("dripping_water")) is SimpleParticleType particle)
            level.SendParticles(particle.Options, new Vec3(x, y, z), 1);
    }

    //WaterEvaporates whether water turns to steam in this dimension, maps to EnvironmentAttributes.WATER_EVAPORATES
    //NC has no environment attribute registry entry for it yet; vanilla sets it true for the nether only
    private static bool WaterEvaporates(ServerLevel level)
        => level.Dimension == LevelKeys.NETHER.Identifier;
}
