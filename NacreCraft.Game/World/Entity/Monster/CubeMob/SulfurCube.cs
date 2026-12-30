using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Particle;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;
using EntityAttribute = NacreCraft.Registry.EntityAttribute.Attributes;

namespace NacreCraft.Game.World.Entity.Monster;

//SulfurCube a cube mob that swallows blocks, takes on their archetype and can be bucketed, maps to vanilla net.minecraft.world.entity.monster.cubemob.SulfurCube
public sealed class SulfurCube : AbstractCubeMob, Bucketable, Shearable
{
    public const int MaxSize = 2;
    public const int MinSize = 1;
    public const int PickupTimerDuration = 100;
    public const float PlayerPushSpeedScale = 0.3f;
    public const float VehiclePushSpeedScale = 0.16f;
    public const float VerticalPushMultiplier = 0.3f;

    private static readonly EntityDataAccessor<bool> DataFromBucket = new(20, EntityDataSerializers.BooleanId);
    private static readonly EntityDataAccessor<int> DataMaxFuse = new(19, EntityDataSerializers.IntId);

    private int _pickupTimer;
    private int _pushSoundCooldown;
    private bool _floatsInLiquids;
    private Optional<SulfurCubeArchetype.ExplosionData> _explosionData = Optional<SulfurCubeArchetype.ExplosionData>.Empty();
    private SulfurCubeArchetype.KnockbackModifiers _knockbackModifier = SulfurCubeArchetype.DefaultKnockbackModifiers;
    private SulfurCubeArchetype.SoundSettings _soundSettings = SulfurCubeArchetype.DefaultSoundSettings;
    private int _fuse = -1;
    private List<SulfurCubeArchetype.ContactDamage> _contactDamages = new();
    private ItemEntity? _itemTarget;

    public SulfurCube(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataFromBucket, false);
        SyncedData.Define(DataMaxFuse, -1);
        MoveControl = new SulfurCubeMobMoveControl(this);
    }

    public bool FromBucket() => SyncedData.Get(DataFromBucket);

    public void SetFromBucket(bool fromBucket) => SyncedData.Set(DataFromBucket, fromBucket);

    public int GetFuse() => _fuse;

    public bool IsPrimed() => _fuse >= 0;

    protected override void AddBehaviourGoals()
    {
        GoalSelector.AddGoal(2, new SulfurCubeTemptGoal(this, 1.0,
            stack => IsBaby ? stack.Is(ItemTags.SulfurCubeFood) : IsSwallowableItem(stack), false, 1.0));
        GoalSelector.AddGoal(3, new SulfurCubeSearchForItemsGoal(this));
    }

    protected override void AddTargetingGoals() { }

    protected override bool IsDealsDamage => false;

    public SoundEvent GetPickupSound() => SoundEvents.BucketFillSulfurCube;

    public ItemStack GetBucketItemStack()
    {
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("sulfur_cube_bucket"))
                   ?? throw new InvalidOperationException("Missing item sulfur_cube_bucket");
        return new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
    }

    public void SaveToBucketTag(ItemStack bucket)
    {
        Bucketable.SaveDefaultDataToBucketTag(this, bucket);
        var body = GetItemBySlot(EquipmentSlot.BODY);
        if (!body.IsEmpty())
            bucket.Set<object>(DataComponents.SULFUR_CUBE_CONTENT, SulfurCubeContent.OfNonEmpty(body));
        var existing = bucket.Get(DataComponents.BUCKET_ENTITY_DATA) as CustomData ?? CustomData.Empty;
        var updated = existing.Update(tag =>
        {
            tag.PutInt("age", GetAge());
            tag.PutBoolean("age_locked", IsAgeLocked());
        });
        if (!updated.IsEmpty) bucket.Set(DataComponents.BUCKET_ENTITY_DATA, updated);
    }

    public void LoadFromBucketTag(CompoundTag tag)
    {
        var age = tag.GetIntOr("age", 0);
        SetAge(age);
        SetSize(IsBaby ? 1 : 2, false);
        Bucketable.LoadDefaultDataFromBucketTag(this, tag);
        SetAge(age);
        SetAgeLocked(tag.GetBooleanOr("age_locked", false));
    }

    bool Bucketable.CanBePickedUpWithBucket(ItemStack itemStack)
        => !itemStack.IsEmpty() && itemStack.GetItem().Id == Identifier.WithDefaultNamespace("bucket");

    public override bool CanBeLeashed() => HasBodyItem();

    public override bool RequiresCustomPersistence()
        => base.RequiresCustomPersistence() || HasBodyItem() || FromBucket();

    public override bool CanFreeze => !HasBodyItem() && base.CanFreeze;

    public override double MaxUpStep => HasBodyItem() ? 0.0 : base.MaxUpStep;

    public override bool CheckSpawnObstruction(ServerLevel level)
    {
        var collision = new NacreCraft.Game.World.Phys.Collision.LevelCollisionGetter(level,
            level.MinBuildHeight >> 4, (level.MaxBuildHeight - level.MinBuildHeight) >> 4);
        return collision.IsUnobstructed(this, NacreCraft.Primitives.Phys.Shapes.Create(BoundingBox));
    }

    public bool HasBodyItem() => !GetItemBySlot(EquipmentSlot.BODY).IsEmpty();

    //GetFluidJumpThreshold the cube floats once a fifth of its height is submerged, maps to vanilla SulfurCube.getFluidJumpThreshold
    public override double GetFluidJumpThreshold() => Height * 0.2;

    public bool CanExplode() => _explosionData.IsPresent && IsAlive() && !IsPrimed();

    public List<SulfurCubeArchetype> MatchingArchetypes(ItemStack stack)
    {
        var result = new List<SulfurCubeArchetype>();
        if (stack.IsEmpty()) return result;
        var holder = BuiltInRegistries.ITEM.WrapAsHolder(stack.GetItem());
        foreach (var (_, value) in BuiltInRegistries.SULFUR_CUBE_ARCHETYPE.EntrySet)
        {
            if (value is SulfurCubeArchetype archetype && archetype.items.Contains(holder)) result.Add(archetype);
        }
        return result;
    }

    public override void Tick()
    {
        TickFuse();
        PrimeWhenOnPoweredPosition();
        base.Tick();
        if (_pickupTimer > 0) _pickupTimer--;
        if (_pushSoundCooldown > 0) _pushSoundCooldown--;
    }

    private void TickFuse()
    {
        if (_fuse > 0) _fuse--;
        if (!_explosionData.IsPresent) return;
        if (_fuse != 0) return;
        if (this is Leashable leashable) leashable.DropLeash();
        if (Level is ServerLevel level)
        {
            var rules = level.GameRules;
            if (rules?.GetBool(GameRules.TntExplodes) != false)
            {
                var interaction = rules?.GetBool(GameRules.MobGriefing) != false
                    ? BlockInteraction.Destroy
                    : BlockInteraction.Keep;
                var data = _explosionData.Get();
                new ServerExplosion(level, this, null, null,
                    new Vec3(Pos.X, Pos.Y + 0.0625, Pos.Z), data.Power, data.CausesFire, interaction).Explode();
            }
        }
        TriggerDeathMobEffects();
        Discard();
    }

    private void TriggerDeathMobEffects()
    {
        if (Level is not ServerLevel level) return;
        foreach (var instance in GetActiveEffectsMap().Values.ToList())
            if (instance.Effect.Value is NacreCraft.Game.World.Effect.MobEffect mobEffect)
                mobEffect.OnMobRemoved(level, this, instance.Amplifier, NacreCraft.Registry.RemovalReason.KILLED);
    }

    private void PrimeWhenOnPoweredPosition()
    {
        if (Level is ServerLevel level && CanExplode() && level.HasNeighborSignal(BlockPosition()))
            PrimeTime(false);
    }

    public bool PrimeTime(bool imminent)
    {
        if (!_explosionData.IsPresent || !IsAlive() || Level is not ServerLevel level) return false;
        if (level.GameRules?.GetBool(GameRules.TntExplodes) == false || IsPrimed()) return false;
        var fuse = _explosionData.Get().Fuse;
        var fuseTime = imminent ? PrimedTnt.GetRandomShortFuse(fuse, GetRandom()) : fuse;
        SetInvulnerable(true);
        _fuse = fuseTime;
        SyncedData.Set(DataMaxFuse, fuseTime);
        PlaySound(SoundEvents.TntPrimed, GetSoundVolume(), GetSoundPitch());
        level.GameEvent(this, GameEvent.PrimeFuse, BlockPosition());
        return true;
    }

    public static bool CheckSulfurCubeSpawnRules(EntityType<object> type, ServerLevel level,
        EntitySpawnReason spawnReason, BlockPos pos, NacreCraft.Util.Random.RandomSource random) => true;

    protected override void SetSpawnSize(ServerLevel level)
    {
        if (IsBaby) SetSize(1, true);
        else SetSize(2, true);
    }

    protected override void AgeBoundaryReached()
    {
        base.AgeBoundaryReached();
        if (!IsBaby) SetSizeSafe(2, true);
    }

    protected override void SetCubeMobHealth(int actualSize)
    {
        Attributes?.GetInstance(EntityAttribute.MaxHealth)?.SetBaseValue(4 * actualSize);
    }

    private void SetSizeSafe(int size, bool updateHealth) => base.SetSize(size, updateHealth);

    public override void SetSize(int size, bool updateHealth)
    {
        base.SetSize(size, updateHealth);
        if (updateHealth && size == 1 && !IsBaby) IsBaby = true;
    }

    protected override void SetUpSplitCube(AbstractCubeMob cubeMob, int halfSize, float xd, float zd)
    {
        base.SetUpSplitCube(cubeMob, halfSize, xd, zd);
        cubeMob.IsBaby = true;
    }

    protected override int GetSplitCount() => IsPrimed() ? 0 : 2;

    public override AgeableMob? GetBreedOffspring(ServerLevel level, AgeableMob partner)
    {
        if (EntityTypes.SULFUR_CUBE.Create(level) is not SulfurCube cube) return null;
        cube.SetSize(1, true);
        return cube;
    }

    protected override object? GetParticleType() => ParticleTypes.SulfurCubeGoo;

    protected override SoundEvent GetSquishSound()
    {
        if (IsTiny()) return SoundEvents.SulfurCubeSmallSquish;
        return HasBodyItem() ? SoundEvents.SulfurCubeBounce : SoundEvents.SulfurCubeSquish;
    }

    protected override SoundEvent GetJumpSound()
        => IsTiny() ? SoundEvents.SulfurCubeSmallJump : SoundEvents.SulfurCubeJump;

    public override SoundEvent? GetHurtSound(DamageSource source)
        => IsTiny() ? SoundEvents.SulfurCubeSmallHurt : SoundEvents.SulfurCubeHurt;

    public override SoundEvent? GetDeathSound()
        => IsTiny() ? SoundEvents.SulfurCubeSmallDeath : SoundEvents.SulfurCubeDeath;

    public override SoundSource GetSoundSource() => SoundSource.Neutral;

    public override bool HurtServer(ServerLevel level, DamageSource source, float amount)
    {
        if (HasBodyItem())
        {
            if (CanExplode() && !IsPrimed())
            {
                if (source.Is(DamageTypeTags.IS_FIRE)
                    || (source.DirectEntity is AbstractArrow arrow && arrow.IsOnFire))
                    PrimeTime(false);
                else if (source.Is(DamageTypeTags.IS_EXPLOSION)) PrimeTime(true);
            }
            if (source.Is(DamageTypeTags.SULFUR_CUBE_WITH_BLOCK_IMMUNE_TO))
            {
                if (!source.Is(DamageTypeTags.NO_KNOCKBACK)) DealDefaultKnockback(source, amount, true);
                return true;
            }
        }
        return base.HurtServer(level, source, amount);
    }

    public override void ApplyImplicitComponents(DataComponentGetter components)
    {
        base.ApplyImplicitComponents(components);
        if (components.Get<object>(DataComponents.SULFUR_CUBE_CONTENT) is SulfurCubeContent content)
            SetItemSlot(EquipmentSlot.BODY, content.AbsorbedBlockItemStack.Create());
    }

    public override EquipmentSlot GetEquipmentSlotForItem(ItemStack itemStack)
        => IsSwallowableItem(itemStack) ? EquipmentSlot.BODY : base.GetEquipmentSlotForItem(itemStack);

    protected internal override void OnEquipmentSlotChanged(EquipmentSlot slot, ItemStack oldStack, ItemStack newStack)
    {
        base.OnEquipmentSlotChanged(slot, oldStack, newStack);
        if (slot == EquipmentSlot.BODY) UpdateArchetype(oldStack, newStack);
    }

    private void UpdateArchetype(ItemStack previous, ItemStack current)
    {
        if (previous.IsSameItemAndComponentsAs(current)) return;
        foreach (var archetype in MatchingArchetypes(previous))
        foreach (var entry in archetype.attributeModifiers)
            Attributes?.GetInstance(entry.Attribute.Value)?.RemoveModifier(entry.Modifier.Id);

        _floatsInLiquids = false;
        _explosionData = Optional<SulfurCubeArchetype.ExplosionData>.Empty();
        _contactDamages.Clear();
        _knockbackModifier = SulfurCubeArchetype.DefaultKnockbackModifiers;
        _soundSettings = SulfurCubeArchetype.DefaultSoundSettings;

        foreach (var archetype in MatchingArchetypes(current))
        {
            if (archetype.buoyant) _floatsInLiquids = true;
            if (archetype.explosion.IsPresent) _explosionData = archetype.explosion;
            if (archetype.contactDamage.IsPresent) _contactDamages.Add(archetype.contactDamage.Get());
            _knockbackModifier = archetype.knockbackModifiers;
            _soundSettings = archetype.soundSettings;
            foreach (var entry in archetype.attributeModifiers)
            {
                var instance = Attributes?.GetInstance(entry.Attribute.Value);
                if (instance is null) continue;
                instance.RemoveModifier(entry.Modifier.Id);
                instance.AddTransientModifier(entry.Modifier);
            }
        }
        if (HasBodyItem()) SetSpeed(0f);
    }

    private static bool IsSwallowableItem(ItemStack stack) => stack.Is(ItemTags.SulfurCubeSwallowable);

    public override InteractionResult MobInteract(Player player, InteractionHand hand)
    {
        var held = player.GetItemInHand(hand);
        if (IsBaby)
        {
            if (held.Is(ItemTags.SulfurCubeFood))
            {
                if (Level is ServerLevel)
                {
                    var age = GetAge();
                    var speedUp = AgeableMob.GetSpeedUpSecondsWhenFeeding(-age);
                    held.Shrink(1);
                    AgeUp(speedUp, true);
                    PlaySound(SoundEvents.SulfurCubeSmallEat, GetSoundVolume(), GetSoundPitch());
                }
                return InteractionResult.SuccessServer;
            }
            return Bucketable.TryBucketMobPickup(player, hand, this) ?? base.MobInteract(player, hand);
        }
        if (IsPrimed()) return InteractionResult.Pass;
        if (CanExplode() && (held.GetItem().Id == Identifier.WithDefaultNamespace("flint_and_steel")
                             || held.GetItem().Id == Identifier.WithDefaultNamespace("fire_charge")))
        {
            if (Level is ServerLevel && PrimeTime(false))
            {
                ItemUtils.HurtAndBreak(held, 1, player);
                return InteractionResult.SuccessServer;
            }
            return InteractionResult.Pass;
        }
        if (held.GetItem().Id == Identifier.WithDefaultNamespace("shears") && ReadyForShearing())
        {
            if (Level is ServerLevel level)
            {
                var sheared = GetItemBySlot(EquipmentSlot.BODY);
                Shear(level, SoundSource.Players, held);
                level.GameEvent(player, GameEvent.Shear, BlockPosition());
                ItemUtils.HurtAndBreak(held, 1, player);
            }
            return InteractionResult.SuccessServer;
        }
        if (IsSwallowableItem(held))
        {
            if (EquipItem(held))
            {
                if (Level is ServerLevel) held.Shrink(1);
                if (Level is ServerLevel level) level.GameEvent(player, GameEvent.EntityInteract, BlockPosition());
                return InteractionResult.SuccessServer;
            }
            return InteractionResult.Pass;
        }
        return Bucketable.TryBucketMobPickup(player, hand, this) ?? base.MobInteract(player, hand);
    }

    public bool EquipItem(ItemStack heldItem)
    {
        if (IsBaby) return false;
        if (HasBodyItem())
        {
            var existing = GetItemBySlot(EquipmentSlot.BODY);
            if (existing.GetItem().Id == heldItem.GetItem().Id) return false;
            if (Level is ServerLevel level)
                SpawnAtLocation(level, existing, (float)(Height / 2.0));
        }
        if (Level is ServerLevel)
            SetItemSlot(EquipmentSlot.BODY, heldItem.CopyWithCount(1));
        PlaySound(SoundEvents.SulfurCubeAbsorb, GetSoundVolume(), GetSoundPitch());
        return true;
    }

    private void ApplyContactDamage(NacreCraft.Registry.Entity entity)
    {
        if (Level is not ServerLevel level || entity is not LivingEntity living) return;
        foreach (var damage in _contactDamages)
        {
            var sourceEntity = damage.AttributeToSource ? this : null;
            var source = new DamageSource(damage.DamageType, sourceEntity, sourceEntity);
            living.HurtServer(level, source, damage.Amount.Sample(GetRandom()));
        }
    }

    public override void DoPush(NacreCraft.Registry.Entity entity)
    {
        base.DoPush(entity);
        ApplyContactDamage(entity);
    }

    public override void PlayerTouch(Player player)
    {
        base.PlayerTouch(player);
        PlayerPush(player);
    }

    private void PlayerPush(Player player)
    {
        if (!HasBodyItem()) return;
        var pusher = player.IsPassenger && player.Vehicle is { } vehicle ? vehicle : player;
        var cubeToPusher = Pos.Subtract(pusher.Pos);
        var horizontal = Math.Sqrt(cubeToPusher.X * cubeToPusher.X + cubeToPusher.Z * cubeToPusher.Z);
        if (horizontal >= 1.3 || pusher.Pos.Y > Pos.Y + Height || pusher.Pos.Y + pusher.Height <= Pos.Y) return;
        var knockback = Math.Max(0.0, 1.0 - KnockbackResistance);
        var direction = horizontal > 1.0E-7
            ? new Vec3(cubeToPusher.X / horizontal, 0, cubeToPusher.Z / horizontal)
            : Vec3.Zero;
        direction = direction.Multiply(knockback);
        var pushSpeedScale = player.IsPassenger ? VehiclePushSpeedScale : PlayerPushSpeedScale;
        var pusherVelocity = pusher.Velocity;
        var pusherSpeed = Math.Sqrt(pusherVelocity.X * pusherVelocity.X + pusherVelocity.Z * pusherVelocity.Z);
        var speed = Math.Clamp(pusherSpeed * 2.0 * pushSpeedScale, 0.0, 0.5);
        var pushVelocity = new Vec3(direction.X, OnGround ? knockback * VerticalPushMultiplier : 0.0, direction.Z).Multiply(speed);
        var threshold = _soundSettings.PushSoundImpulseThreshold;
        if (pushVelocity.LengthSqr() > threshold * threshold && _pushSoundCooldown <= 0)
        {
            _pushSoundCooldown = (int)(_soundSettings.PushSoundCooldown * 20f);
            PlaySound(_soundSettings.PushSound.Value, GetSoundVolume(), GetSoundPitch());
        }
        AddDeltaMovement(pushVelocity);
        ApplyContactDamage(player);
    }

    public override void Knockback(double power, double xd, double zd, DamageSource source, float damage, bool comesFromEffect)
    {
        var attacker = source.CausingEntity;
        if (attacker is null || !HasBodyItem())
        {
            base.Knockback(power, xd, zd, source, damage, comesFromEffect);
            return;
        }
        var box = BoundingBox;
        var center = new Vec3((box.Min.X + box.Max.X) / 2.0, (box.Min.Y + box.Max.Y) / 2.0,
            (box.Min.Z + box.Max.Z) / 2.0);
        var attackerPosition = attacker.GetEyePosition();
        var attackerAim = attacker.GetViewVector(1f);
        if (attackerAim.LengthSqr() > 1.0E-7) attackerAim = attackerAim.Normalize();
        var attackerToTarget = center.Subtract(attackerPosition);
        if (attackerToTarget.LengthSqr() > 1.0E-7)
        {
            attackerToTarget = attackerToTarget.Normalize();
            var angleDiff = Math.Atan2(
                attackerAim.X * attackerToTarget.Z - attackerAim.Z * attackerToTarget.X,
                attackerAim.X * attackerToTarget.X + attackerAim.Z * attackerToTarget.Z) * 1.6;
            var cos = Math.Cos(angleDiff);
            var sin = Math.Sin(angleDiff);
            var rotatedX = xd * cos - zd * sin;
            var rotatedZ = xd * sin + zd * cos;
            xd = rotatedX;
            zd = rotatedZ;
        }
        var multiplier = (float)(Math.Sqrt(damage) * (comesFromEffect ? power * 0.25f : 1.0));
        var horizontalPower = _knockbackModifier.HorizontalPower * multiplier * (float)(1.0 - KnockbackResistance) * 0.4f;
        var verticalPower = _knockbackModifier.VerticalPower * multiplier * (float)(1.0 - KnockbackResistance);
        horizontalPower = Math.Clamp(horizontalPower, -128f, 128f);
        verticalPower = Math.Clamp(verticalPower, -128f, 128f);
        var length = Math.Sqrt(xd * xd + zd * zd);
        if (length < 1.0E-7)
        {
            xd = (GetRandom().NextFloat() - GetRandom().NextFloat()) * 0.01;
            zd = (GetRandom().NextFloat() - GetRandom().NextFloat()) * 0.01;
            length = Math.Sqrt(xd * xd + zd * zd);
        }
        Velocity = new Vec3(Velocity.X - xd / length * horizontalPower,
            Velocity.Y + verticalPower * 1.2, Velocity.Z - zd / length * horizontalPower);
        PlaySound(_soundSettings.HitSound.Value, GetSoundVolume(), GetSoundPitch());
    }

    public override bool KilledEntity(ServerLevel level, LivingEntity entity, DamageSource source) => base.KilledEntity(level, entity, source);

    public void Shear(ServerLevel level, SoundSource source, ItemStack tool)
    {
        if (!ReadyForShearing()) return;
        var body = GetItemBySlot(EquipmentSlot.BODY);
        SetItemSlot(EquipmentSlot.BODY, ItemStack.Empty);
        var offset = (float)(Height / 2.0);
        SpawnAtLocation(level, body, offset);
        PlaySound(SoundEvents.SulfurCubeEject, GetSoundVolume(), GetSoundPitch());
        _pickupTimer = PickupTimerDuration;
    }

    public bool ReadyForShearing() => HasBodyItem();

    public override bool WantsToPickUp(ServerLevel level, ItemStack stack)
        => !HasBodyItem() && !IsBaby && IsSwallowableItem(stack);

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level || IsBaby || NoAi) return;
        if (HasBodyItem())
        {
            if (MoveControl is CubeMobMoveControl control) control.SetWantedMovement(0.0);
            return;
        }
        if (_pickupTimer > 0 || IsPrimed()) return;
        if (_itemTarget is null || _itemTarget.IsRemoved || _itemTarget.Item.IsEmpty()
            || _itemTarget.HasPickUpDelay || !IsSwallowableItem(_itemTarget.Item))
        {
            _itemTarget = FindNearbyItem(level);
        }
        if (_itemTarget is null) return;
        var dx = _itemTarget.Pos.X - Pos.X;
        var dy = _itemTarget.Pos.Y - Pos.Y;
        var dz = _itemTarget.Pos.Z - Pos.Z;
        if (dx * dx + dz * dz < 2.25 && Math.Abs(dy) < 1.5)
        {
            var stack = _itemTarget.Item;
            var one = stack.Split(1);
            SetItemSlot(EquipmentSlot.BODY, one);
            PlaySound(SoundEvents.SulfurCubeAbsorb, GetSoundVolume(), GetSoundPitch());
            SetGuaranteedDrop(EquipmentSlot.BODY);
            if (stack.IsEmpty()) _itemTarget.Discard();
            _itemTarget = null;
            return;
        }
        if (MoveControl is CubeMobMoveControl move)
        {
            var yaw = (float)(Mth.Atan2(dz, dx) * (180.0 / Math.PI)) - 90f;
            move.SetDirection(yaw, true);
            move.SetWantedMovement(1.0);
        }
    }

    private ItemEntity? FindNearbyItem(ServerLevel level)
    {
        ItemEntity? nearest = null;
        var closest = double.MaxValue;
        foreach (var item in level.GetEntitiesOfClass<ItemEntity>(BoundingBox.Inflate(8.0, 8.0, 8.0),
                     e => !e.IsRemoved && !e.HasPickUpDelay && !e.Item.IsEmpty() && IsSwallowableItem(e.Item)))
        {
            var distance = Pos.DistanceToSqr(item.Pos);
            if (distance >= closest) continue;
            closest = distance;
            nearest = item;
        }
        return nearest;
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("pickup_timer", _pickupTimer);
        tag.PutBoolean("from_bucket", FromBucket());
        tag.PutInt("fuse", _fuse);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        _pickupTimer = tag.GetIntOr("pickup_timer", 0);
        SetFromBucket(tag.GetBooleanOr("from_bucket", false));
        _fuse = tag.GetIntOr("fuse", -1);
        SyncedData.Set(DataMaxFuse, _fuse);
        base.ReadAdditionalSaveData(tag);
    }

    private sealed class SulfurCubeMobMoveControl : CubeMobMoveControl
    {
        private readonly SulfurCube _cube;

        public SulfurCubeMobMoveControl(SulfurCube cube) : base(cube) => _cube = cube;

        public override void Tick()
        {
            if (!_cube.HasBodyItem()) base.Tick();
        }
    }

    private sealed class SulfurCubeTemptGoal : TemptGoal
    {
        private readonly SulfurCube _cube;

        public SulfurCubeTemptGoal(SulfurCube cube, double speedModifier, Func<ItemStack, bool> items,
            bool canScare, double stopDistance) : base(cube, speedModifier, items, canScare, stopDistance)
        {
            _cube = cube;
            SetFlags(Flag.Look);
        }

        protected override void StopNavigation() => SetCubeWanted(0.0);

        protected override void NavigateTowards(Player player)
        {
            Mob.GetLookControl().SetLookAt(player, 10f, 10f);
            if (_cube.MoveControl is CubeMobMoveControl move)
            {
                move.SetDirection(Mob.YRot, true);
                move.SetWantedMovement(1.0);
            }
        }

        private void SetCubeWanted(double value)
        {
            if (_cube.MoveControl is CubeMobMoveControl move) move.SetWantedMovement(value);
        }
    }

    private sealed class SulfurCubeSearchForItemsGoal : Goal
    {
        private readonly SulfurCube _cube;
        private ItemEntity? _target;

        public SulfurCubeSearchForItemsGoal(SulfurCube cube)
        {
            _cube = cube;
            SetFlags(Flag.Look);
        }

        public override bool CanUse()
        {
            if (_cube.IsBaby || _cube._pickupTimer > 0 || _cube.Level is not ServerLevel level) return false;
            _target = null;
            var closest = double.MaxValue;
            foreach (var item in level.GetEntitiesOfClass<ItemEntity>(_cube.BoundingBox.Inflate(8.0, 8.0, 8.0),
                         e => !e.IsRemoved && !e.HasPickUpDelay && !e.Item.IsEmpty() && IsSwallowableItem(e.Item)))
            {
                if (_cube.HasBodyItem()) return false;
                var distance = _cube.Pos.DistanceToSqr(item.Pos);
                if (distance >= closest) continue;
                closest = distance;
                _target = item;
            }
            return _target is not null;
        }

        public override void Tick()
        {
            if (_target is null) return;
            _cube.GetLookControl().SetLookAt(_target, 10f, 10f);
            if (_cube.MoveControl is CubeMobMoveControl move)
            {
                move.SetDirection(_cube.YRot, true);
                move.SetWantedMovement(1.0);
            }
        }
    }
}
