using NacreCraft.Game.World.Particle;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//CryingObsidianBlock crying obsidian block, maps to vanilla net.minecraft.world.level.block.CryingObsidianBlock
//A hard obsidian variant emitting light level 10 whose exposed faces drip obsidian tears
public class CryingObsidianBlock : BlockBehaviour
{
    private readonly string _name;

    public CryingObsidianBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //LightEmission crying obsidian emits light level 10, maps to vanilla lightLevel(state -> 10)
    public override int LightEmission => 10;

    //DestroySpeed crying obsidian hardness 50, maps to vanilla strength(50.0f, 1200.0f)
    public override float DestroySpeed => 50.0f;

    //RequiresCorrectToolForDrops crying obsidian needs a diamond pickaxe to drop, maps to vanilla requiresCorrectToolForDrops
    public override bool RequiresCorrectToolForDrops => true;

    //AnimateTick drips obsidian tears from exposed faces about one fifth of the time, maps to vanilla animateTick
    //The block animation dispatch invokes this hook on the server and broadcasts the particles to clients
    public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (random.NextInt(5) != 0) return;
        var direction = Direction.Values[random.NextInt(Direction.Values.Length)];
        if (direction == Direction.Up) return;
        var relativePos = pos.Offset(direction);
        var blockState = level.GetBlockState(relativePos);
        if (state.Owner.CanOcclude && blockState is { } neighbour
            && neighbour.Owner is BlockBehaviour behaviour
            && behaviour.IsFaceSturdy(level, relativePos, neighbour, direction.Opposite))
            return;

        var xOffset = direction.StepX == 0 ? random.NextDouble() : 0.5 + direction.StepX * 0.6;
        var yOffset = direction.StepY == 0 ? random.NextDouble() : 0.5 + direction.StepY * 0.6;
        var zOffset = direction.StepZ == 0 ? random.NextDouble() : 0.5 + direction.StepZ * 0.6;
        if (ParticleTypes.Find(Identifier.WithDefaultNamespace("dripping_obsidian_tear")) is SimpleParticleType particle)
        {
            level.SendParticles(particle.Options,
                new Vec3(pos.X + xOffset, pos.Y + yOffset, pos.Z + zOffset), 1);
        }
    }
}
