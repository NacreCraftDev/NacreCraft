using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//AmethystBlock amethyst block, maps to vanilla net.minecraft.world.level.block.AmethystBlock
//A chime-emitting block that plays the amethyst chime when struck by a projectile
public class AmethystBlock : BlockBehaviour
{
    //Vanilla amethyst chime sound id is not yet in SoundEvents, so this local constant carries the same id
    private static readonly SoundEvent AmethystBlockChime = new(Identifier.WithDefaultNamespace("block.amethyst_block.chime"));

    private readonly string _name;

    public AmethystBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Amethyst blocks have hardness 1.5 and need the correct tool, maps to vanilla registration properties
    public override float DestroySpeed => 1.5f;
    public override bool RequiresCorrectToolForDrops => true;

    //OnProjectileHit plays the amethyst chime at a random pitch when a projectile strikes the block, maps to vanilla onProjectileHit
    public override void OnProjectileHit(ServerLevel level, BlockState state, BlockHitResult hit, Projectile projectile)
        => level.PlaySound(AmethystBlockChime, SoundSource.Blocks, hit.BlockPos, 1f,
            0.5f + level.Random.NextFloat() * 1.2f);
}
