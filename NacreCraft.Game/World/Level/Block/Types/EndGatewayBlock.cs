using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level.Portal;
using NacreCraft.Game.World.Particle;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.Block;

//EndGatewayBlock end gateway, maps to vanilla net.minecraft.world.level.block.EndGatewayBlock
//An invisible unbreakable portal block that teleports entities to a cached or generated exit in the end with a forty tick cooldown
public class EndGatewayBlock : BaseEntityBlock, Portal
{
    private const double ParticleRadius = 0.5;

    //Particle velocity spread factor, maps to vanilla 0.5 * random double in animateTick
    private const double ParticleSpread = 0.5;

    public EndGatewayBlock(string name) : base(name) { }

    //Vanilla end gateway properties: no collision, light 15, unbreakable, blocks pistons, no loot table
    public override bool HasCollision => false;
    public override int LightEmission => 15;
    public override float DestroySpeed => -1f;
    public override bool RequiresCorrectToolForDrops => false;
    public override NacreCraft.Registry.Enums.PushReaction PushReaction
        => NacreCraft.Registry.Enums.PushReaction.block;

    //NewBlockEntity creates the gateway block entity, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new TheEndGatewayBlockEntity(pos, state);

    //AnimateTick emits portal particles around the gateway, maps to vanilla animateTick
    public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (level.GetBlockEntity<TheEndGatewayBlockEntity>(pos) is not { } gateway) return;
        var particleCount = gateway.GetParticleAmount();
        if (particleCount <= 0) return;
        if (ParticleTypes.Find(Identifier.WithDefaultNamespace("portal")) is not SimpleParticleType particle) return;
        for (var i = 0; i < particleCount; i++)
        {
            var x = pos.X + random.NextDouble();
            var y = pos.Y + random.NextDouble();
            var z = pos.Z + random.NextDouble();
            var xa = (random.NextDouble() - 0.5) * ParticleSpread;
            var ya = (random.NextDouble() - 0.5) * ParticleSpread;
            var za = (random.NextDouble() - 0.5) * ParticleSpread;
            var flip = random.NextInt(2) * 2 - 1;
            if (random.NextBoolean())
            {
                z = pos.Z + 0.5 + 0.25 * flip;
                za = random.NextFloat() * 2.0f * flip;
            }
            else
            {
                x = pos.X + 0.5 + 0.25 * flip;
                xa = random.NextFloat() * 2.0f * flip;
            }
            _ = ya;
            level.SendParticles(particle.Options, new Vec3(x, y, z), new Vec3(xa, ya, za), 0.0f, 1);
        }
    }

    //GetCloneItemStack the gateway has no item form, maps to vanilla getCloneItemStack
    public override NacreCraft.Game.World.Items.ItemStack GetCloneItemStack(BlockState state)
        => NacreCraft.Game.World.Items.ItemStack.Empty;

    //GetRenderShape the gateway block is invisible, maps to vanilla getRenderShape
    public override RenderShape GetRenderShape(BlockState state) => RenderShape.INVISIBLE;

    //OnEntityInside enters entities into the portal or teleports them through the gateway when it is not cooling down
    //Maps to vanilla EndGatewayBlock.entityInside together with the one-tick Entity.handlePortal transition (portal time is zero for gateways)
    public override void OnEntityInside(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Entity? entity)
    {
        if (entity is null || !CanUsePortal(entity)) return;
        if (level.GetBlockEntity<TheEndGatewayBlockEntity>(pos) is not { } gateway || gateway.IsCoolingDown()) return;
        TheEndGatewayBlockEntity.TriggerCooldown(level, pos, state, gateway);
        var transition = GetPortalDestination(level, entity, pos);
        if (transition is null) return;
        ApplyTeleportTransition(level, entity, transition);
    }

    //CanUsePortal live entities that are not riding another entity can use the gateway, maps to vanilla Entity.canUsePortal(false)
    private static bool CanUsePortal(NacreCraft.Registry.Entity entity)
        => entity.IsAlive() && !entity.IsPassenger;

    //ApplyTeleportTransition moves the entity to the transition destination and runs its post action
    private static void ApplyTeleportTransition(ServerLevel level, NacreCraft.Registry.Entity entity,
        TeleportTransition transition)
    {
        if (entity is ServerPlayer player && ReferenceEquals(player.Level, level))
        {
            player.TeleportTo(transition.Position, transition.YRot, transition.XRot);
            player.Velocity = transition.DeltaMovement;
        }
        else
        {
            entity.SetPos(transition.Position, transition.YRot, transition.XRot);
            entity.Velocity = transition.DeltaMovement;
        }
        transition.PostTeleportTransition(entity);
    }

    //GetPortalDestination builds the teleport transition to the exit position cached by the gateway block entity
    //Maps to vanilla EndGatewayBlock.getPortalDestination
    public TeleportTransition? GetPortalDestination(ServerLevel currentLevel, NacreCraft.Registry.Entity entity,
        BlockPos portalEntryPos)
    {
        if (currentLevel.GetBlockEntity<TheEndGatewayBlockEntity>(portalEntryPos) is not { } gateway) return null;
        var teleportPosition = gateway.GetPortalPosition(currentLevel, portalEntryPos);
        if (teleportPosition is null) return null;
        if (entity is ThrownEnderpearl)
            return new TeleportTransition(currentLevel, teleportPosition.Value, Vec3.Zero, 0f, 0f,
                PostTeleportTransitions.PlacePortalTicket);
        return new TeleportTransition(currentLevel, teleportPosition.Value, Vec3.Zero, 0f, 0f,
            RelativeFlags.Union(RelativeFlags.Delta, RelativeFlags.Rotation),
            PostTeleportTransitions.PlacePortalTicket);
    }
}
