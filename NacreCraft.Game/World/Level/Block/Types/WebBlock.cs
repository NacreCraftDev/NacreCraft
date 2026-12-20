using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//WebBlock cobweb block, maps to vanilla net.minecraft.world.level.block.WebBlock
//Entities moving through it are slowed heavily; weaving makes them move at half speed instead
public class WebBlock : BlockBehaviour
{
    private readonly string _name;

    public WebBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //DestroySpeed cobweb hardness 4, maps to vanilla strength(4.0f)
    public override float DestroySpeed => 4.0f;

    //RequiresCorrectToolForDrops cobweb needs a sword or shears to drop, maps to vanilla requiresCorrectToolForDrops
    public override bool RequiresCorrectToolForDrops => true;

    //HasCollision cobweb does not collide with entities, maps to vanilla noCollision
    public override bool HasCollision => false;

    //PushReaction a piston destroys cobweb instead of pushing it, maps to vanilla pushReaction(DESTROY)
    public override NacreCraft.Registry.Enums.PushReaction PushReaction
        => NacreCraft.Registry.Enums.PushReaction.destroy;

    //OnEntityInside slows the entity caught in the web, maps to vanilla entityInside
    //Vanilla keeps the multiplier on the entity until its next move and clears fall distance; NC has no stuck-speed slot,
    //so the velocity is scaled in place and fall distance is reset here
    public override void OnEntityInside(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Entity? entity)
    {
        if (entity is null) return;
        var multiplier = entity is LivingEntity living && living.HasEffect(MobEffects.WEAVING)
            ? new Vec3(0.5, 0.25, 0.5)
            : new Vec3(0.25, 0.05, 0.25);
        entity.ResetFallDistance();
        var velocity = entity.Velocity;
        entity.SetDeltaMovement(new Vec3(
            velocity.X * multiplier.X,
            velocity.Y * multiplier.Y,
            velocity.Z * multiplier.Z));
    }
}
