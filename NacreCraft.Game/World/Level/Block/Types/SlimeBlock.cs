using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//SlimeBlock slime block, maps to vanilla net.minecraft.world.level.block.SlimeBlock
//A transparent block with 0.8 friction and full bounce restitution; falling onto it deals no fall damage and walking on it slows the entity
public class SlimeBlock : HalfTransparentBlock
{
    public SlimeBlock(string name) : base(name) { }

    //DestroySpeed slime block uses the vanilla default destroyTime 0, making it break instantly, maps to the omitted strength call
    public override float DestroySpeed => 0.0f;

    //Friction slime surface friction 0.8, maps to vanilla friction(0.8f)
    public override float Friction => 0.8f;

    //BounceRestitution slime bounces everything back with full restitution, maps to vanilla bounceRestitution(1.0f)
    //Overrides the block restitution read by the entity move code when resolving collisions
    public override float BounceRestitution => 1.0f;

    //FallOn cancels fall damage unless the entity suppresses bouncing, maps to vanilla fallOn
    //The entity landing path dispatches this hook and settles the damage with a zero modifier
    public override void FallOn(ServerLevel level, BlockState state, BlockPos pos, NacreCraft.Registry.Entity entity,
        double fallDistance)
    {
        if (!entity.IsSuppressingBounce()) entity.CauseFallDamage(fallDistance, 0.0f);
    }

    //StepOn slows horizontal velocity while the entity is standing on the slime block, maps to vanilla stepOn
    public override void StepOn(ServerLevel level, BlockPos pos, BlockState state, NacreCraft.Registry.Entity entity)
    {
        var velocity = entity.Velocity;
        var absDeltaY = Math.Abs(velocity.Y);
        if (absDeltaY < 0.1 && !entity.IsSteppingCarefully())
        {
            var scale = 0.4 + absDeltaY * 0.2;
            entity.SetDeltaMovement(new Vec3(velocity.X * scale, velocity.Y, velocity.Z * scale));
        }
    }
}
