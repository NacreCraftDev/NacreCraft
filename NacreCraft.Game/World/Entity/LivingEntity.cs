using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items.Equipment;
using NacreCraft.Game.World.Loot;
using NacreCraft.Game.World.Waypoints;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using LootTable = NacreCraft.Game.World.Loot.LootTable;
//Attribute types carry their own namespace; only the needed names are taken and aliased here
using AttributeMap = NacreCraft.Registry.EntityAttribute.AttributeMap;
using AttributeSupplier = NacreCraft.Registry.EntityAttribute.AttributeSupplier;
using AttributeDef = NacreCraft.Registry.EntityAttribute.Attribute;
using AttributeModifier = NacreCraft.Registry.EntityAttribute.AttributeModifier;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;
using GameMobEffect = NacreCraft.Game.World.Effect.MobEffect;

namespace NacreCraft.Game.World.Entity;

//LivingEntity living base class, maps to vanilla net.minecraft.world.entity.LivingEntity
//Sits between Entity and Player/Mob and owns everything vanilla puts here rather than on Entity:
//health, attributes, damage and death, knockback, fall damage, the living-only flags, equipment and effects
//The Entity base no longer carries these; entities that are not alive (dropped items, projectiles) stay on Entity
public abstract class LivingEntity : NacreCraft.Registry.Entity, Attackable, IEquipmentHolder, IEffectHolder, WaypointTransmitter, SlotProvider
{
    //_random the entity's own random source, used for knockback direction randomization
    private readonly RandomSource _random = RandomSource.Create();

    //_fluidInteraction per-fluid depth and eye flags tracked for swimming and water-sensitive behavior
    private readonly EntityFluidInteraction _fluidInteraction =
        new(new HashSet<TagKey<Fluid>> { FluidTags.Water, FluidTags.Lava });

    //_locatorBarIcon the icon this entity transmits on the locator bar, maps to vanilla locatorBarIcon
    private Waypoint.Icon _locatorBarIcon = new();

    //_attributes the entity's attribute map, swapped in by subclasses from their type's default supplier
    private AttributeMap _attributes = new(AttributeSupplier.Empty);

    //_deathHandled whether the death hook already fired, ensuring the death flow runs only once
    private bool _deathHandled;

    //Attributes entity attribute map, maps to vanilla LivingEntity.getAttributes
    public override AttributeMap? Attributes => _attributes;

    //SetAttributes installs the attribute map for this type, maps to vanilla createAttributes
    protected void SetAttributes(AttributeMap map)
    {
        _attributes = map;
        //Equipment installed before the attribute table was swapped still has to contribute its modifiers
        if (_equipment is null) return;
        foreach (var slot in EquipmentModifierSlots)
        {
            var stack = _equipment.Get(slot);
            if (!stack.IsEmpty()) ApplyItemModifiers(slot, stack);
        }
    }

    private static readonly EquipmentSlot[] EquipmentModifierSlots = Enum.GetValues<EquipmentSlot>();

    //GetAttributeValue gets the attribute's final value, maps to vanilla getAttributeValue
    public double GetAttributeValue(AttributeDef attribute) => _attributes.GetValue(attribute);

    //_damageSources shared damage source factory; the sources only depend on the registry, so one instance is enough
    private static DamageSources? _damageSources;

    //DamageSources the damage source factory, maps to vanilla LivingEntity.damageSources
    public NacreCraft.Game.World.Damage.DamageSources DamageSources()
        => _damageSources ??= new DamageSources(BuiltInRegistries.DAMAGE_TYPE);

    //GetRandom the entity's own random source, maps to vanilla LivingEntity.getRandom
    public RandomSource GetRandom() => _random;

    //BlocksBuilding living entities block block placement, maps to vanilla LivingEntity enabling blocksBuilding in its constructor
    public override bool BlocksBuilding => true;

    //AgeScale dimension scale from baby growth, maps to vanilla LivingEntity.getAgeScale
    public virtual float GetAgeScale() => IsBaby ? 0.5f : 1f;

    //GetScale the entity's attribute-driven scale factor, maps to vanilla LivingEntity.getScale
    public float GetScale()
    {
        if (Attributes is null) return 1f;
        var value = (float)GetAttributeValue(EntityAttributes.Scale);
        if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f) return 1f;
        return value;
    }

    //GetDefaultDimensions the base dimensions of a pose, maps to vanilla LivingEntity.getDefaultDimensions
    public virtual EntityDimensions GetDefaultDimensions(Pose pose)
    {
        var width = Type?.Width ?? 0.6f;
        var height = Type?.Height ?? 1.8f;
        var dimensions = EntityDimensions.Scalable(width, height);
        var eyeHeight = Type?.EyeHeight ?? height * 0.85f;
        if (!dimensions.FixedSize) dimensions = dimensions.WithEyeHeight(eyeHeight);
        return dimensions.Scale(GetAgeScale());
    }

    //GetDimensions the dimensions of a pose, maps to vanilla Entity.getDimensions
    public virtual EntityDimensions GetDimensions(Pose pose) => GetDefaultDimensions(pose);

    //RefreshDimensions re-reads dimensions for the current pose, maps to vanilla Entity.refreshDimensions
    //Subclasses whose hitbox fields are dynamic can override to update cached dimensions; the base keeps them computed on demand
    public virtual void RefreshDimensions() { }

    //IsImmobile whether movement input is ignored, maps to vanilla LivingEntity.isImmobile
    public virtual bool IsImmobile() => IsDeadOrDying;

    //IsAffectedByPotions whether potion effects may modify this entity, maps to vanilla LivingEntity.isAffectedByPotions
    public virtual bool IsAffectedByPotions() => !IsDeadOrDying;

    //Attackable whether mobs may target this entity, maps to vanilla LivingEntity.attackable
    public virtual bool Attackable() => true;

    //Fallsounds the small and big landing sound pair, maps to vanilla LivingEntity.Fallsounds
    public readonly record struct Fallsounds(SoundEvent? Small, SoundEvent? Big)
    {
        public SoundEvent? small() => Small;
        public SoundEvent? big() => Big;
    }

    //GetFallSounds the landing sounds for a fall, maps to vanilla LivingEntity.getFallSounds
    public virtual Fallsounds GetFallSounds()
        => new(SoundEvents.GenericSmallFall, SoundEvents.GenericBigFall);

    //Kill removes the entity as killed, maps to vanilla Entity.kill(ServerLevel)
    public virtual void Kill(ServerLevel level) => Remove(NacreCraft.Registry.RemovalReason.KILLED);

    //--- body/head rotation, maps to vanilla LivingEntity yBodyRot/yHeadRot and their previous values ---

    public float YBodyRot { get; protected set; }
    public float YBodyRotO { get; protected set; }
    public float YHeadRot { get; protected set; }
    public float YHeadRotO { get; protected set; }

    public virtual float GetYHeadRot() => YHeadRot;

    public virtual void SetYBodyRot(float yBodyRot)
    {
        YBodyRotO = YBodyRot;
        YBodyRot = yBodyRot;
    }

    public virtual void SetYHeadRot(float yHeadRot)
    {
        YHeadRotO = YHeadRot;
        YHeadRot = yHeadRot;
    }

    //TickHeadTurn advances the body yaw toward the requested yaw, maps to vanilla LivingEntity.tickHeadTurn
    protected virtual void TickHeadTurn(float yBodyRotT)
    {
        YBodyRotO = YBodyRot;
        YBodyRot += Math.Clamp(Mth.WrapDegrees(yBodyRotT - YBodyRot) * 0.3f, -MaxHeadRotation(), MaxHeadRotation());
    }

    protected virtual float MaxHeadRotation() => 75f;

    //--- brain, maps to vanilla LivingEntity.getBrain and the brain field ---

    private Brain? _brain;

    //HasBrain whether this entity was given a brain
    public bool HasBrain() => _brain is not null;

    //GetBrain the entity's brain, maps to vanilla getBrain; entities without one fail loudly instead of silently doing nothing
    public Brain GetBrain()
        => _brain ?? throw new InvalidOperationException($"{GetType().Name} has no brain");

    public Brain? GetBrainOrNull() => _brain;

    //SetBrain installs the entity's brain, maps to the vanilla brain field assignment
    protected void SetBrain(Brain? brain) => _brain = brain;

    //--- pose and friction state, maps to vanilla Entity pose and LivingEntity discardFriction ---

    private Pose _pose = Pose.Standing;
    private bool _discardFriction;

    //GetPose the body pose an entity is in, maps to vanilla Entity.getPose
    public virtual Pose GetPose() => _pose;

    //SetPose sets the body pose, maps to vanilla Entity.setPose
    public virtual void SetPose(Pose pose) => _pose = pose;

    //ShouldDiscardFriction whether air friction is skipped this tick, maps to vanilla LivingEntity.shouldDiscardFriction
    public bool ShouldDiscardFriction() => _discardFriction;

    //SetDiscardFriction toggles friction being discarded, maps to vanilla LivingEntity.setDiscardFriction
    public void SetDiscardFriction(bool discardFriction) => _discardFriction = discardFriction;

    //IsInvulnerableTo whether this entity ignores the given damage source, maps to vanilla LivingEntity.isInvulnerableTo
    public virtual bool IsInvulnerableTo(NacreCraft.Storage.ServerLevel? level, DamageSource source) => false;

    //Deflection how this entity reacts to an incoming projectile, maps to vanilla Entity.deflection
    public virtual ProjectileDeflection Deflection(Projectile projectile)
        => HasEntityTypeTag(EntityTypeTags.DEFLECTS_PROJECTILES) ? ProjectileDeflection.Reverse : ProjectileDeflection.None;

    //IsInvertedHealAndHarm whether healing and harming are inverted, maps to vanilla isInvertedHealAndHarm
    //Undead override this; no undead mob is ported yet, so the base answers false
    public virtual bool IsInvertedHealAndHarm => false;

    //Heal raises health by the given amount, maps to vanilla heal
    public void Heal(float amount)
    {
        if (IsDeadOrDying) return;
        SetHealth(Health + amount);
    }

    //IsBlocking whether this entity is currently blocking with a shield-like use item, maps to vanilla isBlocking
    public virtual bool IsBlocking() => false;

    //HurtServer applies damage in the context of a level, maps to vanilla hurtServer
    //The level is not needed by the current damage pipeline, which already carries what it needs in the source
    public virtual bool HurtServer(NacreCraft.Storage.ServerLevel level, DamageSource source, float amount)
    {
        if (IsInvulnerableTo(level, source)) return false;
        if (amount > 0f && IsBlocking() && !source.Is(DamageTypeTags.BYPASSES_SHIELD)
            && IsDamageSourceBlocked(source))
        {
            var attacker = source.DirectEntity as LivingEntity ?? source.CausingEntity as LivingEntity;
            if (attacker is not null && !ReferenceEquals(attacker, this))
                attacker.BlockedByItem(this, source, amount);
            return false;
        }
        return Hurt(amount, source);
    }

    //IsDamageSourceBlocked whether the incoming source lies in the horizontal front arc, maps to vanilla isDamageSourceBlocked
    private bool IsDamageSourceBlocked(DamageSource source)
    {
        if (source.DamageSourcePosition is not { } sourcePosition) return false;
        var dx = sourcePosition.X - Pos.X;
        var dz = sourcePosition.Z - Pos.Z;
        if (dx * dx + dz * dz < 1.0E-6) return true;
        var facing = Direction.FromYRot(YRot);
        return facing.StepX * dx + facing.StepZ * dz >= 0.0;
    }

    //BlockedByItem callback on the attacker when this entity's use item blocked the hit, maps to vanilla blockedByItem
    protected virtual void BlockedByItem(LivingEntity defender, DamageSource source, float damage)
        => defender.Knockback(0.5, defender.Pos.X - Pos.X, defender.Pos.Z - Pos.Z, source, damage);

    //ThunderHit called when lightning strikes this entity, maps to vanilla thunderHit
    //Outside Peaceful difficulty the strike ignites the entity for eight seconds and deals five lightning damage
    public virtual void ThunderHit(NacreCraft.Storage.ServerLevel level, LightningBolt lightningBolt)
    {
        var difficulty = NacreCraft.Game.World.Level.Difficulty.ByName(level.DifficultyName)
            ?? NacreCraft.Game.World.Level.Difficulty.Normal;
        if (ReferenceEquals(difficulty, NacreCraft.Game.World.Level.Difficulty.Peaceful)) return;
        IgniteForSeconds(8.0f);
        HurtServer(level, DamageSources().LightningBolt(), 5.0f);
    }

    //--- sound playback, maps to vanilla LivingEntity/Entity sound methods ---

    //BroadcastEntityEvent sends an animation/sound event to clients watching this entity, maps to vanilla broadcastEntityEvent
    public void BroadcastEntityEvent(byte eventId)
    {
        if (Level is NacreCraft.Storage.ServerLevel serverLevel)
            serverLevel.BroadcastEntityEvent(this, eventId);
    }

    //PlaySound plays a sound at this entity's position to every player in the level
    public void PlaySound(SoundEvent sound, SoundSource source, float volume, float pitch)
    {
        if (Silent) return;
        if (Level is NacreCraft.Storage.ServerLevel serverLevel)
            serverLevel.PlaySound(sound, source, BlockPosition(), volume, pitch);
    }

    public void PlaySound(SoundEvent sound) => PlaySound(sound, GetSoundSource(), GetSoundVolume(), GetVoicePitch());

    public void PlaySound(SoundEvent sound, float volume, float pitch)
        => PlaySound(sound, GetSoundSource(), volume, pitch);

    public void MakeSound(SoundEvent sound, float volume, float pitch)
        => PlaySound(sound, GetSoundSource(), volume, pitch);

    public virtual SoundSource GetSoundSource() => SoundSource.Neutral;

    public virtual SoundEvent? GetHurtSound(DamageSource source) => null;

    public virtual SoundEvent? GetDeathSound() => null;

    public virtual SoundEvent? GetStepSound() => null;

    public virtual float GetSoundVolume() => 1f;

    public virtual float GetVoicePitch() => 1f;

    //--- fire state ---

    private int _remainingFireTicks;

    public bool IsOnFireTicking => _remainingFireTicks > 0;

    //IgniteForSeconds keeps the entity burning for the duration, maps to vanilla igniteForSeconds
    public virtual void IgniteForSeconds(float seconds)
    {
        if (IsFireImmune) return;
        _remainingFireTicks = Math.Max(_remainingFireTicks, (int)(seconds * 20f));
        if (_remainingFireTicks > 0) IsOnFire = true;
    }

    public override void ClearFire()
    {
        _remainingFireTicks = 0;
        base.ClearFire();
    }

    public virtual void ExtinguishFire()
    {
        _remainingFireTicks = 0;
        ClearFire();
    }

    protected void TickFire()
    {
        if (_remainingFireTicks <= 0) return;
        IsOnFire = true;
        if (--_remainingFireTicks <= 0) ClearFire();
        if (TickCount % 20 == 0) Hurt(1f, DamageSources().OnFire());
    }

    //IsInPowderSnow whether the feet or head are inside powder snow, maps to vanilla isInPowderSnow
    public bool IsInPowderSnow
    {
        get
        {
            if (Level is not ServerLevel level) return false;
            return IsPowderSnow(level.GetBlockState(BlockPosition()))
                   || IsPowderSnow(level.GetBlockState(BlockPosition().Offset(0, 1, 0)));
        }
    }

    private static bool IsPowderSnow(NacreCraft.Registry.State.BlockState? state)
        => state is { } value && value.Owner.Id.Path == "powder_snow";

    //--- loot drops ---

    //DropFromGiftLootTable resolves a gift loot table and feeds every produced stack to the consumer, maps to vanilla dropFromGiftLootTable
    //Returns false when the table is not loaded so callers can keep a direct-drop fallback
    public bool DropFromGiftLootTable(ServerLevel level, Identifier key, Action<ItemStack> consumer)
    {
        var table = LootTables.Active.Get(key);
        if (table is null) return false;
        var parameters = new LootParams.Builder(level)
            .WithParameter(LootContextParams.Origin, Pos)
            .WithParameter(LootContextParams.ThisEntity, this)
            .Create(LootContextParamSets.Gift);
        foreach (var stack in table.GetRandomItems(parameters)) consumer(stack);
        return true;
    }

    //DropFromLootTable resolves a death/drop loot table with the Entity parameter set, maps to vanilla dropFromLootTable
    public bool DropFromLootTable(ServerLevel level, Identifier key, DamageSource source, Action<ItemStack> consumer)
    {
        var table = LootTables.Active.Get(key);
        if (table is null) return false;
        var builder = new LootParams.Builder(level)
            .WithParameter(LootContextParams.Origin, Pos)
            .WithParameter(LootContextParams.ThisEntity, this)
            .WithParameter(LootContextParams.DamageSource, source);
        if (source.CausingEntity is { } attacker)
            builder.WithOptionalParameter(LootContextParams.AttackingEntity, attacker);
        if (source.CausingEntity is Player killerPlayer)
            builder.WithOptionalParameter(LootContextParams.LastDamagePlayer, killerPlayer);
        if (source.DirectEntity is { } direct)
            builder.WithOptionalParameter(LootContextParams.DirectAttackingEntity, direct);
        foreach (var stack in table.GetRandomItems(builder.Create(LootContextParamSets.Entity))) consumer(stack);
        return true;
    }

    //SpawnAtLocation drops a stack as an item entity above the feet, maps to vanilla spawnAtLocation
    public ItemEntity? SpawnAtLocation(ServerLevel level, ItemStack stack, float yOffset = 0.5f)
    {
        if (stack.IsEmpty()) return null;
        var itemEntity = new ItemEntity(EntityTypes.ITEM, Pos.X, Pos.Y + yOffset, Pos.Z, stack);
        level.AddEntity(itemEntity);
        return itemEntity;
    }

    //RandomTeleport moves the entity to a random safe spot near the requested position, maps to vanilla LivingEntity.randomTeleport
    //The column is lowered until it lands on a non-air block, then the destination must pass the collision and liquid checks; a failed attempt returns to the old position
    //The teleport itself goes through TeleportTo so a server player can sync the client; the particle event is omitted because entity event broadcasting is not wired here
    public virtual bool RandomTeleport(double x, double y, double z, bool showParticles)
    {
        if (Level is not NacreCraft.Storage.ServerLevel level) return false;
        var oldX = Pos.X;
        var oldY = Pos.Y;
        var oldZ = Pos.Z;
        var targetY = y;
        var pos = new BlockPos((int)Math.Floor(x), (int)Math.Floor(targetY), (int)Math.Floor(z));
        var ok = false;
        if (level.GetLoadedChunk(new NacreCraft.Primitives.ChunkPos(pos.X >> 4, pos.Z >> 4)) is not null)
        {
            var landed = false;
            while (!landed && pos.Y > level.MinBuildHeight)
            {
                var below = new BlockPos(pos.X, pos.Y - 1, pos.Z);
                if (level.GetBlockState(below) is { IsAir: false })
                {
                    landed = true;
                }
                else
                {
                    targetY -= 1;
                    pos = below;
                }
            }
            if (landed)
            {
                TeleportTo(x, targetY, z);
                NacreCraft.Game.World.Phys.Collision.CollisionGetter collision =
                    new NacreCraft.Game.World.Phys.Collision.LevelCollisionGetter(
                        level, level.MinBuildHeight >> 4, (level.MaxBuildHeight - level.MinBuildHeight) >> 4);
                if (collision.NoCollision(this, BoundingBox) && !ContainsAnyLiquid(level, BoundingBox)) ok = true;
            }
        }
        if (!ok)
        {
            TeleportTo(oldX, oldY, oldZ);
            return false;
        }
        //showParticles only controls the vanilla entity event 46, which has no broadcast path in this project yet
        _ = showParticles;
        return true;
    }

    //TeleportTo moves the entity to the given position and heading, maps to vanilla Entity.teleportTo
    //The base implementation only writes the position; server players override it to run the wait-for-client-ack flow
    protected virtual void TeleportTo(double x, double y, double z) => SetPos(new Vec3(x, y, z), YRot, XRot);

    //ContainsAnyLiquid whether any fluid occupies the given box, maps to vanilla Level.containsAnyLiquid
    private static bool ContainsAnyLiquid(NacreCraft.Storage.ServerLevel level, AABB box)
    {
        var minX = (int)Math.Floor(box.Min.X);
        var minY = (int)Math.Floor(box.Min.Y);
        var minZ = (int)Math.Floor(box.Min.Z);
        var maxX = (int)Math.Floor(box.Max.X);
        var maxY = (int)Math.Floor(box.Max.Y);
        var maxZ = (int)Math.Floor(box.Max.Z);
        for (var x = minX; x <= maxX; x++)
        for (var y = minY; y <= maxY; y++)
        for (var z = minZ; z <= maxZ; z++)
            if (!level.GetFluidState(new BlockPos(x, y, z)).IsEmpty) return true;
        return false;
    }

    //Equipment the equipment slots, maps to vanilla LivingEntity.createEquipment
    //Mob and Player each held their own copy before the LivingEntity layer existed; Player overrides it with PlayerEquipment
    private EntityEquipment? _equipment;
    public virtual EntityEquipment Equipment => _equipment ??= new EntityEquipment();

    //GetItemBySlot returns the item in the given slot, maps to vanilla getItemBySlot
    public ItemStack GetItemBySlot(EquipmentSlot slot) => Equipment.Get(slot);

    //GetSlot exposes the living entity equipment slots using the vanilla slot indices, maps to vanilla LivingEntity.getSlot
    public virtual SlotAccess? GetSlot(int slot)
    {
        var equipmentSlot = GetEquipmentSlot(slot);
        if (equipmentSlot is not { } resolved) return null;
        return resolved == EquipmentSlot.HEAD || resolved == EquipmentSlot.MAINHAND || resolved == EquipmentSlot.OFFHAND
            ? SlotAccess.ForEquipmentSlot(this, resolved)
            : SlotAccess.ForEquipmentSlot(this, resolved,
                stack => stack.IsEmpty() || GetEquipmentSlotForItem(stack) == resolved);
    }

    //GetEquipmentSlot maps the vanilla entity slot index onto an equipment slot, maps to vanilla LivingEntity.getEquipmentSlot
    private static EquipmentSlot? GetEquipmentSlot(int slot) => slot switch
    {
        98 => EquipmentSlot.MAINHAND,
        99 => EquipmentSlot.OFFHAND,
        100 => EquipmentSlot.FEET,
        101 => EquipmentSlot.LEGS,
        102 => EquipmentSlot.CHEST,
        103 => EquipmentSlot.HEAD,
        105 => EquipmentSlot.BODY,
        106 => EquipmentSlot.SADDLE,
        _ => null,
    };

    //SetItemSlot writes the slot, maps to vanilla setItemSlot
    public void SetItemSlot(EquipmentSlot slot, ItemStack stack)
    {
        var previous = Equipment.Get(slot);
        if (ReferenceEquals(previous, stack)
            && (previous.IsEmpty() == stack.IsEmpty()
                && (previous.IsEmpty() || previous.IsSameItemAndComponentsAs(stack)))) return;
        Equipment.Set(slot, stack);
        OnEquipmentSlotChanged(slot, previous, stack);
    }

    //OnEquipmentSlotChanged refreshes the item attribute modifiers when a slot's stack changes, maps to vanilla equipment update
    protected internal virtual void OnEquipmentSlotChanged(EquipmentSlot slot, ItemStack oldStack, ItemStack newStack)
    {
        if (Attributes is null) return;
        RemoveItemModifiers(slot, oldStack);
        if (!newStack.IsEmpty()) ApplyItemModifiers(slot, newStack);
    }

    private void RemoveItemModifiers(EquipmentSlot slot, ItemStack stack)
    {
        if (stack.IsEmpty() || _attributes is null) return;
        ForEachItemModifier(stack, slot, (attribute, modifier) =>
            _attributes.GetInstance(attribute)?.RemoveModifier(modifier.Id));
    }

    private void ApplyItemModifiers(EquipmentSlot slot, ItemStack stack)
    {
        if (stack.IsEmpty() || _attributes is null) return;
        ForEachItemModifier(stack, slot, (attribute, modifier) =>
        {
            var instance = _attributes.GetInstance(attribute);
            if (instance is null) return;
            instance.RemoveModifier(modifier.Id);
            instance.AddTransientModifier(modifier);
        });
    }

    //ForEachItemModifier visits the item attribute modifiers active in the given slot, maps to ItemStack.forEachModifier
    protected static void ForEachItemModifier(ItemStack stack, EquipmentSlot slot,
        Action<AttributeDef, AttributeModifier> consumer)
    {
        if (stack.IsEmpty()) return;
        if (stack.Get<object>(DataComponents.ATTRIBUTE_MODIFIERS) is not ItemAttributeModifiers modifiers) return;
        foreach (var entry in modifiers.Modifiers)
        {
            if (!entry.Slot.Test(slot)) continue;
            consumer(entry.Attribute.Value, entry.Modifier);
        }
    }

    //MainHandItem/OffhandItem the two hand slots, maps to vanilla getMainHandItem/getOffhandItem
    public ItemStack MainHandItem => GetItemBySlot(EquipmentSlot.MAINHAND);
    public ItemStack OffhandItem => GetItemBySlot(EquipmentSlot.OFFHAND);

    //HasItemInSlot whether the slot holds anything, maps to vanilla hasItemInSlot
    public bool HasItemInSlot(EquipmentSlot slot) => !Equipment.Get(slot).IsEmpty();

    //IsHolding whether either hand holds a stack satisfying the predicate, maps to vanilla isHolding
    public bool IsHolding(Predicate<ItemStack> itemPredicate)
        => itemPredicate(MainHandItem) || itemPredicate(OffhandItem);

    //IsHolding whether either hand holds the item, maps to vanilla isHolding(Item)
    public bool IsHolding(Item item)
        => IsHolding(stack => !stack.IsEmpty() && ReferenceEquals(stack.GetItem(), item));

    //CanUseSlot whether the entity can use the equipment slot, maps to vanilla canUseSlot
    public virtual bool CanUseSlot(EquipmentSlot slot) => true;

    //GetEquipmentSlotForItem the slot the item equips into, maps to vanilla getEquipmentSlotForItem
    //Reads the equippable component; items without it are held in the main hand
    public virtual EquipmentSlot GetEquipmentSlotForItem(ItemStack itemStack)
    {
        if (itemStack.IsEmpty()) return EquipmentSlot.MAINHAND;
        return itemStack.Get<object>(DataComponents.EQUIPPABLE) is Equippable equippable
               && CanUseSlot(equippable.Slot)
            ? equippable.Slot
            : EquipmentSlot.MAINHAND;
    }

    //IsEquippableInSlot whether the stack may be placed in the given equipment slot, maps to vanilla isEquippableInSlot
    public virtual bool IsEquippableInSlot(ItemStack itemStack, EquipmentSlot slot)
    {
        var equippable = itemStack.Get<object>(DataComponents.EQUIPPABLE) as Equippable;
        if (equippable is null)
            return slot == EquipmentSlot.MAINHAND && CanUseSlot(EquipmentSlot.MAINHAND);
        if (slot != equippable.Slot || !CanUseSlot(equippable.Slot)) return false;
        return Type is { } type && equippable.CanBeEquippedBy(BuiltInRegistries.ENTITY_TYPE.WrapAsHolder(type));
    }

    //CanEquipWithDispenser whether a dispenser may equip this item onto the entity, maps to vanilla canEquipWithDispenser
    public virtual bool CanEquipWithDispenser(ItemStack itemStack)
    {
        if (itemStack.IsEmpty() || IsDeadOrDying || IsSpectator()) return false;
        if (itemStack.Get<object>(DataComponents.EQUIPPABLE) is not Equippable equippable
            || !equippable.Dispensable) return false;
        return CanUseSlot(equippable.Slot) && IsEquippableInSlot(itemStack, equippable.Slot)
               && GetItemBySlot(equippable.Slot).IsEmpty();
    }

    //Effects the active potion effects, maps to vanilla LivingEntity's effect map
    public EntityEffects Effects { get; } = new();

    //GetActiveEffects the active effect instances, maps to vanilla getActiveEffects
    public IEnumerable<MobEffectInstance> GetActiveEffects() => Effects.Map.Values;

    //GetActiveEffectsMap the active effect map keyed by effect, maps to vanilla getActiveEffectsMap
    public IReadOnlyDictionary<Holder<NacreCraft.Registry.MobEffect>, MobEffectInstance> GetActiveEffectsMap() => Effects.Map;

    //HasEffect whether the effect is active, maps to vanilla hasEffect
    public bool HasEffect(Holder<NacreCraft.Registry.MobEffect> effect) => Effects.Get(effect) is not null;

    //GetEffect the active instance of one effect, null when absent, maps to vanilla getEffect
    public MobEffectInstance? GetEffect(Holder<NacreCraft.Registry.MobEffect> effect) => Effects.Get(effect);

    //CanBeAffected whether the effect may be applied, maps to vanilla canBeAffected
    public virtual bool CanBeAffected(MobEffectInstance effect) => true;

    //AddEffect adds an effect, maps to the core of vanilla addEffect
    //An effect already present is only replaced when the new one is stronger, or equally strong and longer lasting;
    //a weaker or shorter one is refused, which is what MobEffectInstance.update decides in vanilla
    public virtual bool AddEffect(MobEffectInstance effect)
    {
        if (!CanBeAffected(effect)) return false;
        var existing = Effects.Get(effect.Effect);
        if (existing is not null)
        {
            if (effect.Amplifier < existing.Amplifier) return false;
            if (effect.Amplifier == existing.Amplifier && effect.Duration < existing.Duration) return false;
        }

        Effects.Add(effect.Effect, effect);
        var mobEffect = effect.Effect.Value as GameMobEffect;
        if (mobEffect is null) return true;
        //A refreshed effect swaps its attribute modifiers, a new one installs them, maps to onEffectAdded/onEffectUpdated
        if (Attributes is { } attributes)
        {
            if (existing is not null) mobEffect.RemoveAttributeModifiers(attributes);
            mobEffect.AddAttributeModifiers(attributes, effect.Amplifier);
        }
        if (existing is null) mobEffect.OnEffectAdded(this, effect.Amplifier);
        mobEffect.OnEffectStarted(this, effect.Amplifier);
        return true;
    }

    //RemoveEffect removes one effect, maps to vanilla removeEffect
    public virtual bool RemoveEffect(Holder<NacreCraft.Registry.MobEffect> effect)
    {
        if (!Effects.Remove(effect)) return false;
        RemoveEffectAttributeModifiers(effect);
        return true;
    }

    //RemoveEffectAttributeModifiers drops the modifiers an effect installed, maps to vanilla onEffectsRemoved
    private void RemoveEffectAttributeModifiers(Holder<NacreCraft.Registry.MobEffect> effect)
    {
        if (effect.Value is GameMobEffect mobEffect && Attributes is { } attributes)
            mobEffect.RemoveAttributeModifiers(attributes);
    }

    //RemoveAllEffects clears every effect and reports whether anything was removed, maps to vanilla removeAllEffects
    public virtual bool RemoveAllEffects()
    {
        if (Effects.Map.Count == 0) return false;
        var effects = Effects.Map.Keys.ToList();
        Effects.Clear();
        foreach (var effect in effects) RemoveEffectAttributeModifiers(effect);
        return true;
    }

    //TickEffects ages the active effects, runs their tick logic and drops the expired ones
    //maps to the effect part of vanilla tickEffects: shouldApplyEffectTickThisTick gates applyEffectTick, and an effect whose
    //tick returns false is removed immediately (bad omen handing over to raid omen is the canonical case)
    public virtual void TickEffects()
    {
        if (Effects.Map.Count == 0) return;
        var level = Level as NacreCraft.Storage.ServerLevel;
        List<Holder<NacreCraft.Registry.MobEffect>>? expired = null;
        //A snapshot is needed because ticking an effect may add or remove effects on the same entity
        foreach (var (effect, instance) in Effects.Map.ToList())
        {
            if (level is not null && effect.Value is GameMobEffect mobEffect)
            {
                var tickCount = instance.IsInfiniteDuration ? TickCount : instance.Duration;
                if (mobEffect.ShouldApplyEffectTickThisTick(tickCount, instance.Amplifier)
                    && !mobEffect.ApplyEffectTick(level, this, instance.Amplifier))
                {
                    (expired ??= new()).Add(effect);
                    continue;
                }
            }
            instance.Tick();
            if (instance.Expired) (expired ??= new()).Add(effect);
        }
        if (expired is null) return;
        foreach (var effect in expired)
        {
            //Removal goes straight to the map here: ServerPlayer.TickEffects diffs the map afterwards and sends the packet,
            //so calling the virtual RemoveEffect would send a duplicate
            if (!Effects.Remove(effect)) continue;
            RemoveEffectAttributeModifiers(effect);
        }
    }

    //--- Walk and swing animation, maps to the vanilla LivingEntity animation state ---

    //WalkAnimation the walk cycle state, driven by the distance moved each tick
    public WalkAnimationState WalkAnimation { get; } = new();

    //Swinging whether the hand swing animation is running
    public bool Swinging { get; private set; }

    //SwingTime ticks into the current swing, maps to vanilla swingTime
    public int SwingTime { get; private set; }

    //AttackAnim/OAttackAnim swing progress this tick and the previous tick, maps to vanilla attackAnim/oAttackAnim
    public float AttackAnim { get; private set; }
    public float OAttackAnim { get; private set; }

    //Speed the movement speed used when travelling on the ground, maps to vanilla getSpeed/setSpeed
    public float Speed { get; set; } = 0.1f;

    //FlyingSpeed the movement speed used while airborne, maps to vanilla getFlyingSpeed
    protected virtual float FlyingSpeed => 0.02f;

    //Swing starts the hand swing animation, maps to vanilla LivingEntity.swing
    public void Swing()
    {
        if (!Swinging || SwingTime >= GetCurrentSwingDuration() / 2 || SwingTime < 0)
        {
            SwingTime = -1;
            Swinging = true;
        }
    }

    //GetCurrentSwingDuration ticks one swing lasts, maps to vanilla getCurrentSwingDuration; Player shortens it with haste
    protected virtual int GetCurrentSwingDuration() => 6;

    //UpdateSwingTime advances the swing animation, maps to vanilla updateSwingTime
    public void UpdateSwingTime()
    {
        var duration = GetCurrentSwingDuration();
        if (Swinging)
        {
            SwingTime++;
            if (SwingTime >= duration)
            {
                SwingTime = 0;
                Swinging = false;
            }
        }
        else
        {
            SwingTime = 0;
        }
        AttackAnim = (float)SwingTime / duration;
    }

    //CalculateEntityAnimation feeds the distance moved this tick into the walk animation, maps to vanilla calculateEntityAnimation
    public void CalculateEntityAnimation(bool useY)
    {
        var dx = Pos.X - PreviousPos.X;
        var dy = useY ? Pos.Y - PreviousPos.Y : 0.0;
        var dz = Pos.Z - PreviousPos.Z;
        var distance = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        if (IsDeadOrDying) WalkAnimation.Stop();
        else UpdateWalkAnimation(distance);
    }

    //UpdateWalkAnimation moves the walk animation toward the target speed, maps to vanilla updateWalkAnimation
    protected void UpdateWalkAnimation(float distance)
    {
        var targetSpeed = Math.Min(distance * 4.0f, 1.0f);
        WalkAnimation.Update(targetSpeed, 0.4f, IsBaby ? 3.0f : 1.0f);
    }

    //--- Travel, maps to the vanilla LivingEntity.travel ---

    //Movement input set by AI controls, maps to vanilla xxa/zza/yya/jumping; Speed already exists above
    public float Xxa { get; private set; }
    public float Zza { get; private set; }
    public float Yya { get; private set; }
    public bool Jumping { get; private set; }

    public void SetXxa(float value) => Xxa = value;
    public void SetZza(float value) => Zza = value;
    public void SetYya(float value) => Yya = value;
    public void SetSpeed(float value) => Speed = value;
    public void SetJumping(bool value) => Jumping = value;

    public float GetSpeed() => Speed;

    //UseFluidTracker refreshes the per-fluid trackers from the entity box
    private void UpdateFluidInteraction()
    {
        if (Level is NacreCraft.Storage.ServerLevel level) _fluidInteraction.Update(level, this, false);
    }

    //GetFluidHeight how deep the entity is submerged in the fluid, 0 when outside it
    public virtual double GetFluidHeight(TagKey<Fluid> fluid)
    {
        UpdateFluidInteraction();
        return _fluidInteraction.GetFluidHeight(fluid);
    }

    //IsInFluid whether the entity touches the given fluid
    public virtual bool IsInFluid(TagKey<Fluid> fluid) => GetFluidHeight(fluid) > 0.0;

    //IsEyeInFluid whether the entity's eye is inside the given fluid
    public virtual bool IsEyeInFluid(TagKey<Fluid> fluid)
    {
        UpdateFluidInteraction();
        return _fluidInteraction.IsEyeInFluid(fluid);
    }

    //IsInWater whether the entity touches water, maps to vanilla wasTouchingWater
    public override bool IsInWater => IsInFluid(FluidTags.Water);

    //IsInLava whether the entity touches lava, maps to vanilla isInLava
    public override bool IsInLava => IsInFluid(FluidTags.Lava);

    //JumpFromGround applies the jump impulse from the jump strength attribute, maps to vanilla jumpFromGround
    public virtual void JumpFromGround()
    {
        var jumpPower = GetJumpPower();
        if (jumpPower <= 1.0E-5f) return;
        var movement = Velocity;
        Velocity = new Vec3(movement.X, Math.Max(jumpPower, movement.Y), movement.Z);
        if (IsSprinting)
        {
            var angle = YRot * (Math.PI / 180.0);
            Velocity = Velocity.Add(new Vec3(-Math.Sin(angle) * 0.2, 0.0, Math.Cos(angle) * 0.2));
        }
    }

    //GetJumpPower base jump power including jump boost, maps to vanilla getJumpPower
    public virtual float GetJumpPower()
        => (float)GetAttributeValue(EntityAttributes.JumpStrength) + GetJumpBoostPower();

    //GetJumpBoostPower extra jump power from the jump boost effect, maps to vanilla getJumpBoostPower
    public float GetJumpBoostPower()
        => Effects.Get(MobEffects.JUMP_BOOST) is { } boost ? 0.1f * (boost.Amplifier + 1) : 0f;

    //JumpInLiquid swims upward while jumping in a fluid, maps to vanilla jumpInLiquid
    public virtual void JumpInLiquid(TagKey<Fluid> type) => AddDeltaMovement(new Vec3(0.0, 0.04, 0.0));

    //Travel advances the entity by the movement input, maps to vanilla LivingEntity.travel
    //The fluid and elytra branches need systems that are not wired up yet, so everything falls through to the air branch
    public virtual void Travel(Vec3 input) => TravelInAir(input);

    //TravelInAir walks the entity across the ground and through the air, maps to vanilla travelInAir
    //Block friction uses the vanilla default instead of the block under the feet, which needs the level's block lookup
    protected virtual void TravelInAir(Vec3 input)
    {
        var blockFriction = OnGround ? 0.6f : 1.0f;
        MoveRelative(GetFrictionInfluencedSpeed(blockFriction), input);
        Move(Velocity);
        if (ShouldDiscardFriction())
        {
            Velocity = new Vec3(Velocity.X, Velocity.Y - (NoGravity ? 0.0 : DefaultGravity), Velocity.Z);
            return;
        }
        var friction = blockFriction * HorizontalDrag;
        Velocity = new Vec3(
            Velocity.X * friction,
            (Velocity.Y - (NoGravity ? 0.0 : DefaultGravity)) * VerticalDrag,
            Velocity.Z * friction);
    }

    //ApplyDefaultPhysics uses the same friction/discard rule as travel in air for the default entity tick path
    protected override void ApplyDefaultPhysics()
    {
        if (ShouldDiscardFriction())
        {
            Velocity = new Vec3(Velocity.X, Velocity.Y - (NoGravity ? 0.0 : DefaultGravity), Velocity.Z);
            Move(Velocity);
            return;
        }
        base.ApplyDefaultPhysics();
    }

    //GetFrictionInfluencedSpeed the speed the movement input is applied at, maps to vanilla getFrictionInfluencedSpeed
    protected float GetFrictionInfluencedSpeed(float friction)
        => OnGround ? Speed * (0.21600002f / (friction * friction * friction)) : FlyingSpeed;

    //SafeFallDistance the distance at which fall damage starts counting, maps to vanilla attribute SAFE_FALL_DISTANCE, default 3
    public virtual double SafeFallDistance => 3.0;

    //FallDamageMultiplier fall damage multiplier, maps to vanilla attribute FALL_DAMAGE_MULTIPLIER, default 1
    public virtual double FallDamageMultiplier => 1.0;

    //KnockbackResistance knockback resistance between 0 and 1, where 1 means full immunity, maps to vanilla attribute KNOCKBACK_RESISTANCE
    public virtual double KnockbackResistance => 0.0;

    //MaxUpStep the maximum step height that can be climbed automatically, maps to vanilla maxUpStep
    public virtual double MaxUpStep => 0.0;

    //TakesFallDamage whether fall damage applies, maps to the vanilla LivingEntity fall damage path
    public virtual bool TakesFallDamage => true;

    //IsBaby whether it is a baby, maps to vanilla LivingEntity.isBaby
    public virtual bool IsBaby { get; set; }

    //IsFallFlying whether it is elytra gliding, maps to vanilla LivingEntity.isFallFlying
    public bool IsFallFlying { get; set; }

    //Health current health, default 20 matching the vanilla MAX_HEALTH default
    public float Health { get; private set; } = 20f;

    //XpReward experience awarded to the killer, maps to vanilla xpReward
    public int XpReward { get; set; }

    //MaxHealth maximum health read from the attribute rather than stored, maps to vanilla getMaxHealth
    //Going through the attribute is what lets a health modifier actually raise the ceiling instead of only the number shown
    public float MaxHealth => (float)GetAttributeValue(NacreCraft.Registry.EntityAttribute.Attributes.MaxHealth);

    //InvulnerableTime remaining invulnerability ticks after being hurt, maps to vanilla invulnerableTime
    public int InvulnerableTime { get; protected set; }

    //IsDeadOrDying whether health dropped to zero, maps to vanilla isDeadOrDying
    public bool IsDeadOrDying => Health <= 0f;

    //IsAlive whether the entity is not removed and still has health, maps to vanilla LivingEntity.isAlive
    public override bool IsAlive() => !IsRemoved && Health > 0f;

    public override bool IsPickable => true;

    public virtual bool CanBeSeenByAnyone() => !IsSpectator() && IsAlive();

    public bool CanBeSeenAsEnemy() => CanBeSeenByAnyone();

    //IsAlliedTo whether the two entities fight on the same side, maps to vanilla isAlliedTo
    //NC has no scoreboard teams attached to entities yet, so no pair is considered allied
    public virtual bool IsAlliedTo(LivingEntity other) => false;

    //CanAttack whether this living entity may attack the target, maps to vanilla LivingEntity.canAttack
    public virtual bool CanAttack(LivingEntity? target)
    {
        if (target is null || ReferenceEquals(target, this)) return false;
        if (target is Player && Level is ServerLevel level
            && string.Equals(level.DifficultyName, NacreCraft.Game.World.Level.Difficulty.Peaceful.Name,
                StringComparison.OrdinalIgnoreCase))
            return false;
        return target.CanBeSeenAsEnemy();
    }

    //GetVisibilityPercent how visible this entity is to the targeter, maps to vanilla getVisibilityPercent
    //Sneaking and invisibility are modeled; helmet-based detection dampening waits for skull items to be registered
    public double GetVisibilityPercent(NacreCraft.Registry.Entity? targetingEntity)
    {
        var visibilityPercent = 1.0;
        if (IsCrouching) visibilityPercent *= 0.8;
        return visibilityPercent;
    }

    //HasLineOfSight whether no block occludes the line between the two eye positions, maps to vanilla Entity.hasLineOfSight
    public virtual bool HasLineOfSight(NacreCraft.Registry.Entity? other)
    {
        if (other is null) return false;
        if (Level is not ServerLevel level) return false;
        var from = GetEyePosition();
        var to = other.GetEyePosition();
        if (level is PersistentServerLevel persistent)
            return ServerBlockRaycast.Clip(persistent, from, to) is null;
        //An abstract ServerLevel without a persistent world has no blocks, so the ray is clear
        return true;
    }

    //Hurt applies damage, a minimal subset of vanilla hurtServer
    //No repeated damage during invulnerability; damage reduction, damage source types and the death animation phase are not implemented
    //When a knockback source position is given it also applies knockback, with the direction pointing from the source to itself
    public override bool Hurt(float amount, Vec3? knockbackSource = null)
    {
        if (IsDeadOrDying || InvulnerableTime > 0 || Invulnerable) return false;
        Health = Math.Max(0f, Health - amount);
        //Invulnerability for 10 ticks; vanilla is 20 ticks with 10 for the hurt animation
        InvulnerableTime = 10;
        //Hurt knockback with strength 0.4, maps to vanilla dealDefaultKnockback
        //The direction is "source minus self" as in vanilla and knockback negates it internally; the net effect pushes the target away from the source
        if (knockbackSource is { } source)
            ApplyKnockback(0.4, source.X - Pos.X, source.Z - Pos.Z);
        if (Health <= 0f) TriggerDeath();
        return true;
    }

    //_lastHurt damage of the last hit, used by the invulnerability branch of the vanilla hurtServer flow
    private float _lastHurt;

    //AbsorptionAmount absorption health that soaks damage before the real health, maps to vanilla absorptionAmount
    public float AbsorptionAmount { get; private set; }

    //LastDamageSource the source of the most recent damaging hit, maps to vanilla lastDamageSource
    public DamageSource? LastDamageSource { get; private set; }

    //LastHurtByMob the living attacker of the most recent hit, maps to vanilla lastHurtByMob
    public LivingEntity? LastHurtByMob { get; private set; }

    //LastHurtMob the living mob this entity most recently damaged, maps to vanilla lastHurtMob
    public LivingEntity? LastHurtMob { get; private set; }

    //SetLastHurtMob records a mob this living entity recently hurt, maps to vanilla setLastHurtMob
    public void SetLastHurtMob(LivingEntity? mob) => LastHurtMob = mob;

    public LivingEntity? GetLastHurtByMob() => LastHurtByMob;

    //GetLastAttacker the most recent living attacker, maps to vanilla Attackable.getLastAttacker
    public LivingEntity? GetLastAttacker() => LastHurtByMob;

    public void SetLastHurtByMob(LivingEntity? hurtBy) => LastHurtByMob = hurtBy;

    //MaxAbsorption the absorption ceiling from the max_absorption attribute, maps to vanilla getMaxAbsorption
    public float MaxAbsorption => (float)GetAttributeValue(EntityAttributes.MaxAbsorption);

    //SetAbsorptionAmount sets the absorption health, maps to vanilla setAbsorptionAmount
    //The shield is capped by the MAX_ABSORPTION attribute, which the absorption effect raises while it is active
    public void SetAbsorptionAmount(float amount) => AbsorptionAmount = Math.Clamp(amount, 0f, MaxAbsorption);

    //Hurt applies damage from a source, maps to the core of vanilla hurtServer
    //Tag checks, item blocking, enchantment protection, stats and criteria triggers need systems that are not wired up yet
    public virtual bool Hurt(float amount, DamageSource source)
    {
        if (IsDeadOrDying || Invulnerable) return false;
        if (IsInvulnerableTo(Level as NacreCraft.Storage.ServerLevel, source)) return false;
        if (IsFireImmune && source.Is(DamageTypeTags.IS_FIRE)) return false;
        if (source.Is(DamageTypeTags.IS_FALL) && HasEntityTypeTag(EntityTypeTags.FALL_DAMAGE_IMMUNE)) return false;
        if (amount < 0f) amount = 0f;
        if (InvulnerableTime > 10)
        {
            //A stronger hit inside the invulnerability window only deals the difference, maps to the lastHurt branch
            if (amount <= _lastHurt) return false;
            ActuallyHurt(source, amount - _lastHurt);
            _lastHurt = amount;
        }
        else
        {
            _lastHurt = amount;
            InvulnerableTime = 20;
            ActuallyHurt(source, amount);
        }
        DealDefaultKnockback(source, amount, false);
        if (amount > 0f && Level is NacreCraft.Storage.ServerLevel level)
            foreach (var instance in Effects.Map.Values.ToList())
                if (instance.Effect.Value is GameMobEffect mobEffect)
                    mobEffect.OnMobHurt(level, this, instance.Amplifier, source, amount);
        LastDamageSource = source;
        if (source.CausingEntity is LivingEntity attacker && !ReferenceEquals(attacker, this))
            LastHurtByMob = attacker;
        if (Health <= 0f) TriggerDeath();
        if (GetHurtSound(source) is { } hurtSound) PlaySound(hurtSound, GetSoundSource(), GetSoundVolume(), GetVoicePitch());
        return true;
    }

    //ActuallyHurt subtracts the armor and effect reductions then the absorption, maps to vanilla actuallyHurt
    protected virtual void ActuallyHurt(DamageSource source, float damage)
    {
        damage = GetDamageAfterArmorAbsorb(source, damage);
        damage = GetDamageAfterMagicAbsorb(source, damage);
        if (AbsorptionAmount > 0f)
        {
            var absorbed = Math.Min(damage, AbsorptionAmount);
            SetAbsorptionAmount(AbsorptionAmount - absorbed);
            damage -= absorbed;
        }
        if (damage > 0f) Health = Math.Max(0f, Health - damage);
    }

    //GetDamageAfterArmorAbsorb applies the armor and armor toughness reduction, maps to vanilla getDamageAfterArmorAbsorb
    //The armor durability hit and the weapon enchantment effectiveness modifier are not wired up
    protected virtual float GetDamageAfterArmorAbsorb(DamageSource source, float damage)
    {
        var armor = (float)GetAttributeValue(EntityAttributes.Armor);
        var toughness = 2.0f + (float)GetAttributeValue(EntityAttributes.ArmorToughness) / 4.0f;
        var realArmor = Mth.Clamp(armor - damage / toughness, armor * 0.2f, 20.0f);
        return damage * (1.0f - realArmor / 25.0f);
    }

    //GetDamageAfterMagicAbsorb applies the resistance effect reduction, maps to vanilla getDamageAfterMagicAbsorb
    //Enchantment protection is not wired up, so only the resistance effect is applied
    protected virtual float GetDamageAfterMagicAbsorb(DamageSource source, float damage)
    {
        if (damage <= 0f) return 0f;
        if (Effects.Get(MobEffects.RESISTANCE) is { } resistance)
        {
            var absorb = 25 - (resistance.Amplifier + 1) * 5;
            damage = Math.Max(damage * absorb / 25.0f, 0f);
        }
        return damage;
    }

    //SetHealth directly sets health clamped to 0..MaxHealth, maps to vanilla setHealth
    public void SetHealth(float value)
    {
        Health = Math.Clamp(value, 0f, MaxHealth);
        //Health returning to a positive value counts as revival and re-allows the death flow
        if (Health > 0f)
        {
            _deathHandled = false;
            return;
        }
        TriggerDeath();
    }

    //Die hook when health reaches zero, maps to vanilla die; the entity loot table and equipment drops are resolved here
    protected virtual void Die()
    {
        if (Level is not ServerLevel serverLevel) return;
        var source = LastDamageSource ?? DamageSources().Generic();
        DropAllDeathLoot(serverLevel, source);
    }

    //DropAllDeathLoot drops the loot table, equipment and experience orb, maps to vanilla LivingEntity.dropAllDeathLoot
    public virtual void DropAllDeathLoot(ServerLevel serverLevel, DamageSource source)
    {
        var lootTable = Identifier.WithDefaultNamespace("entities/" + Id.Path);
        DropFromLootTable(serverLevel, lootTable, source, stack => SpawnAtLocation(serverLevel, stack));
        DropEquipment(serverLevel);
        if (XpReward > 0 && source.CausingEntity is Player
            && serverLevel.GameRules?.GetBool(GameRules.MobDrops) != false)
        {
            ExperienceOrb.Award(serverLevel, Pos, XpReward);
        }
    }

    //DropEquipment hook for dropping worn equipment on death, no-op for entities without equipment, maps to vanilla LivingEntity.dropEquipment
    public virtual void DropEquipment(ServerLevel level) { }

    //TriggerDeath fires the death hook only once, avoiding Hurt and SetHealth running the death flow twice
    private void TriggerDeath()
    {
        if (_deathHandled) return;
        _deathHandled = true;
        //Every active effect hears about the death before the death hook, which is where weaving/oozing/infested/wind charged fire
        //maps to vanilla triggerOnDeathMobEffects
        if (Level is NacreCraft.Storage.ServerLevel level)
            foreach (var instance in Effects.Map.Values.ToList())
                if (instance.Effect.Value is GameMobEffect mobEffect)
                    mobEffect.OnMobRemoved(level, this, instance.Amplifier, NacreCraft.Registry.RemovalReason.KILLED);
        Die();
        if (GetDeathSound() is { } deathSound) PlaySound(deathSound, GetSoundSource(), GetSoundVolume(), GetVoicePitch());
        RaiseDied();
    }

    //IsSensitiveToWater whether water or rain damages this entity, maps to vanilla LivingEntity.isSensitiveToWater
    public virtual bool IsSensitiveToWater => false;

    //IsInWaterOrRain whether the entity touches water or stands in rain under open sky, maps to vanilla isInWaterOrRain
    public bool IsInWaterOrRain(NacreCraft.Storage.ServerLevel level)
        => level.GetFluidState(BlockPosition()).IsWater
           || level.GetFluidState(BlockPosition().Offset(0, 1, 0)).IsWater
           || (level.IsRaining && level.CanSeeSky(BlockPosition()));

    //Tick runs the base tick then decays the invulnerability frames, mirrors invulnerableTime-- in vanilla LivingEntity.tick
    public override void Tick()
    {
        OAttackAnim = AttackAnim;
        base.Tick();
        TickFire();
        if (Level is NacreCraft.Storage.ServerLevel waterLevel && IsSensitiveToWater && !IsDeadOrDying
            && IsInWaterOrRain(waterLevel))
            HurtServer(waterLevel, DamageSources().Drown(), 1.0f);
        if (InvulnerableTime > 0) InvulnerableTime--;
        TickEffects();
        UpdateSwingTime();
        CalculateEntityAnimation(false);
        UpdateWaypointForMovement();
        if (OnGround && WalkAnimation.IsMoving && TickCount % 6 == 0 && GetStepSound() is { } stepSound)
            PlaySound(stepSound, GetSoundSource(), 0.15f, 1f);
    }

    //HasEntityTypeTag whether this entity's type belongs to an entity type tag
    protected bool HasEntityTypeTag(TagKey<EntityType<object>> tag)
        => Type is { } type
           && BuiltInRegistries.ENTITY_TYPE.Get(tag)?.Contains(BuiltInRegistries.ENTITY_TYPE.WrapAsHolder(type)) == true;

    //CauseFallDamage settles fall damage from the attributes, maps to vanilla LivingEntity.causeFallDamage
    public override bool CauseFallDamage(double fallDistance, float damageModifier)
    {
        if (!TakesFallDamage || HasEntityTypeTag(EntityTypeTags.FALL_DAMAGE_IMMUNE)) return false;
        var damage = CalculateFallDamage(fallDistance, damageModifier);
        return damage > 0 && Hurt(damage);
    }

    //CalculateFallDamage computes damage from fall distance, maps to vanilla LivingEntity.calculateFallDamage
    //The part beyond the safe distance is multiplied by the modifier and floored; within the safe distance it yields 0 or negative, meaning no damage
    protected int CalculateFallDamage(double fallDistance, float damageModifier)
        => Mth.Floor(((fallDistance + 1.0E-6) - SafeFallDistance) * damageModifier * FallDamageMultiplier);

    //ApplyKnockback applies knockback, maps to vanilla LivingEntity.knockback
    //Horizontal velocity is halved then a reversed push is added; on the ground vertical velocity becomes min(0.4, half the original + power) and in the air it is unchanged
    //Too-small direction components are randomized, matching vanilla's avoidance of purely vertical knockback
    public void ApplyKnockback(double power, double xd, double zd)
    {
        var effective = power * (1.0 - KnockbackResistance);
        if (effective <= 0.0) return;
        while (xd * xd + zd * zd < KnockbackDirectionEpsilon)
        {
            xd = (_random.NextDouble() - _random.NextDouble()) * 0.01;
            zd = (_random.NextDouble() - _random.NextDouble()) * 0.01;
        }
        var push = new Vec3(xd, 0.0, zd).Normalize().Multiply(effective);
        Velocity = new Vec3(
            Velocity.X / 2.0 - push.X,
            OnGround ? Math.Min(0.4, Velocity.Y / 2.0 + effective) : Velocity.Y,
            Velocity.Z / 2.0 - push.Z);
    }

    //KnockbackDirectionEpsilon minimum squared length of the knockback direction, maps to vanilla 9.999999747378752E-6
    //When the direction component is shorter than this it is randomized, so a purely vertical knockback does not pin the entity in place
    private const double KnockbackDirectionEpsilon = 9.999999747378752E-6;

    //Knockback applies knockback from a damage source, maps to vanilla LivingEntity.knockback(power, xd, zd, source, damage, comesFromEffect)
    //The resistance attribute is applied inside, so callers pass the raw power
    //The source, damage and comesFromEffect arguments only matter to subclasses that tune the push by the kind of hit
    public virtual void Knockback(double power, double xd, double zd, DamageSource source, float damage, bool comesFromEffect)
        => ApplyKnockback(power, xd, zd);

    //Knockback overload without the effect flag, maps to vanilla knockback(power, xd, zd, source, damage)
    public void Knockback(double power, double xd, double zd, DamageSource source, float damage)
        => Knockback(power, xd, zd, source, damage, false);

    //DealDefaultKnockback pushes the target away from where the damage came from, maps to vanilla dealDefaultKnockback
    //Vanilla asks a projectile for the horizontal knockback direction; that hook is not wired up here, so the source position is used for every source
    public void DealDefaultKnockback(DamageSource source, float damage, bool blocked)
    {
        double xd = 0.0;
        double zd = 0.0;
        if (source.DamageSourcePosition is { } position)
        {
            xd = position.X - Pos.X;
            zd = position.Z - Pos.Z;
        }
        Knockback(0.4, xd, zd, source, damage);
        if (!blocked) IndicateDamage(xd, zd);
    }

    //IndicateDamage feeds the hurt direction back to the entity; the base does nothing, maps to vanilla indicateDamage
    public virtual void IndicateDamage(double xd, double zd) { }

    //IsTransmittingWaypoint whether the transmit range attribute is positive, maps to vanilla isTransmittingWaypoint
    public bool IsTransmittingWaypoint() => GetAttributeValue(EntityAttributes.WaypointTransmitRange) > 0.0;

    //MakeWaypointConnectionWith picks the packet shape for one receiver, maps to vanilla makeWaypointConnectionWith
    public Optional<WaypointTransmitter.Connection> MakeWaypointConnectionWith(ServerPlayer player)
    {
        if (TickCount == 0 || ReferenceEquals(player, this)) return Optional<WaypointTransmitter.Connection>.Empty();
        if (WaypointTransmitter.DoesSourceIgnoreReceiver(this, player)) return Optional<WaypointTransmitter.Connection>.Empty();
        var icon = _locatorBarIcon.CloneAndAssignStyle(this);
        if (WaypointTransmitter.IsReallyFar(this, player))
            return Optional<WaypointTransmitter.Connection>.Of(new WaypointTransmitter.EntityAzimuthConnection(this, icon, player));
        if (!WaypointTransmitter.IsChunkVisible(WaypointTransmitter.ChunkOf(this), player))
            return Optional<WaypointTransmitter.Connection>.Of(new WaypointTransmitter.EntityChunkConnection(this, icon, player));
        return Optional<WaypointTransmitter.Connection>.Of(new WaypointTransmitter.EntityBlockConnection(this, icon, player));
    }

    //WaypointIcon the icon other players see, maps to vanilla waypointIcon
    public Waypoint.Icon WaypointIcon() => _locatorBarIcon;

    //UpdateWaypointForMovement refreshes this source's connections after it moves, maps to the setPos updateWaypoint call
    //The entity layer has no level callback, so the tick loop drives it; an unchanged position sends nothing
    public void UpdateWaypointForMovement()
    {
        if (!IsTransmittingWaypoint()) return;
        if (Level is not NacreCraft.Storage.PersistentServerLevel level) return;
        NacreCraft.Game.Server.Waypoints.WaypointManagers.Get(level).UpdateWaypoint(this);
    }

    //AddAdditionalSaveData writes health, attributes and the locator bar icon, maps to the living part of vanilla LivingEntity.addAdditionalSaveData
    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        tag.PutFloat("Health", Health);
        _attributes.WriteTo(tag);
        var icon = Waypoint.Icon.CODEC.EncodeStart(NbtOps.Instance, _locatorBarIcon);
        if (icon.Result().IsPresent) tag.Put("locator_bar_icon", icon.Result().Get());
        base.AddAdditionalSaveData(tag);
    }

    //ReadAdditionalSaveData reads health, attributes and the icon back; a missing field keeps the current value
    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        if (tag.GetFloat("Health") is { } health) SetHealth(health.Value);
        _attributes.ReadFrom(tag);
        _locatorBarIcon = tag.GetCompound("locator_bar_icon") is { } iconTag
            ? Waypoint.Icon.CODEC.Parse(NbtOps.Instance, iconTag).Result().OrElse(new Waypoint.Icon())
            : new Waypoint.Icon();
        base.ReadAdditionalSaveData(tag);
    }
}
