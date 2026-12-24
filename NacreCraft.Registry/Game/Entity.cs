using System.Buffers.Binary;
using System.Threading;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry.State;
using NacreCraft.Util;
//Entity attributes carry their own namespace, kept separate from same-named types in environment attributes (NacreCraft.Registry.Environment)
//Attribute clashes with System.Attribute, so only the needed name is taken and aliased here
using AttributeMap = NacreCraft.Registry.EntityAttribute.AttributeMap;

namespace NacreCraft.Registry;

//ITrackedEntity the entity view needed by the entity tracking layer
//Both server entities and the player object managing entity data implement it; the tracker depends only on this set of read/write capabilities
public interface ITrackedEntity
{
    //EntityId entity network id
    int EntityId { get; }

    //Type entity type; null means tracking is not supported
    EntityType<object>? Type { get; }

    //Uuid entity unique identifier
    Guid Uuid { get; }

    //Pos entity position
    Vec3 Pos { get; }

    //Velocity entity velocity
    Vec3 Velocity { get; }

    //YRot yaw
    float YRot { get; }

    //XRot pitch
    float XRot { get; }

    //OnGround whether it is touching the ground
    bool OnGround { get; }

    //Attributes entity attribute map; entities without an attribute system return null and the tracking layer skips attribute sync
    AttributeMap? Attributes { get; }
}

//IEntityInsideHost the part of a level an entity needs right after it moves
//Declared on this side because the registry layer cannot name the storage layer: the level holds a plain object reference,
//so a level that offers the callback implements this and anything else (tests, a bare level) simply never gets the call
public interface IEntityInsideHost
{
    //CheckInsideBlocks runs the inside-block callbacks for the blocks the entity now covers, maps to vanilla Entity.checkInsideBlocks
    void CheckInsideBlocks(Entity entity);
}

//IEntityBlockEffectHost the part of a level an entity asks for block step/landing hooks
//Declared in Registry so Entity can call block behavior without naming the Game layer; ServerLevel implements it through the Storage hook interfaces
public interface IEntityBlockEffectHost
{
    //InvokeStepOn dispatches the standing block's stepOn, maps to vanilla Entity.applyEffectsFromBlocks step branch
    void InvokeStepOn(Entity entity);

    //InvokeFallOn dispatches the landing block's fallOn, maps to vanilla Entity.checkFallDamage
    void InvokeFallOn(Entity entity, double fallDistance);

    //GetBlockBounceRestitution bounce restitution of the block at a position, maps to vanilla Block.getBounceRestitution
    float GetBlockBounceRestitution(BlockPos pos);
}

//Entity abstract base class, maps to vanilla net.minecraft.world.entity.Entity
//Holds core fields EntityId/Pos/Uuid/Velocity/YRot/XRot; Level uses object as a placeholder until the Level subsystem is ready
//Vanilla holds a CompoundTag persistence field, simplified here so subclasses extend as needed
public abstract class Entity : ITrackedEntity, SyncedDataHolder, EntityAccess
{
    //_entityCounter global entity id counter, maps to vanilla ServerLevel.ENTITY_COUNTER
    //Placed here rather than on the level so entities and players share one id space; two counters would collide
    private static int _entityCounter;

    //_levelCallback the section manager's move/remove hook, maps to vanilla levelCallback
    private EntityInLevelCallback? _levelCallback;

    //SharedFlagsIndex shared flags index, maps to vanilla Entity.DATA_SHARED_FLAGS_ID
    public const byte SharedFlagsIndex = 0;

    //PoseIndex pose index, maps to vanilla Entity.DATA_POSE
    public const byte PoseIndex = 6;

    //SyncedData entity metadata container; subclasses Define the entries they own at construction
    //Built on first use so the container can hold this entity as its change notification target
    private SynchedEntityData? _syncedData;
    public SynchedEntityData SyncedData => _syncedData ??= new SynchedEntityData(this);

    //OnSyncedDataUpdated hook for one changed entry, maps to vanilla onSyncedDataUpdated(EntityDataAccessor)
    public virtual void OnSyncedDataUpdated<T>(EntityDataAccessor<T> accessor) { }

    //OnSyncedDataUpdated hook for the whole batch assigned from a packet, maps to vanilla onSyncedDataUpdated(List)
    public virtual void OnSyncedDataUpdated(IReadOnlyList<SynchedValue> values) { }

    //Gravity gravitational acceleration, maps to vanilla 0.08
    public const double Gravity = 0.08;

    //VerticalDrag vertical drag, maps to vanilla 0.98
    public const double VerticalDrag = 0.98;

    //HorizontalDrag horizontal drag, maps to vanilla 0.91
    public const double HorizontalDrag = 0.91;

    //DefaultGravity default gravitational acceleration, maps to vanilla getDefaultGravity; dropped items override it to 0.04
    public virtual double DefaultGravity => Gravity;

    //IsInWater whether it is submerged; there is no fluid check here so it is always false, maps to vanilla wasTouchingWater
    //Until the fluid check is wired up this lets all falls accumulate distance, matching vanilla on-land behavior
    public virtual bool IsInWater => false;

    //IsInLava whether it is inside lava; the fluid check is not wired yet, so it is always false, maps to vanilla isInLava
    public virtual bool IsInLava => false;

    //CanStandOnFluid whether the entity can stand on that fluid's surface, maps to vanilla canStandOnFluid
    //Mobs that walk on water override it; pathfinding uses it to start above the surface instead of at the feet
    public virtual bool CanStandOnFluid(FluidState fluidState) => false;

    //BlockPosition the block cell the entity position falls in, maps to vanilla blockPosition
    public BlockPos BlockPosition() => new(Mth.Floor(Pos.X), Mth.Floor(Pos.Y), Mth.Floor(Pos.Z));

    //FallDistance fall distance accumulated before this tick, maps to vanilla fallDistance; cleared on landing or touching a reset surface
    public double FallDistance { get; private set; }

    //AirDrag air drag, maps to vanilla getAirDrag, default 0.98
    public virtual double AirDrag => VerticalDrag;

    //TagsTag key name for entity tags in saves, maps to vanilla "Tags"
    private const string TagsTag = "Tags";

    //MaxTagCount maximum tag count per entity, maps to vanilla 1024; adding beyond a full set fails
    private const int MaxTagCount = 1024;

    //_tags custom string tag set of the entity, maps to vanilla Entity.tags
    private readonly HashSet<string> _tags = new();

    //GetTags gets all tags, maps to vanilla entityTags
    public IReadOnlyCollection<string> GetTags() => _tags;

    //AddTag adds a tag, returning false if it exists or the limit is reached, maps to vanilla addTag
    public bool AddTag(string tag)
    {
        if (_tags.Count >= MaxTagCount) return false;
        return _tags.Add(tag);
    }

    //RemoveTag removes a tag, returning false if absent, maps to vanilla removeTag
    public bool RemoveTag(string tag) => _tags.Remove(tag);

    //HasTag whether the entity has the tag, used by selector-style checks
    public bool HasTag(string tag) => _tags.Contains(tag);

    //EntityId entity network id, assigned by the level when joining; 0 before joining
    //Vanilla sets 0 in the constructor then calls level.getNextEntityId(); here the level reference is injected after construction so assignment is deferred too
    public int EntityId { get; private set; }

    //SetId directly sets the entity id, maps to vanilla Entity.setId
    public void SetId(int id) => EntityId = id;

    //NextEntityId gets the next available entity id, maps to vanilla ServerLevel.getNextEntityId
    //Starts at 0 and skips both 0 and taken ids; isTaken answers whether an id is already used
    //The caller must immediately register the assigned id in the taken set, otherwise the next assignment returns the same value
    public static int NextEntityId(Func<int, bool> isTaken)
    {
        var candidate = 0;
        while (true)
        {
            if (candidate != 0 && !isTaken(candidate)) return candidate;
            candidate = Interlocked.Increment(ref _entityCounter);
        }
    }

    //Id the entity's registry name, must be implemented by subclasses
    public abstract Identifier Id { get; }

    //Type entity type; subclasses override as needed and the tracking layer skips the entity when not overridden
    public virtual EntityType<object>? Type => null;

    //Level placeholder reference to the entity's world, to be replaced with a strong type once the Level subsystem is ready
    public object? Level { get; set; }

    //GetSoundSource the sound category this entity's sounds belong to, maps to vanilla Entity.getSoundSource
    //Neutral by default; the player overrides it with PLAYERS
    public virtual SoundSource GetSoundSource() => SoundSource.Neutral;

    //CollisionShapes collision shape query within the test area, injected by the level; when not injected there is no collision and only position advances
    //Vanilla has three pieces here: entity collision, world border and block collision on the level; the level supplies all of them at once
    public Func<AABB, IReadOnlyList<VoxelShape>>? CollisionShapes { get; set; }

    //NoPhysics whether to ignore collision and advance directly, maps to vanilla noPhysics
    public bool NoPhysics { get; set; }

    //HorizontalCollision whether either horizontal axis was blocked this tick, maps to vanilla horizontalCollision
    public bool HorizontalCollision { get; private set; }

    //VerticalCollision whether the vertical direction was blocked this tick, maps to vanilla verticalCollision
    public bool VerticalCollision { get; private set; }

    //VerticalCollisionBelow whether downward movement was blocked this tick; standing is judged by this rather than vertical collision, maps to vanilla verticalCollisionBelow
    public bool VerticalCollisionBelow { get; private set; }

    //Attributes entity attribute map; only living entities carry one, so the base returns null and LivingEntity overrides it
    //Maps to the AttributeMap held by vanilla LivingEntity
    public virtual AttributeMap? Attributes => null;

    //Pos entity position in the world, defaulting to the origin
    public Vec3 Pos { get; set; } = Vec3.Zero;

    //Velocity entity velocity vector, defaulting to zero
    public Vec3 Velocity { get; set; } = Vec3.Zero;

    //SetDeltaMovement sets the velocity vector, maps to vanilla setDeltaMovement
    public void SetDeltaMovement(Vec3 velocity) => Velocity = velocity;

    //SetPosRaw writes the position without firing the move callback, maps to vanilla setPosRaw
    public void SetPosRaw(double x, double y, double z) => Pos = new Vec3(x, y, z);

    //SetPosRaw writes the position vector without firing the move callback, maps to vanilla setPosRaw(Vec3)
    public void SetPosRaw(Vec3 pos) => Pos = pos;

    //Uuid entity unique identifier, randomly generated by default
    public Guid Uuid { get; set; } = Guid.NewGuid();

    //_passengers entities riding this one, maps to vanilla passengers
    private readonly List<Entity> _passengers = new();
    //_vehicle the entity this one rides, maps to vanilla vehicle
    private Entity? _vehicle;
    //_leashHolder the entity or leash knot holding this entity, maps to vanilla leashHolder
    private Entity? _leashHolder;

    //Passengers the entities riding this one
    public IReadOnlyList<Entity> Passengers => _passengers;

    //Vehicle the entity this one rides, null when not riding
    public Entity? Vehicle => _vehicle;

    //BoardingCooldown ticks before this entity may board again
    public long BoardingCooldown { get; set; }

    public bool IsPassenger => _vehicle is not null;

    //IsVehicle whether the entity carries passengers, maps to vanilla isVehicle
    public bool IsVehicle => _passengers.Count > 0;

    public Entity? GetFirstPassenger() => _passengers.Count > 0 ? _passengers[0] : null;

    public bool HasPassenger(Entity entity) => _passengers.Contains(entity);

    //OnAddedToLevel called after a fresh entity was added to a level, maps to the addFreshEntity side of vanilla spawning
    //level is object because the Registry layer cannot reference ServerLevel
    public virtual void OnAddedToLevel(object level)
    {
    }

    //StartRiding puts this entity on the vehicle, maps to vanilla startRiding
    //NC has no passenger position sync yet, so only the relationship is tracked
    public virtual bool StartRiding(Entity vehicle, bool force = false, bool suppressEvents = false)
    {
        if (ReferenceEquals(_vehicle, vehicle)) return false;
        _vehicle?.RemovePassengerInternal(this);
        _vehicle = vehicle;
        vehicle.AddPassengerInternal(this);
        return true;
    }

    //StopRiding leaves the current vehicle, maps to vanilla stopRiding
    public virtual void StopRiding()
    {
        var vehicle = _vehicle;
        _vehicle = null;
        vehicle?.RemovePassengerInternal(this);
    }

    internal void AddPassengerInternal(Entity passenger)
    {
        if (!_passengers.Contains(passenger)) _passengers.Add(passenger);
    }

    internal void RemovePassengerInternal(Entity passenger) => _passengers.Remove(passenger);

    //EjectPassengers removes every passenger, maps to vanilla ejectPassengers
    public void EjectPassengers()
    {
        foreach (var passenger in _passengers.ToList()) passenger.StopRiding();
    }

    //GetLeashHolder the entity holding this one, maps to vanilla getLeashHolder
    public Entity? GetLeashHolder() => _leashHolder;

    //SetLeashedTo attaches a leash holder, maps to vanilla setLeashedTo
    public void SetLeashedTo(Entity holder, bool synchronize = true) => _leashHolder = holder;

    //ClearLeashHolder clears the raw leash holder field; the Game layer Leashable.DropLeash owns item drops and hooks
    public void ClearLeashHolder() => _leashHolder = null;

    //AddDeltaMovement adds to the velocity, maps to vanilla addDeltaMovement
    public void AddDeltaMovement(Vec3 delta) => Velocity = Velocity.Add(delta);

    //YRot/Yaw yaw, default 0
    public float YRot { get; set; }

    //XRot/Pitch pitch, default 0
    public float XRot { get; set; }

    //OnGround whether it is touching the ground, default false
    public bool OnGround { get; set; }

    //IsFireImmune whether this entity's type is immune to fire, maps to vanilla Entity.fireImmune
    public virtual bool IsFireImmune => Type?.FireImmune ?? false;

    //IsOnFire whether it is on fire, maps to vanilla isOnFire; fire-immune entities never report burning
    private bool _isOnFire;
    public bool IsOnFire
    {
        get => !IsFireImmune && _isOnFire;
        set => _isOnFire = value;
    }

    //NoGravity whether gravity is skipped for this entity, maps to vanilla isNoGravity/setNoGravity
    public bool NoGravity { get; set; }

    //Silent whether sounds from this entity are suppressed, maps to vanilla isSilent/setSilent
    public bool Silent { get; set; }

    //Glowing whether the entity has the glowing outline tag, maps to vanilla hasGlowingTag/setGlowingTag
    public bool Glowing { get; set; }

    //Invulnerable whether damage is ignored, maps to vanilla isInvulnerable/setInvulnerable
    public bool Invulnerable { get; set; }

    private bool _invisible;

    //IsInvisible whether the entity is hidden from renderers and targeting, maps to vanilla isInvisible
    //ArmorStand and ItemFrame carry their own persisted invisible flag; the base stores the shared state
    public virtual bool IsInvisible
    {
        get => _invisible;
        set => _invisible = value;
    }

    //SetInvisible sets the visibility flag, maps to vanilla setInvisible
    public virtual void SetInvisible(bool invisible) => IsInvisible = invisible;

    //IsEffectiveAi whether server-side AI may drive this entity, maps to vanilla isEffectiveAi
    public virtual bool IsEffectiveAi() => true;

    //HandleEntityEvent reacts to a broadcast entity event, maps to vanilla handleEntityEvent
    public virtual void HandleEntityEvent(byte id) { }

    //Get reads an implicit entity component, maps to vanilla Entity.get(DataComponentType)
    //The base entity carries no components; Mannequin and similar entities override for their implicit components
    public virtual T? Get<T>(DataComponentType<T> type) where T : class => null;

    //ApplyImplicitComponents applies item components onto a freshly created entity, maps to vanilla Entity.applyImplicitComponents
    public virtual void ApplyImplicitComponents(DataComponentGetter components) { }

    //GetLightProbePosition eye position used for light probing, maps to vanilla Entity.getLightProbePosition
    public virtual Vec3 GetLightProbePosition(float partialTickTime) => GetEyePosition();

    //ShouldRenderAtSqrDistance whether the entity renders at the given squared distance, maps to vanilla shouldRenderAtSqrDistance
    public virtual bool ShouldRenderAtSqrDistance(double distance) => true;

    //GetViewScale render scale factor used by render distance calculations, maps to vanilla Entity.getViewScale
    public virtual float GetViewScale() => 1f;

    //GetAddEntityData extra data field carried by the add entity packet, maps to vanilla Entity's getAddEntityPacket data argument
    public virtual int GetAddEntityData() => 0;

    //RecreateFromPacketData applies the add entity packet data back onto the entity, maps to vanilla recreateFromPacket
    public virtual void RecreateFromPacketData(int data) { }

    //HurtMarked whether a damage pulse should be sent to clients, maps to vanilla hurtMarked
    public bool HurtMarked { get; protected set; }

    //MarkHurt marks the entity for a hurt pulse, maps to vanilla markHurt
    public virtual void MarkHurt() => HurtMarked = true;

    public bool IsNoGravity() => NoGravity;

    public void SetNoGravity(bool noGravity) => NoGravity = noGravity;

    public bool IsSilent() => Silent;

    public void SetSilent(bool silent) => Silent = silent;

    public bool HasGlowingTag() => Glowing;

    public void SetGlowingTag(bool glowing) => Glowing = glowing;

    public bool IsInvulnerable() => Invulnerable;

    public void SetInvulnerable(bool invulnerable) => Invulnerable = invulnerable;

    //IsInPowderSnow whether the entity is inside powder snow, maps to vanilla isInPowderSnow
    public bool IsInPowderSnow { get; set; }

    //TicksFrozen ticks spent freezing, capped by TicksRequiredToFreeze
    public int TicksFrozen { get; set; }

    //TicksRequiredToFreeze ticks needed for the freeze effect, maps to vanilla getTicksRequiredToFreeze
    public virtual int TicksRequiredToFreeze => 140;

    //CanFreeze whether this entity can freeze, maps to vanilla canFreeze
    public virtual bool CanFreeze => true;

    //ClearFreeze resets the powder-snow state, maps to vanilla clearFreeze
    public virtual void ClearFreeze()
    {
        IsInPowderSnow = false;
        TicksFrozen = 0;
    }

    //ClearFire extinguishes the entity, maps to vanilla clearFire
    public virtual void ClearFire() => IsOnFire = false;

    //LavaIgnite sets the entity on fire from lava, maps to vanilla lavaIgnite
    public virtual void LavaIgnite()
    {
        if (!IsFireImmune) IsOnFire = true;
    }

    //GetFluidJumpThreshold minimum fluid depth before a jump request becomes a swim stroke, maps to vanilla Entity.getFluidJumpThreshold
    public virtual double GetFluidJumpThreshold() => EyeHeight < 0.4 ? 0.0 : 0.4;

    //IsCrouching whether it is sneaking, maps to vanilla isCrouching
    public bool IsCrouching { get; set; }

    //IsSprinting whether it is sprinting, maps to vanilla isSprinting
    public bool IsSprinting { get; set; }

    //IsSwimming whether it is in the swimming pose, maps to vanilla isSwimming
    public bool IsSwimming { get; set; }

    //IsFlying whether it is flying, maps to vanilla player ability flying and applies to all entities here
    public bool IsFlying { get; set; }

    //IsDescending whether it is in a descending pose, maps to vanilla isDescending
    //The collision context uses it to relax the lateral check for blocks like scaffolding; base entities always return false
    public virtual bool IsDescending() => false;

    //TickCount ticks the entity has lived, maps to vanilla tickCount; dropped items use it to decide merge frequency and despawn
    public int TickCount { get; private set; }

    //SetTickCount restores the persisted age of an entity, maps to vanilla reading the Age field into tickCount
    protected void SetTickCount(int tickCount) => TickCount = tickCount;

    //PreviousPos position before this tick, maps to vanilla xo/yo/zo, used to tell whether a block cell was crossed this tick
    public Vec3 PreviousPos { get; private set; } = Vec3.Zero;

    //MovementEpsilon displacement threshold; below it the entity is considered still, maps to vanilla 1.0E-7
    private const double MovementEpsilon = 1e-7;

    //Width hitbox width from the entity type's declared size, defaulting to the player size when no type is bound
    public virtual double Width => Type?.Width ?? 0.6f;

    //Height hitbox height from the entity type's declared size, defaulting to the player size when no type is bound
    public virtual double Height => Type?.Height ?? 1.8f;

    //BoundingBox current bounding box, maps to vanilla getBoundingBox
    public AABB BoundingBox => MakeBoundingBox(Pos);

    //MakeBoundingBox builds the bounding box from the foot position, half the width to each side around the feet, maps to vanilla makeBoundingBox
    public virtual AABB MakeBoundingBox(Vec3 pos)
    {
        var half = Width / 2.0;
        return new AABB(pos.X - half, pos.Y, pos.Z - half, pos.X + half, pos.Y + Height, pos.Z + half);
    }

    //GetOnPos supporting block position below the feet, maps to vanilla getOnPos, default offset 0.2
    public BlockPos GetOnPos() => GetOnPos(0.2f);

    //GetOnPos takes the cell below by the given offset, maps to vanilla getOnPos(float)
    public BlockPos GetOnPos(float yOffset)
        => new(Mth.Floor(Pos.X), Mth.Floor(Pos.Y - yOffset), Mth.Floor(Pos.Z));

    //GetBlockPosBelowThatAffectsMyMovement the block below the feet that affects movement, maps to vanilla method of the same name
    //Vanilla uses an offset of 0.500001
    public BlockPos GetBlockPosBelowThatAffectsMyMovement() => GetOnPos(0.500001f);

    //Hurt applies damage; the base entity is not alive and takes none, living subclasses override it
    public virtual bool Hurt(float amount, Vec3? knockbackSource = null) => false;

    //IgnoreExplosion whether the blast passes this entity by, maps to vanilla ignoreExplosion
    //Item entities skip a blast that does not affect block-like entities; other subclasses decide their own
    public virtual bool IgnoreExplosion(IExplosion explosion) => false;

    //OnExplosionHit hook run once this entity was caught in a blast, maps to vanilla onExplosionHit
    public virtual void OnExplosionHit(Entity? explosionCausedBy) { }

    //OnInsideBlock called for every block whose space the entity occupies after a move, maps to vanilla Entity.onInsideBlock
    //The default is empty; the server player uses it for the enter_block advancement trigger
    public virtual void OnInsideBlock(BlockState state) { }

    //Push adds an impulse to the velocity, maps to vanilla push
    public virtual void Push(Vec3 impulse) => Velocity = Velocity.Add(impulse);

    //Push overload by components, maps to vanilla push(double, double, double)
    public void Push(double xa, double ya, double za) => Push(new Vec3(xa, ya, za));

    //CanBeHitByProjectile whether projectiles may hit this entity, maps to vanilla canBeHitByProjectile
    public virtual bool CanBeHitByProjectile => true;

    //IsPickable whether the entity can be targeted by attacks/interactions, maps to vanilla isPickable
    public virtual bool IsPickable => false;

    //CanControlVehicle whether this entity may steer a vehicle it rides, maps to vanilla Entity.canControlVehicle
    public virtual bool CanControlVehicle()
        => Type is not { } type
           || BuiltInRegistries.ENTITY_TYPE.Get(EntityTypeTags.NON_CONTROLLING_RIDER)?.Contains(
               BuiltInRegistries.ENTITY_TYPE.WrapAsHolder(type)) != true;

    //IsIgnoringBlockTriggers whether stepping on blocks does not trigger them, maps to vanilla isIgnoringBlockTriggers
    public virtual bool IsIgnoringBlockTriggers => false;

    //IsFlapping whether the entity is flapping its wings this tick, maps to vanilla Entity.isFlapping
    public virtual bool IsFlapping() => false;

    //IsPushable whether other entities can push this one, maps to vanilla Entity.isPushable
    public virtual bool IsPushable => true;

    //DoPush applies the push from a colliding entity, maps to vanilla Entity.doPush
    public virtual void DoPush(Entity entity)
    {
    }

    //PushEntities pushes colliding entities, maps to vanilla Entity.pushEntities
    public virtual void PushEntities()
    {
    }

    //SkipAttackInteraction hook run before an attack lands, maps to vanilla skipAttackInteraction
    public virtual bool SkipAttackInteraction(Entity? source) => false;

    //PistonPushReaction how pistons treat this entity, maps to vanilla getPistonPushReaction
    public virtual NacreCraft.Registry.Enums.PushReaction PistonPushReaction
        => NacreCraft.Registry.Enums.PushReaction.normal;

    //TicksByEntityManager whether the entity manager advances this entity, maps to a player being ticked by the server's
    //own player loop in vanilla rather than by the entity tick list
    public virtual bool TicksByEntityManager => true;

    //EyeHeight height of the eyes above the feet, maps to vanilla EntityDimensions.eyeHeight, which defaults to 0.85 of the height
    //Subclasses whose dimensions declare a different value override it
    public virtual double EyeHeight => Type?.EyeHeight ?? Height * 0.85;

    //GetEyePosition eye position, sampled as the ray origin when working out how much of the blast the entity can see
    //Maps to vanilla getEyePosition, which sits at the eye height above the feet
    public virtual Vec3 GetEyePosition() => Pos.Add(0.0, EyeHeight, 0.0);

    //GetViewVector unit vector along the entity's yaw/pitch, maps to vanilla getViewVector
    public virtual Vec3 GetViewVector(float partialTicks)
    {
        var yRot = YRot * (Math.PI / 180.0);
        var xRot = XRot * (Math.PI / 180.0);
        return new Vec3(-Math.Sin(yRot) * Math.Cos(xRot), -Math.Sin(xRot), Math.Cos(yRot) * Math.Cos(xRot));
    }

    //GetBlockExplosionResistance lets the entity tweak how much a block resists this blast, maps to vanilla method of the same name
    //The level is passed as object because the entity layer sits below the level types; the value comes back unchanged by default
    public virtual float GetBlockExplosionResistance(
        IExplosion explosion, object? level, BlockPos pos, BlockState block, FluidState? fluid, float resistance)
        => resistance;

    //ShouldBlockExplode lets the entity veto destroying a block, maps to vanilla method of the same name
    public virtual bool ShouldBlockExplode(
        IExplosion explosion, object? level, BlockPos pos, BlockState state, float power)
        => true;

    //IsSpectator whether this entity is a spectator, maps to vanilla isSpectator; only players ever are
    public virtual bool IsSpectator() => false;

    //DampensVibrations whether this entity muffles vibrations, maps to vanilla dampensVibrations
    //Vanilla reads it from the entity type tag set, which is not loaded yet, so subclasses override as needed
    public virtual bool DampensVibrations() => false;

    //CustomName player/name-tag assigned display name, null means the default type name, maps to vanilla Entity.customName
    //Stored as a plain string because the Registry layer cannot reference the Chat component types
    public string? CustomName { get; private set; }

    //CustomNameVisible whether the custom name renders above the entity, maps to vanilla Entity.customNameVisible
    public bool CustomNameVisible { get; set; }

    //HasCustomName whether a custom name is assigned, maps to vanilla Entity.hasCustomName
    public bool HasCustomName => CustomName is not null;

    //SetCustomName assigns the custom name, maps to vanilla Entity.setCustomName
    public void SetCustomName(string? name) => CustomName = string.IsNullOrEmpty(name) ? null : name;

    //GetDisplayName returns the custom name when present, falling back to the type id path, maps to vanilla Entity.getDisplayName
    public string GetDisplayName() => CustomName ?? (Type?.Id.Path ?? Id.Path);

    //Died death event, hooked up by the level when the entity joins, for the server to broadcast the death effect and remove the entity
    //Raised by LivingEntity once its health reaches zero
    public event Action<Entity>? Died;

    //RaiseDied fires the death event; only the declaring class may raise an event, so LivingEntity goes through it
    protected void RaiseDied() => Died?.Invoke(this);

    //Save writes the full entity save including the type id, maps to vanilla Entity.save
    public void Save(CompoundTag tag)
    {
        tag.PutString("id", (Type?.Id ?? Id).ToString());
        SaveWithoutId(tag);
    }

    //SaveWithoutId writes entity state without the type id, maps to vanilla Entity.saveWithoutId
    //Subclasses extending persistence fields should override AddAdditionalSaveData
    public virtual void SaveWithoutId(CompoundTag tag)
    {
        tag.Put("Pos", DoubleList(Pos.X, Pos.Y, Pos.Z));
        tag.Put("Motion", DoubleList(Velocity.X, Velocity.Y, Velocity.Z));
        tag.Put("Rotation", FloatList(YRot, XRot));
        tag.PutIntArray("UUID", UuidToIntArray(Uuid));
        tag.PutBoolean("OnGround", OnGround);
        //Tags are base behavior and are written only when non-empty, matching vanilla saveWithoutId's handling of Tags
        if (_tags.Count > 0) tag.Put(TagsTag, StringList(_tags));
        if (CustomName is not null) tag.PutString("CustomName", CustomName);
        if (CustomNameVisible) tag.PutBoolean("CustomNameVisible", true);
        if (NoGravity) tag.PutBoolean("NoGravity", true);
        if (Silent) tag.PutBoolean("Silent", true);
        if (Glowing) tag.PutBoolean("Glowing", true);
        if (Invulnerable) tag.PutBoolean("Invulnerable", true);
        AddAdditionalSaveData(tag);
    }

    //Load reads entity state back from a save, maps to vanilla Entity.load
    //Missing fields or type mismatches keep the current value so a single bad field does not discard the whole entity
    public virtual void Load(CompoundTag tag)
    {
        if (ReadDoubleList(tag.GetList("Pos"), 3) is { } pos) Pos = new Vec3(pos[0], pos[1], pos[2]);
        if (ReadDoubleList(tag.GetList("Motion"), 3) is { } motion) Velocity = new Vec3(motion[0], motion[1], motion[2]);
        if (ReadFloatList(tag.GetList("Rotation"), 2) is { } rotation)
        {
            YRot = rotation[0];
            XRot = rotation[1];
        }
        //UUID is an array of 4 ints; an incorrect length is treated as invalid and the original value is kept
        if (tag.GetIntArray("UUID") is { } uuid && IntArrayToUuid(uuid.Value) is { } parsed) Uuid = parsed;
        OnGround = tag.GetBooleanOr("OnGround", false);
        //Tags are cleared before reading, matching vanilla load's tags.clear followed by addAll
        _tags.Clear();
        if (tag.GetList(TagsTag) is { } tagList)
            for (var i = 0; i < tagList.Count; i++)
                if (tagList.GetString(i) is { } entry) _tags.Add(entry.Value);
        SetCustomName(tag.GetString("CustomName")?.Value);
        CustomNameVisible = tag.GetBooleanOr("CustomNameVisible", false);
        NoGravity = tag.GetBooleanOr("NoGravity", false);
        Silent = tag.GetBooleanOr("Silent", false);
        Glowing = tag.GetBooleanOr("Glowing", false);
        Invulnerable = tag.GetBooleanOr("Invulnerable", false);
        ReadAdditionalSaveData(tag);
    }

    //AddAdditionalSaveData hook for subclasses to add persistence fields, maps to the vanilla method of the same name
    protected virtual void AddAdditionalSaveData(CompoundTag tag) { }

    //ReadAdditionalSaveData hook for subclasses to read extended fields back, maps to the vanilla method of the same name
    protected virtual void ReadAdditionalSaveData(CompoundTag tag) { }

    //DoubleList builds a double list, maps to vanilla ListTag of DoubleTag
    private static ListTag DoubleList(double x, double y, double z)
        => new(new Tag[] { new DoubleTag(x), new DoubleTag(y), new DoubleTag(z) });

    //FloatList builds a float list, maps to vanilla ListTag of FloatTag
    private static ListTag FloatList(float a, float b)
        => new(new Tag[] { new FloatTag(a), new FloatTag(b) });

    //StringList builds a string list, maps to vanilla ListTag of StringTag
    private static ListTag StringList(IReadOnlyCollection<string> values)
    {
        var list = new ListTag();
        foreach (var value in values) list.Add(new StringTag(value));
        return list;
    }

    //ReadDoubleList reads a fixed-length double list, returning null on a length mismatch
    private static double[]? ReadDoubleList(ListTag? list, int size)
    {
        if (list is null || list.Count != size) return null;
        var values = new double[size];
        for (var i = 0; i < size; i++)
        {
            var tag = list.GetDouble(i);
            if (tag is null) return null;
            values[i] = tag.Value;
        }
        return values;
    }

    //ReadFloatList reads a fixed-length float list, returning null on a length mismatch
    private static float[]? ReadFloatList(ListTag? list, int size)
    {
        if (list is null || list.Count != size) return null;
        var values = new float[size];
        for (var i = 0; i < size; i++)
        {
            var tag = list.GetFloat(i);
            if (tag is null) return null;
            values[i] = tag.Value;
        }
        return values;
    }

    //UuidToIntArray writes a Uuid as a 4-int big-endian sequence in the vanilla format
    //Subclasses storing Owner/Thrower style UUID fields use this too, matching vanilla UUIDUtil.CODEC
    protected static int[] UuidToIntArray(Guid uuid)
    {
        Span<byte> bytes = stackalloc byte[16];
        uuid.TryWriteBytes(bytes, bigEndian: true, out _);
        var result = new int[4];
        for (var i = 0; i < 4; i++)
            result[i] = BinaryPrimitives.ReadInt32BigEndian(bytes.Slice(i * 4, 4));
        return result;
    }

    //IntArrayToUuid restores a Uuid from the vanilla format, returning null on a length mismatch
    protected static Guid? IntArrayToUuid(int[] value)
    {
        if (value.Length != 4) return null;
        Span<byte> bytes = stackalloc byte[16];
        for (var i = 0; i < 4; i++)
            BinaryPrimitives.WriteInt32BigEndian(bytes.Slice(i * 4, 4), value[i]);
        return new Guid(bytes, bigEndian: true);
    }

    //IsRemoved whether the entity has been marked removed, maps to vanilla Entity.isRemoved
    public bool IsRemoved { get; private set; }

    //IsAlive whether the entity has not been removed, maps to vanilla Entity.isAlive
    //LivingEntity tightens this to also require positive health, matching vanilla LivingEntity.isAlive
    public virtual bool IsAlive() => !IsRemoved;

    //DistanceToSqr squared distance from this entity to a point, maps to vanilla Entity.distanceToSqr(double, double, double)
    public double DistanceToSqr(double x, double y, double z)
    {
        var dx = Pos.X - x;
        var dy = Pos.Y - y;
        var dz = Pos.Z - z;
        return dx * dx + dy * dy + dz * dz;
    }

    //CanBeCollidedWith whether another entity can collide with this one, maps to vanilla Entity.canBeCollidedWith
    //The base entity returns false; shulkers, boats and happy ghasts override it like vanilla
    public virtual bool CanBeCollidedWith(Entity? other) => false;

    //RemovalReason why the entity was removed, null while it is alive, maps to vanilla removalReason
    public RemovalReason? RemovalReason { get; private set; }

    //BlocksBuilding whether the entity blocks block placement, maps to vanilla Entity.blocksBuilding
    //Off by default in vanilla, turned on by living entities in the constructor; dropped items and the like do not block placement
    public virtual bool BlocksBuilding => false;

    //Discard marks the entity for removal, maps to vanilla Entity.discard
    //It only sets a flag instead of removing immediately, to avoid mutating collections during entity tick iteration; EntityManager removes them at the end of the tick
    public void Discard() => IsRemoved = true;

    //Remove removes the entity with a reason, maps to vanilla Entity.remove
    public virtual void Remove(RemovalReason reason) => ((EntityAccess)this).SetRemoved(reason);

    //SetPos sets Pos and angles together, aligning with vanilla moveTo/moveTo
    public void SetPos(Vec3 pos, float yRot, float xRot)
    {
        Pos = pos;
        YRot = yRot;
        XRot = xRot;
        //The section index has to re-bucket the entity, maps to the levelCallback.onMove call in vanilla setPos
        _levelCallback?.OnMove();
    }

    //SetPos sets only the position, maps to the vanilla setPos(double, double, double)
    public virtual void SetPos(double x, double y, double z)
    {
        Pos = new Vec3(x, y, z);
        _levelCallback?.OnMove();
    }

    //SetRot sets yaw and pitch together, maps to vanilla Entity.setRot
    public virtual void SetRot(float yRot, float xRot)
    {
        YRot = yRot;
        XRot = xRot;
    }

    //GetTeamColor the team color override used by display entities, maps to vanilla Entity.getTeamColor
    public virtual int GetTeamColor() => 0;

    //SetPos sets only the position, maps to the vanilla setPos(Vec3)
    public void SetPos(Vec3 pos) => SetPos(pos.X, pos.Y, pos.Z);

    //SnapTo teleports and sets the facing including the previous angles, maps to vanilla snapTo
    public void SnapTo(double x, double y, double z, float yRot, float xRot)
    {
        SetPos(x, y, z);
        YRot = yRot;
        XRot = xRot;
    }

    //Tick called every frame; base physics is gravity and advancing position by velocity
    //Subclasses overriding should call base.Tick first to keep gravity and movement, then layer their own behavior
    public virtual void Tick()
    {
        TickBase();
        ApplyDefaultPhysics();
    }

    //TickBase advances the life tick count and invulnerability ticks, a minimal subset of vanilla Entity.baseTick
    //Subclasses with their own physics call this instead, avoiding double movement with the base default physics
    protected void TickBase()
    {
        TickCount++;
        PreviousPos = Pos;
        if (OnGround && Level is IEntityBlockEffectHost effectHost) effectHost.InvokeStepOn(this);
    }

    //ApplyDefaultPhysics default physics: gravity reduces vertical speed, horizontal speed decays by drag, then position advances by velocity
    protected virtual void ApplyDefaultPhysics()
    {
        Velocity = new Vec3(
            Velocity.X * HorizontalDrag,
            (Velocity.Y - (NoGravity ? 0.0 : DefaultGravity)) * VerticalDrag,
            Velocity.Z * HorizontalDrag);
        Move(Velocity);
    }

    //CheckFallDamage accumulates fall distance and settles it on landing, maps to vanilla Entity.checkFallDamage
    //Falling in water does not accumulate; on landing the landing hook handles it and then it resets to zero
    //The parameter is the clipped vertical displacement rather than the raw one, so sliding along the ground is not counted as falling
    private void CheckFallDamage(double ya)
    {
        if (!IsInWater && ya < 0.0) FallDistance -= ya;
        if (!OnGround) return;
        if (FallDistance > 0.0) OnLandedOnGround(FallDistance);
        ResetFallDistance();
    }

    //OnLandedOnGround landing hook, the default implementation of vanilla Block.fallOn
    //Dispatches to the landing block's fallOn through the level host; a level without block behavior settles ordinary fall damage
    protected virtual void OnLandedOnGround(double fallDistance)
    {
        if (Level is IEntityBlockEffectHost effectHost) effectHost.InvokeFallOn(this, fallDistance);
        else CauseFallDamage(fallDistance, 1.0f);
    }

    //IsSteppingCarefully whether this entity is sneaking, maps to vanilla Entity.isSteppingCarefully
    public virtual bool IsSteppingCarefully() => IsCrouching;

    //IsSuppressingBounce whether this entity suppresses block bounce, maps to vanilla Entity.isSuppressingBounce
    public virtual bool IsSuppressingBounce() => IsCrouching;

    //ResetFallDistance resets the fall distance, maps to vanilla resetFallDistance
    public void ResetFallDistance() => FallDistance = 0.0;

    //CauseFallDamage settles fall damage, maps to vanilla Entity.causeFallDamage
    //The base entity takes no fall damage; LivingEntity overrides it to compute damage from the attributes
    public virtual bool CauseFallDamage(double fallDistance, float damageModifier) => false;

    //MoveRelative adds the movement input scaled by speed to the velocity, maps to vanilla Entity.moveRelative
    public void MoveRelative(float speed, Vec3 input)
        => Velocity = Velocity.Add(GetInputVector(input, speed, YRot));

    //GetInputVector rotates the movement input by the yaw and scales it by speed, maps to vanilla Entity.getInputVector
    protected static Vec3 GetInputVector(Vec3 input, float speed, float yRot)
    {
        var length = input.LengthSqr();
        if (length < 1.0E-7) return Vec3.Zero;
        var movement = (length > 1.0 ? input.Normalize() : input).Multiply(speed);
        var sin = MathF.Sin(yRot * (MathF.PI / 180f));
        var cos = MathF.Cos(yRot * (MathF.PI / 180f));
        return new Vec3(movement.X * cos - movement.Z * sin, movement.Y, movement.Z * cos + movement.X * sin);
    }

    //Move advances position by the delta, maps to vanilla Entity.move
    //Collision follows vanilla collideBoundingBox, taking collision shapes in the swept region of the whole movement then clipping axis by axis
    //Blocked axes get their velocity zeroed while the others keep theirs; standing is set only when blocked downward, matching vanilla restituteMovementAfterCollisions with default restitution 0
    public virtual void Move(Vec3 delta)
    {
        if (NoPhysics)
        {
            Pos = Pos.Add(delta);
            HorizontalCollision = false;
            VerticalCollision = false;
            VerticalCollisionBelow = false;
            //An entity moving through blocks without physics is exactly the case that still needs the inside callback
            NotifyInsideBlocks();
            return;
        }
        var movement = Collide(delta);
        //Position does not advance when displacement is too small, avoiding jitter while touching a surface, matching the AND of vanilla's two thresholds
        if (movement.LengthSqr() > MovementEpsilon
            || delta.LengthSqr() - movement.LengthSqr() < MovementEpsilon)
            Pos = Pos.Add(movement);

        var xCollision = !Mth.Equal(delta.X, movement.X);
        var zCollision = !Mth.Equal(delta.Z, movement.Z);
        HorizontalCollision = xCollision || zCollision;
        var movedVertically = Math.Abs(delta.Y) > 0.0;
        //Standing is not judged when vertical displacement is 0, otherwise sliding along a wall would be misread as landing; vanilla does the same
        if (movedVertically)
        {
            VerticalCollision = delta.Y != movement.Y;
            VerticalCollisionBelow = VerticalCollision && delta.Y < 0.0;
            OnGround = VerticalCollisionBelow;
        }
        //Velocity only changes when blocked horizontally or vertically, vanilla restituteMovementAfterCollisions
        //A block with positive bounce restitution (slime) reflects the collision velocity instead of stopping it
        var verticalBlocked = movedVertically && VerticalCollision;
        if (HorizontalCollision || verticalBlocked)
        {
            var currentVelocity = Velocity;
            var restitution = 0.0;
            if (!IsSuppressingBounce() && Level is IEntityBlockEffectHost bounceHost
                && (HorizontalCollision || VerticalCollisionBelow))
                restitution = bounceHost.GetBlockBounceRestitution(GetOnPos());
            if (restitution > 0.0)
            {
                var bounceX = xCollision ? -currentVelocity.X * restitution : currentVelocity.X;
                var bounceZ = zCollision ? -currentVelocity.Z * restitution : currentVelocity.Z;
                var bounceY = currentVelocity.Y;
                if (verticalBlocked)
                {
                    bounceY = 0.0;
                    if (VerticalCollisionBelow && -currentVelocity.Y >= DefaultGravity)
                    {
                        var portion = currentVelocity.Y != 0.0 ? movement.Y / currentVelocity.Y : 1.0;
                        var gravityCompensation = portion * DefaultGravity;
                        var effectiveDrag = 1.0 + (AirDrag - 1.0) * portion;
                        bounceY = (gravityCompensation - currentVelocity.Y) * effectiveDrag * restitution;
                    }
                }
                Velocity = new Vec3(bounceX, bounceY, bounceZ);
            }
            else
            {
                //Blocked axes are zeroed and unblocked axes keep their velocity; using the clipped displacement as velocity would keep the entity pressed against the wall
                Velocity = new Vec3(
                    xCollision ? 0.0 : currentVelocity.X,
                    verticalBlocked ? 0.0 : currentVelocity.Y,
                    zCollision ? 0.0 : currentVelocity.Z);
            }
        }
        //Fall distance accumulates from the clipped displacement and damage is settled on landing, matching checkFallDamage at the end of vanilla move
        CheckFallDamage(movement.Y);
        //Blocks the entity ended up inside get their callback here, maps to tryCheckInsideBlocks at the end of vanilla move
        //Hung off the movement instead of a level-wide sweep, so an entity is checked once per move and never while the level
        //is walking other entities
        NotifyInsideBlocks();
    }

    //NotifyInsideBlocks hands this entity to its level for the inside-block check
    //A level that does not offer the callback (a test harness, a bare level) is silently skipped
    private void NotifyInsideBlocks()
    {
        if (Level is IEntityInsideHost host) host.CheckInsideBlocks(this);
    }

    //Collide clips the displacement so it hits no collision shape, maps to vanilla Entity.collide
    //The world border system and automatic stepping are not wired up; the world border never blocks and stepping awaits entities with a step height
    private Vec3 Collide(Vec3 movement)
    {
        if (CollisionShapes is not { } query) return movement;
        var box = BoundingBox;
        //The shape query is lazy and axis-by-axis clipping iterates repeatedly, so it is materialized into a list first
        var colliders = query(box.ExpandTowards(movement));
        return colliders.Count == 0 ? movement : CollideWithShapes(movement, box, colliders);
    }

    //CollideWithShapes clips displacement axis by axis, maps to vanilla Entity.collideWithShapes
    //After resolving one axis the box is moved before the next; the axis order is decided by the displacement, see Direction.AxisStepOrder
    private static Vec3 CollideWithShapes(Vec3 movement, AABB box, IReadOnlyList<VoxelShape> shapes)
    {
        var resolved = Vec3.Zero;
        foreach (var axis in Direction.AxisStepOrder(movement))
        {
            var amount = axis.Choose(movement.X, movement.Y, movement.Z);
            if (amount == 0.0) continue;
            var clipped = Shapes.Collide(axis, box.Move(resolved), shapes, amount);
            resolved = resolved.WithAxis(axis, clipped);
        }
        return resolved;
    }

    //EntityAccess implementation, the narrow view the entity section index works with

    int EntityAccess.Id => EntityId;

    BlockPos EntityAccess.BlockPosition() => BlockPosition();

    AABB EntityAccess.GetBoundingBox() => BoundingBox;

    void EntityAccess.SetLevelCallback(EntityInLevelCallback? callback) => _levelCallback = callback;

    //Riding is not ported, so an entity is its own only passenger
    IEnumerable<EntityAccess> EntityAccess.GetSelfAndPassengers()
    {
        yield return this;
    }

    IEnumerable<EntityAccess> EntityAccess.GetPassengersAndSelf()
    {
        yield return this;
    }

    //SetRemoved records the reason and tells the section index, maps to vanilla setRemoved
    void EntityAccess.SetRemoved(RemovalReason reason)
    {
        RemovalReason ??= reason;
        IsRemoved = true;
        _levelCallback?.OnRemove(reason);
    }

    bool EntityAccess.ShouldBeSaved => !IsRemoved;

    bool EntityAccess.IsAlwaysTicking => !TicksByEntityManager;
}
