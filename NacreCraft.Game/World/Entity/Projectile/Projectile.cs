using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
//Direction exists in both Primitives and Registry.Enums, projectile geometry always uses the former
using Direction = NacreCraft.Primitives.Direction;
//Util also has a Random namespace and using it directly would clash with System.Random, so only Mth is imported
using Mth = NacreCraft.Util.Mth;

namespace NacreCraft.Game.World.Entity;

//ProjectileHitType projectile hit type, maps to vanilla HitResult.Type
public enum ProjectileHitType
{
    miss,
    block,
    entity,
}

//ProjectileHitResult projectile hit result, maps to vanilla HitResult
//Entity is non-null on an entity hit; on a miss or block hit Location is the end of the movement
public readonly record struct ProjectileHitResult(
    ProjectileHitType Type,
    Vec3 Location,
    NacreCraft.Registry.Entity? Entity,
    BlockPos BlockPos,
    Direction Direction)
{
    //Miss no hit, the position is the end of the movement
    public static ProjectileHitResult Miss(Vec3 location)
        => new(ProjectileHitType.miss, location, null, BlockPos.Zero, Direction.Up);

    //BlockHit block hit with only the hit point, the block position is derived from it, a fallback when there is no precise ray
    public static ProjectileHitResult BlockHit(Vec3 location)
        => new(ProjectileHitType.block, location, null,
            new BlockPos(Mth.Floor(location.X), Mth.Floor(location.Y), Mth.Floor(location.Z)), Direction.Up);

    //FromBlockHit converts a block ray result into a hit result, carrying the hit block and entered face
    public static ProjectileHitResult FromBlockHit(BlockHitResult hit)
        => new(ProjectileHitType.block, hit.Location, null, hit.BlockPos, hit.Direction);

    //EntityHit entity hit
    public static ProjectileHitResult EntityHit(Vec3 location, NacreCraft.Registry.Entity entity)
        => new(ProjectileHitType.entity, location, entity, BlockPos.Zero, Direction.Up);

    //ToBlockHitResult restores it into a ray hit result for block callbacks
    public BlockHitResult ToBlockHitResult() => new(BlockPos, Direction, Location, false);
}

//ProjectileUtil projectile hit detection utilities, maps to vanilla net.minecraft.world.entity.projectile.ProjectileUtil
//Block hits use a server-side block ray for the precise hit point and entity hits intersect the movement segment with bounding boxes, the nearer one wins
public static class ProjectileUtil
{
    //InflateAmount bounding box inflation for entity hit tests, maps to vanilla 0.3
    private const double InflateAmount = 0.3;

    //GetHitResult returns the nearest hit along this tick's movement segment, maps to vanilla getHitResultOnMoveVector
    public static ProjectileHitResult GetHitResult(Projectile projectile)
    {
        var from = projectile.Pos;
        var to = from.Add(projectile.Velocity);
        if (projectile.Level is not ServerLevel level) return ProjectileHitResult.Miss(to);
        var blockResult = ServerBlockRaycast.Clip(level, from, to) is { } blockHit
            ? ProjectileHitResult.FromBlockHit(blockHit)
            : ProjectileHitResult.Miss(to);
        var entityResult = GetEntityHit(projectile);
        if (entityResult.Type != ProjectileHitType.entity) return blockResult;
        if (blockResult.Type != ProjectileHitType.block) return entityResult;
        return from.DistanceToSqr(entityResult.Location) <= from.DistanceToSqr(blockResult.Location)
            ? entityResult
            : blockResult;
    }

    //GetEntityHit returns the nearest entity hit on the movement segment, a miss gives Miss (end of movement)
    public static ProjectileHitResult GetEntityHit(Projectile projectile)
    {
        var from = projectile.Pos;
        var to = from.Add(projectile.Velocity);
        if (projectile.Level is not ServerLevel level) return ProjectileHitResult.Miss(to);
        //The search area is the region swept by the whole movement expanded by one block, maps to vanilla expandTowards(movement).inflate(1.0)
        var search = projectile.BoundingBox.ExpandTowards(projectile.Velocity).Inflate(1.0, 1.0, 1.0);
        var result = ProjectileHitResult.Miss(to);
        var closest = double.MaxValue;
        foreach (var candidate in level.EntitiesInBox(search))
        {
            if (!projectile.CanHitEntity(candidate)) continue;
            var box = candidate.BoundingBox.Inflate(InflateAmount, InflateAmount, InflateAmount);
            if (AABB.Clip(new[] { box }, from, to, BlockPos.Zero) is not { } hit) continue;
            var distance = from.DistanceToSqr(hit.Location);
            if (distance >= closest) continue;
            closest = distance;
            result = ProjectileHitResult.EntityHit(hit.Location, candidate);
        }
        return result;
    }

    //DEFAULT_ENTITY_HIT_RESULT_MARGIN default entity hit box inflation, maps to vanilla 0.3
    public const float DEFAULT_ENTITY_HIT_RESULT_MARGIN = 0.3f;

    //GetHitResultOnMoveVector nearest hit along the entity's movement vector, maps to vanilla getHitResultOnMoveVector
    public static ProjectileHitResult GetHitResultOnMoveVector(Projectile source)
        => GetHitResult(source);

    public static ProjectileHitResult GetHitResultOnMoveVector(Projectile source,
        Predicate<NacreCraft.Registry.Entity>? matching)
        => GetHitResultBetween(source, source.Pos, source.Pos.Add(source.Velocity), matching, ComputeMargin(source));

    public static ProjectileHitResult GetHitResultOnMoveVector(Projectile source,
        Predicate<NacreCraft.Registry.Entity>? matching, bool collider)
        => GetHitResultOnMoveVector(source, matching);

    //GetHitResultOnViewVector nearest hit along the view ray up to distance, maps to vanilla getHitResultOnViewVector
    public static ProjectileHitResult GetHitResultOnViewVector(Projectile source,
        Predicate<NacreCraft.Registry.Entity>? matching, double distance)
    {
        var from = source.GetEyePosition();
        var to = from.Add(source.GetViewVector(0.0f).Multiply(distance));
        return GetHitResultBetween(source, from, to, matching, 0.0f);
    }

    private static ProjectileHitResult GetHitResultBetween(NacreCraft.Registry.Entity source, Vec3 from, Vec3 to,
        Predicate<NacreCraft.Registry.Entity>? matching, float entityMargin)
    {
        if (source.Level is not ServerLevel level) return ProjectileHitResult.Miss(to);
        var blockResult = ServerBlockRaycast.Clip(level, from, to) is { } blockHit
            ? ProjectileHitResult.FromBlockHit(blockHit)
            : ProjectileHitResult.Miss(to);
        var search = source.BoundingBox.ExpandTowards(to.Subtract(from)).Inflate(1.0, 1.0, 1.0);
        var entityHit = GetEntityHitResult(level, source, from, to, search, matching, entityMargin);
        if (entityHit is null) return blockResult;
        if (blockResult.Type != ProjectileHitType.block) return entityHit.Value;
        return from.DistanceToSqr(entityHit.Value.Location) <= from.DistanceToSqr(blockResult.Location)
            ? entityHit.Value
            : blockResult;
    }

    //GetEntityHitResult nearest entity hit along the segment within the search area, null when nothing is hit
    public static ProjectileHitResult? GetEntityHitResult(ServerLevel level, NacreCraft.Registry.Entity source,
        Vec3 from, Vec3 to, AABB targetSearchArea, Predicate<NacreCraft.Registry.Entity>? matching)
        => GetEntityHitResult(level, source, from, to, targetSearchArea, matching, ComputeMargin(source));

    public static ProjectileHitResult? GetEntityHitResult(ServerLevel level, NacreCraft.Registry.Entity source,
        Vec3 from, Vec3 to, AABB targetSearchArea, Predicate<NacreCraft.Registry.Entity>? matching,
        float entityMargin)
    {
        var nearest = double.MaxValue;
        ProjectileHitResult? hitResult = null;
        foreach (var entity in level.GetEntitiesOfClass<NacreCraft.Registry.Entity>(targetSearchArea))
        {
            if (ReferenceEquals(entity, source)) continue;
            if (matching is not null && !matching(entity)) continue;
            var box = entity.BoundingBox.Inflate(entityMargin, entityMargin, entityMargin);
            if (AABB.Clip(new[] { box }, from, to, BlockPos.Zero) is not { } hit) continue;
            var distance = from.DistanceToSqr(hit.Location);
            if (distance >= nearest) continue;
            nearest = distance;
            hitResult = ProjectileHitResult.EntityHit(hit.Location, entity);
        }
        return hitResult;
    }

    //GetEntityHitResult overload excluding one entity and honoring a maximum distance, maps to vanilla getEntityHitResult
    public static ProjectileHitResult? GetEntityHitResult(NacreCraft.Registry.Entity except, Vec3 from, Vec3 to,
        AABB box, Predicate<NacreCraft.Registry.Entity>? matching, double maxValue)
    {
        if (except.Level is not ServerLevel level) return null;
        var nearest = maxValue;
        ProjectileHitResult? hitResult = null;
        foreach (var entity in level.GetEntitiesOfClass<NacreCraft.Registry.Entity>(box))
        {
            if (ReferenceEquals(entity, except)) continue;
            if (matching is not null && !matching(entity)) continue;
            var entityBox = entity.BoundingBox.Inflate(ComputeMargin(entity), ComputeMargin(entity), ComputeMargin(entity));
            if (AABB.Clip(new[] { entityBox }, from, to, BlockPos.Zero) is not { } hit) continue;
            var distance = from.DistanceToSqr(hit.Location);
            if (distance >= nearest) continue;
            nearest = distance;
            hitResult = ProjectileHitResult.EntityHit(hit.Location, entity);
        }
        return hitResult;
    }

    //ComputeMargin entity hit margin based on entity age, maps to vanilla computeMargin
    public static float ComputeMargin(NacreCraft.Registry.Entity source)
        => Math.Max(0.0f, Math.Min(DEFAULT_ENTITY_HIT_RESULT_MARGIN, (source.TickCount - 2) / 20.0f));

    //GetManyEntityHitResult every entity hit along the segment, maps to vanilla getManyEntityHitResult
    public static List<ProjectileHitResult> GetManyEntityHitResult(ServerLevel level,
        NacreCraft.Registry.Entity source, Vec3 from, Vec3 to, AABB targetSearchArea,
        Predicate<NacreCraft.Registry.Entity>? matching, bool includeFromEntity)
        => GetManyEntityHitResult(level, source, from, to, targetSearchArea, matching, ComputeMargin(source), true);

    public static List<ProjectileHitResult> GetManyEntityHitResult(ServerLevel level,
        NacreCraft.Registry.Entity source, Vec3 from, Vec3 to, AABB targetSearchArea,
        Predicate<NacreCraft.Registry.Entity>? matching, float entityMargin, bool includeFromEntity)
    {
        var collector = new List<ProjectileHitResult>();
        foreach (var entity in level.GetEntitiesOfClass<NacreCraft.Registry.Entity>(targetSearchArea))
        {
            if (ReferenceEquals(entity, source)) continue;
            if (matching is not null && !matching(entity)) continue;
            var entityBox = entity.BoundingBox;
            if (includeFromEntity && entityBox.Contains(from))
            {
                collector.Add(ProjectileHitResult.EntityHit(from, entity));
                continue;
            }
            if (AABB.Clip(new[] { entityBox }, from, to, BlockPos.Zero) is { } exactHit)
            {
                collector.Add(ProjectileHitResult.EntityHit(exactHit.Location, entity));
                continue;
            }
            if (entityMargin <= 0.0f) continue;
            var inflated = entityBox.Inflate(entityMargin, entityMargin, entityMargin);
            if (AABB.Clip(new[] { inflated }, from, to, BlockPos.Zero) is not { } outsideHit) continue;
            var center = entityBox.Min.Add(entityBox.Max).Multiply(0.5);
            if (ServerBlockRaycast.Clip(level, outsideHit.Location, center) is { } blockHit)
                center = blockHit.Location;
            if (AABB.Clip(new[] { entityBox }, outsideHit.Location, center, BlockPos.Zero) is { } surfaceHit)
                collector.Add(ProjectileHitResult.EntityHit(surfaceHit.Location, entity));
        }
        return collector;
    }

    //RotateTowardsMovement turns the projectile toward its velocity, maps to vanilla rotateTowardsMovement
    public static void RotateTowardsMovement(NacreCraft.Registry.Entity projectile, float rotationSpeed)
    {
        var movement = projectile.Velocity;
        if (movement.LengthSqr() == 0.0) return;
        var horizontal = Math.Sqrt(movement.X * movement.X + movement.Z * movement.Z);
        var targetYRot = (float)(Math.Atan2(movement.Z, movement.X) * (180.0 / Math.PI)) + 90.0f;
        var targetXRot = (float)(Math.Atan2(horizontal, movement.Y) * (180.0 / Math.PI)) - 90.0f;
        projectile.SetRot(Mth.Lerp(rotationSpeed, projectile.YRot, targetYRot),
            Mth.Lerp(rotationSpeed, projectile.XRot, targetXRot));
    }

    //GetWeaponHoldingHand the hand holding the weapon item, maps to vanilla getWeaponHoldingHand
    public static InteractionHand GetWeaponHoldingHand(LivingEntity mob, Item weaponItem)
        => ReferenceEquals(mob.MainHandItem.GetItem(), weaponItem) || mob.MainHandItem.GetItem().Id == weaponItem.Id
            ? InteractionHand.MainHand
            : InteractionHand.OffHand;

    //GetMobArrow builds the arrow a mob fires, maps to vanilla getMobArrow
    public static AbstractArrow GetMobArrow(LivingEntity mob, ItemStack projectile, float power,
        ItemStack firedFromWeapon)
    {
        AbstractArrow arrow;
        if (projectile.GetItem() is SpectralArrowItem)
        {
            arrow = new SpectralArrow(EntityTypes.SPECTRAL_ARROW);
        }
        else
        {
            arrow = new Arrow(EntityTypes.ARROW);
            if (projectile.Get<object>(DataComponents.POTION_CONTENTS) is PotionContents contents)
            {
                foreach (var effect in contents.GetAllEffects())
                    arrow.AddEffect(new MobEffectInstance(effect));
            }
        }
        arrow.SetOwner(mob);
        arrow.Pos = mob.Pos;
        arrow.SetBaseDamageFromMob(power);
        return arrow;
    }
}

//Projectile projectile base class, maps to vanilla net.minecraft.world.entity.projectile.Projectile
//Holds the owner identity and the launch direction computation, hit dispatch is left to subclasses
//Deflection asks the struck entity how it reacts and rewrites ownership like vanilla
public abstract class Projectile : NacreCraft.Registry.Entity, TraceableEntity
{
    private readonly EntityType<object> _type;
    //_leftOwner whether it has left the overlap with its owner, it does not collide with the owner while overlapping, maps to vanilla leftOwner
    private bool _leftOwner;
    private bool _leftOwnerChecked;
    private readonly NacreCraft.Util.Random.RandomSource _random = NacreCraft.Util.Random.RandomSource.Create();
    private NacreCraft.Registry.Entity? _lastDeflectedBy;

    protected NacreCraft.Util.Random.RandomSource ProjectileRandom => _random;

    protected Projectile(EntityType<object> type) => _type = type;

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    //OwnerUuid the owner, hit tests must let the owner through, maps to vanilla owner
    public Guid? OwnerUuid { get; private set; }

    //SetOwner records the owner
    public void SetOwner(Guid? ownerUuid) => OwnerUuid = ownerUuid;

    public void SetOwner(NacreCraft.Registry.Entity? owner) => OwnerUuid = owner?.Uuid;

    //GetOwnerEntity resolves the owner reference against the current level, maps to vanilla Projectile.getOwner
    public NacreCraft.Registry.Entity? GetOwnerEntity()
    {
        if (OwnerUuid is not { } ownerUuid) return null;
        return Level is ServerLevel level ? level.GetEntity(ownerUuid) : null;
    }

    //TraceableEntity.GetOwner exposes the projectile owner to entity predicates and execute on relations
    NacreCraft.Registry.Entity? TraceableEntity.GetOwner() => GetOwnerEntity();

    //LeftOwner whether it has left the overlap with its owner
    public bool LeftOwner => _leftOwner;

    //Shoot shoots along the direction components, maps to vanilla Projectile.shoot
    //pow is the initial speed and uncertainty is the spread
    public virtual void Shoot(double xd, double yd, double zd, float pow, float uncertainty)
    {
        var movement = GetMovementToShoot(xd, yd, zd, pow, uncertainty);
        Velocity = movement;
        var horizontal = Math.Sqrt(movement.X * movement.X + movement.Z * movement.Z);
        YRot = (float)(Math.Atan2(movement.X, movement.Z) * (180.0 / Math.PI));
        XRot = (float)(Math.Atan2(movement.Y, horizontal) * (180.0 / Math.PI));
    }

    //GetMovementToShoot normalizes the direction, adds triangle-distributed spread and scales by the speed, maps to the vanilla method of the same name
    public Vec3 GetMovementToShoot(double xd, double yd, double zd, float pow, float uncertainty)
    {
        var direction = new Vec3(xd, yd, zd).Normalize();
        var deviation = 0.0172275 * uncertainty;
        return direction
            .Add(Triangle(0.0, deviation), Triangle(0.0, deviation), Triangle(0.0, deviation))
            .Multiply(pow);
    }

    //CheckLeftOwner confirms whether it has left the overlap with its owner, maps to vanilla checkLeftOwner
    //Computed only once and never rechecked, vanilla also short-circuits with leftOwnerChecked
    protected void CheckLeftOwner()
    {
        if (_leftOwner || _leftOwnerChecked) return;
        _leftOwnerChecked = true;
        _leftOwner = true;
        if (OwnerUuid is not { } ownerUuid) return;
        if (Level is not ServerLevel level) return;
        var box = BoundingBox.ExpandTowards(Velocity).Inflate(1.0, 1.0, 1.0);
        foreach (var entity in level.EntitiesInBox(box))
        {
            if (entity.Uuid != ownerUuid) continue;
            _leftOwner = false;
            return;
        }
    }

    //MayInteract whether the projectile may modify blocks at the position, maps to vanilla Entity.mayInteract
    public virtual bool MayInteract(ServerLevel level, BlockPos pos) => true;

    //MayBreak whether the projectile may break blocks such as decorated pots, maps to vanilla Projectile.mayBreak
    public bool MayBreak(ServerLevel level)
        => IsImpactProjectile()
           && level.GameRules?.GetBool(NacreCraft.Game.World.Level.GameRules.ProjectilesCanBreakBlocks) != false;

    //IsImpactProjectile whether this projectile belongs to impact_projectiles, with a fallback when entity type tags are not bound
    private bool IsImpactProjectile()
    {
        if (HasEntityTypeTag(Type, EntityTypeTags.IMPACT_PROJECTILES)) return true;
        if (BuiltInRegistries.ENTITY_TYPE.Get(EntityTypeTags.IMPACT_PROJECTILES) is not null) return false;
        var path = Id.Path;
        return path.EndsWith("arrow", StringComparison.Ordinal)
               || path is "firework_rocket" or "snowball" or "fireball" or "small_fireball"
                   or "egg" or "trident" or "dragon_fireball" or "wither_skull" or "wind_charge"
                   or "breeze_wind_charge";
    }

    //CanHitEntity whether the entity can be hit by this projectile; removed ones and the owner while still on it do not count
    public virtual bool CanHitEntity(NacreCraft.Registry.Entity entity)
    {
        if (entity.IsRemoved) return false;
        if (!_leftOwner && OwnerUuid is { } ownerUuid && entity.Uuid == ownerUuid) return false;
        return true;
    }

    //HitTargetOrDeflectSelf asks the struck entity whether it deflects the projectile, otherwise dispatches the hit
    //Maps to vanilla Projectile.hitTargetOrDeflectSelf
    protected ProjectileDeflection HitTargetOrDeflectSelf(ProjectileHitResult hit, NacreCraft.Registry.Entity? deflector,
        NacreCraft.Util.Random.RandomSource random)
    {
        if (hit.Type == ProjectileHitType.entity && hit.Entity is { } hitEntity)
        {
            var deflection = hitEntity is LivingEntity living
                ? living.Deflection(this)
                : HasEntityTypeTag(hitEntity.Type, EntityTypeTags.DEFLECTS_PROJECTILES)
                    ? ProjectileDeflection.Reverse
                    : ProjectileDeflection.None;
            if (!ReferenceEquals(deflection, ProjectileDeflection.None))
            {
                if (!ReferenceEquals(hitEntity, _lastDeflectedBy)
                    && DeflectInternal(deflection, hitEntity, GetOwnerEntity(), false, random))
                    _lastDeflectedBy = hitEntity;
                return deflection;
            }
        }
        OnHit(hit);
        return ProjectileDeflection.None;
    }

    //Deflect applies a deflection to this projectile and rewires its owner, maps to vanilla Projectile.deflect
    public virtual bool Deflect(ProjectileDeflection deflection, NacreCraft.Registry.Entity? deflectingEntity,
        NacreCraft.Registry.Entity? newOwner, bool byAttack)
        => DeflectInternal(deflection, deflectingEntity, newOwner, byAttack, _random);

    private bool DeflectInternal(ProjectileDeflection deflection, NacreCraft.Registry.Entity? deflectingEntity,
        NacreCraft.Registry.Entity? newOwner, bool byAttack, NacreCraft.Util.Random.RandomSource random)
    {
        deflection.Deflect(this, deflectingEntity, random);
        if (Level is not null)
        {
            SetOwner(newOwner);
            OnDeflection(byAttack);
        }
        return true;
    }

    //OnDeflection hook after a deflection was applied on the server, maps to vanilla Projectile.onDeflection
    protected virtual void OnDeflection(bool byAttack)
    {
    }

    private static bool HasEntityTypeTag(EntityType<object>? type, TagKey<EntityType<object>> tag)
        => type is not null
           && BuiltInRegistries.ENTITY_TYPE.Get(tag)?.Contains(BuiltInRegistries.ENTITY_TYPE.WrapAsHolder(type)) == true;

    //OnHit hit dispatch, maps to vanilla Projectile.onHit
    //On a block hit the block itself is notified first; blocks like targets use the hit point to compute the output strength
    protected virtual void OnHit(ProjectileHitResult hit)
    {
        switch (hit.Type)
        {
            case ProjectileHitType.entity:
                if (hit.Entity is Projectile projectile
                    && HasEntityTypeTag(projectile.Type, EntityTypeTags.REDIRECTABLE_PROJECTILE))
                {
                    var owner = GetOwnerEntity();
                    projectile.Deflect(ProjectileDeflection.AimDeflect, owner, owner, true);
                }
                OnHitEntity(hit);
                break;
            case ProjectileHitType.block:
                NotifyBlockHit(hit);
                OnHitBlock(hit);
                break;
        }
    }

    //NotifyBlockHit notifies the hit block, maps to vanilla BlockState.onProjectileHit
    private void NotifyBlockHit(ProjectileHitResult hit)
    {
        if (Level is not ServerLevel level) return;
        if (level.GetBlockState(hit.BlockPos) is not { } state) return;
        if (state.Owner is not BlockBehaviour behaviour) return;
        behaviour.OnProjectileHit(level, state, hit.ToBlockHitResult(), this);
    }

    protected virtual void OnHitEntity(ProjectileHitResult hit) { }

    protected virtual void OnHitBlock(ProjectileHitResult hit) { }

    //ApplyGravityAndInertia adds gravity then dampens by air drag, maps to vanilla applyGravity followed by applyInertia
    protected void ApplyGravityAndInertia()
        => Velocity = Velocity.Add(0.0, -DefaultGravity, 0.0).Multiply(AirDrag);

    //UpdateRotation makes the facing follow the velocity, maps to vanilla Projectile.updateRotation
    protected void UpdateRotation()
    {
        var movement = Velocity;
        var horizontal = Math.Sqrt(movement.X * movement.X + movement.Z * movement.Z);
        XRot = LerpRotation(XRot, (float)(Math.Atan2(movement.Y, horizontal) * (180.0 / Math.PI)));
        YRot = LerpRotation(YRot, (float)(Math.Atan2(movement.X, movement.Z) * (180.0 / Math.PI)));
    }

    //AddAdditionalSaveData stores only the owner and whether it has left the hand, position and velocity are written by the base class
    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        if (OwnerUuid is { } ownerUuid) tag.PutIntArray("Owner", UuidToIntArray(ownerUuid));
        if (_leftOwner) tag.PutBoolean("LeftOwner", true);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        if (tag.GetIntArray("Owner") is { } owner) OwnerUuid = IntArrayToUuid(owner.Value);
        _leftOwner = tag.GetBooleanOr("LeftOwner", false);
    }

    //Triangle triangle-distributed random, maps to vanilla RandomSource.triangle, the difference of two uniform distributions
    private static double Triangle(double mean, double deviation)
        => mean + deviation * (Random.Shared.NextDouble() - Random.Shared.NextDouble());

    //LerpRotation folds the delta into plus or minus 180 degrees before interpolating the facing, maps to vanilla Projectile.lerpRotation
    private static float LerpRotation(float rotO, float rot)
    {
        while (rot - rotO < -180f) rotO -= 360f;
        while (rot - rotO >= 180f) rotO += 360f;
        return (float)(rotO + 0.2 * (rot - rotO));
    }
}
