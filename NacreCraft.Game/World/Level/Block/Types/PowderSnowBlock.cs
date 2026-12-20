using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;

namespace NacreCraft.Game.World.Level.Block;

//PowderSnowBlock powder snow, maps to vanilla net.minecraft.world.level.block.PowderSnowBlock
//Entities sink through it and freeze inside; leather boots and powder-snow-walkable mobs can walk on top
public class PowderSnowBlock : BlockBehaviour, BucketPickup
{
    private const float InBlockHorizontalSpeedMultiplier = 0.9f;
    private const float InBlockVerticalSpeedMultiplier = 1.5f;
    private const float NumBlocksToFallIntoBlock = 2.5f;
    private const double MinimumFallDistanceForSound = 4.0;
    private const double MinimumFallDistanceForBigSound = 7.0;

    //FALLING_COLLISION_SHAPE the shortened collision shape used while an entity is falling fast, maps to vanilla FALLING_COLLISION_SHAPE
    private static readonly VoxelShape FallingCollisionShape = Shapes.Box(0.0, 0.0, 0.0, 1.0, 0.9, 1.0);

    private readonly string _name;

    public PowderSnowBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //DestroySpeed powder snow hardness 0.25, maps to vanilla strength(0.25f)
    public override float DestroySpeed => 0.25f;

    //IsPathfindable every entity can path through powder snow, maps to vanilla isPathfindable
    public override bool IsPathfindable(BlockState state, PathComputationType type) => true;

    //GetCollisionShape only entities falling fast, falling blocks, or entities that can walk on powder snow from above get a collision shape
    //Maps to vanilla getCollisionShape
    public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context)
    {
        if (!context.IsPlacement && context is EntityCollisionContext entityContext
            && entityContext.GetEntity() is { } entity)
        {
            if (entity.FallDistance > NumBlocksToFallIntoBlock) return FallingCollisionShape;
            var isFallingBlock = entity is FallingBlockEntity;
            if (isFallingBlock
                || (CanEntityWalkOnPowderSnow(entity) && context.IsAbove(Shapes.Block(), pos, false)
                    && !context.IsDescending()))
                return base.GetCollisionShape(state, level, pos, context);
        }
        return Shapes.Empty();
    }

    //GetVisualShape powder snow renders no outline shape, maps to vanilla getVisualShape
    public override VoxelShape GetVisualShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context) => Shapes.Empty();

    //GetEntityInsideCollisionShape shapes the inside-block test; an empty collision shape falls back to a full block
    //The entity block-interaction loop dispatches this BlockBehaviour hook to shape the inside-block test
    public override VoxelShape GetEntityInsideCollisionShape(BlockState state, BlockGetter? level, BlockPos pos,
        NacreCraft.Registry.Entity entity)
    {
        var collisionShape = GetCollisionShape(state, level ?? EmptyBlockGetter.Instance, pos,
            CollisionContext.Of(entity));
        return collisionShape.IsEmpty ? Shapes.Block() : collisionShape;
    }

    //CanEntityWalkOnPowderSnow whether the entity can stand on top of powder snow, maps to vanilla canEntityWalkOnPowderSnow
    public static bool CanEntityWalkOnPowderSnow(NacreCraft.Registry.Entity entity)
    {
        if (entity.Type is { } type
            && BuiltInRegistries.ENTITY_TYPE.Get(EntityTypeTags.POWDER_SNOW_WALKABLE_MOBS)?.Contains(
                BuiltInRegistries.ENTITY_TYPE.WrapAsHolder(type)) == true)
            return true;
        if (entity is LivingEntity living)
        {
            var feet = living.GetItemBySlot(EquipmentSlot.FEET);
            return !feet.IsEmpty() && feet.GetItem().Id.Path == "leather_boots";
        }
        return false;
    }

    //OnEntityInside applies powder snow's inside effects, maps to vanilla entityInside
    //Non-living entities and entities whose feet cell is this block are stuck; all entities get frozen and extinguished
    public override void OnEntityInside(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Entity? entity)
    {
        if (entity is null) return;
        var inBlockState = level.GetBlockState(entity.BlockPosition());
        if (entity is not LivingEntity || (inBlockState is { } inBlock && inBlock.Is(state.Owner)))
        {
            //Vanilla makeStuckInBlock resets fall distance and stores a speed multiplier applied on the next move
            //NC has no stuck-speed slot on Entity, so the multiplier is applied to the velocity and fall distance is reset
            entity.ResetFallDistance();
            var velocity = entity.Velocity;
            entity.SetDeltaMovement(new Vec3(
                velocity.X * InBlockHorizontalSpeedMultiplier,
                velocity.Y * InBlockVerticalSpeedMultiplier,
                velocity.Z * InBlockHorizontalSpeedMultiplier));
        }

        //Burning entities destroy the powder snow when mob griefing allows it or a player is the cause, maps to the runBefore(EXTINGUISH) hook
        if (entity.IsOnFire
            && ((level.GameRules?.GetBool(GameRules.MobGriefing) ?? true) || entity is Player)
            && MayInteract(level, entity, pos))
        {
            level.BlockUpdateSink?.DestroyBlock(pos, false, BlockUpdateFlags.UpdateLimitDefault);
        }

        InsideBlockEffectType.FREEZE.ApplyEffect(entity);
        InsideBlockEffectType.EXTINGUISH.ApplyEffect(entity);
    }

    //FallOn plays the fall sound for a living entity falling more than four blocks into powder snow, maps to vanilla fallOn
    //The entity landing path dispatches this hook when the entity lands on the block
    public override void FallOn(ServerLevel level, BlockState state, BlockPos pos, NacreCraft.Registry.Entity entity,
        double fallDistance)
    {
        if (fallDistance < MinimumFallDistanceForSound || entity is not LivingEntity living) return;
        var sound = FallSound(living, fallDistance < MinimumFallDistanceForBigSound);
        living.PlaySound(sound, 1.0f, 1.0f);
    }

    //PickupBlock empties the powder snow into a bucket, maps to vanilla pickupBlock
    public ItemStack PickupBlock(LivingEntity? user, ServerLevel level, BlockPos pos, BlockState state)
    {
        level.SetBlock(pos, Blocks.AIR.DefaultBlockState, 11);
        level.LevelEvent(2001, pos, state.Id);
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("powder_snow_bucket"));
        return item is null
            ? ItemStack.Empty
            : new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
    }

    //GetPickupSound powder snow filling plays its own bucket sound, maps to vanilla getPickupSound
    public Optional<SoundEvent> GetPickupSound() => Optional<SoundEvent>.Of(SoundEvents.BucketFillPowderSnow);

    //FallSound builds the small or big fall sound matching the entity's sound class, maps to vanilla LivingEntity.getFallSounds
    private static SoundEvent FallSound(NacreCraft.Registry.Entity entity, bool small)
    {
        var prefix = entity is Player ? "player"
            : entity is NacreCraft.Game.World.Entity.Monster.Monster ? "hostile"
            : "generic";
        return new SoundEvent(Identifier.WithDefaultNamespace($"entity.{prefix}.{(small ? "small" : "big")}_fall"));
    }

    //MayInteract whether the entity may modify blocks at the position, maps to vanilla Entity.mayInteract
    private static bool MayInteract(ServerLevel level, NacreCraft.Registry.Entity entity, BlockPos pos)
    {
        if (!level.WorldBorder.IsWithinBounds(pos)) return false;
        if (entity is ServerPlayer serverPlayer) return !serverPlayer.GameType.IsBlockPlacingRestricted;
        if (entity is Player player)
            return !(NacreCraft.Game.World.Level.GameType.ById(player.GameMode)?.IsBlockPlacingRestricted ?? false);
        return true;
    }
}
