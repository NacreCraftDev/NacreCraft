using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items.Enchanting;
using NacreCraft.Game.World.Items.Equipment;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Particle;
using NacreCraft.Network.Protocol.Common;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;
using AttributeMap = NacreCraft.Registry.EntityAttribute.AttributeMap;
using AttributeSupplier = NacreCraft.Registry.EntityAttribute.AttributeSupplier;
using ChatComponent = NacreCraft.Network.Chat.Component;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;

namespace NacreCraft.Game.World.Entity.Decoration;

//LeashFenceKnotEntity a fence knot holding leads, maps to vanilla net.minecraft.world.entity.decoration.LeashFenceKnotEntity
//The leashable scan and knot lookup are left to the leash layer; the knot position and item drop are ported
public sealed class LeashFenceKnotEntity : BlockAttachedEntity
{
    private readonly EntityType<object> _type;

    public LeashFenceKnotEntity(EntityType<object> type, BlockPos pos) : base(pos)
    {
        _type = type;
        RecalculateBoundingBox();
    }

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    public override bool IsPickable => true;

    protected override void RecalculateBoundingBox()
        => Pos = new Vec3(AttachedPos.X + 0.5, AttachedPos.Y + 0.5, AttachedPos.Z + 0.5);

    public override bool Survives() => true;

    public override void DropItem(ServerLevel level, NacreCraft.Registry.Entity? causedBy)
    {
        var lead = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("lead"));
        if (lead is null) return;
        level.AddEntity(new ItemEntity(EntityTypes.ITEM, Pos.X, Pos.Y, Pos.Z,
            new ItemStack(lead.BuiltInRegistryHolder, 1, DataComponentPatch.Empty)));
    }

    public static LeashFenceKnotEntity? GetKnot(ServerLevel level, BlockPos pos)
        => level.GetEntitiesOfClass<LeashFenceKnotEntity>(
                new AABB(pos.X, pos.Y, pos.Z, pos.X + 1, pos.Y + 1, pos.Z + 1))
            .FirstOrDefault();

    public static LeashFenceKnotEntity CreateKnot(ServerLevel level, BlockPos pos)
    {
        var knot = new LeashFenceKnotEntity(EntityTypes.LEASH_KNOT, pos) { Level = level };
        level.AddEntity(knot);
        return knot;
    }

    //GetPickResult the knot is picked as a lead, maps to vanilla getPickResult
    public ItemStack GetPickResult()
        => new(BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("lead"))!.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);

    //PlayPlacementSound plays the tie sound, maps to vanilla playPlacementSound
    public void PlayPlacementSound()
    {
        if (Level is ServerLevel level)
            level.PlaySound(SoundEvents.LeadTied, SoundSource.Blocks, BlockPosition(), 1f, 1f);
    }

    //Interact ties mobs leashed to the player onto this knot and releases them when empty-handed, maps to vanilla LeashFenceKnotEntity.interact
    public InteractionResult Interact(Player player, InteractionHand hand)
    {
        if (Level is not ServerLevel level) return InteractionResult.Pass;
        var held = player.GetItemInHand(hand);
        if (held.GetItem() is ShearsItem)
        {
            var sheared = DropAllLeashConnections(player);
            if (sheared) return InteractionResult.Success;
        }
        var attached = false;
        foreach (var candidate in level.GetEntitiesOfClass<LivingEntity>(BoundingBox.Inflate(16.0, 16.0, 16.0)))
        {
            if (candidate is not Leashable leashable) continue;
            if (!ReferenceEquals(leashable.GetLeashHolder(), player)) continue;
            if (!leashable.CanHaveALeashAttachedTo(this)) continue;
            leashable.SetLeashedTo(this, true);
            attached = true;
        }
        var anyDropped = false;
        if (!attached && !player.IsSecondaryUseActive())
        {
            foreach (var candidate in level.GetEntitiesOfClass<LivingEntity>(BoundingBox.Inflate(16.0, 16.0, 16.0)))
            {
                if (candidate is not Leashable leashable) continue;
                if (!ReferenceEquals(leashable.GetLeashHolder(), this)) continue;
                if (!leashable.CanHaveALeashAttachedTo(player)) continue;
                leashable.SetLeashedTo(player, true);
                anyDropped = true;
            }
        }
        if (attached || anyDropped)
        {
            level.PlaySound(SoundEvents.LeadTied, SoundSource.Blocks, BlockPosition(), 1f, 1f);
            return InteractionResult.Success;
        }
        return InteractionResult.Pass;
    }

    //DropAllLeashConnections detaches all mobs tied to this knot, maps to vanilla dropAllLeashConnections
    private bool DropAllLeashConnections(Player player)
    {
        if (Level is not ServerLevel level) return false;
        var dropped = false;
        foreach (var candidate in level.GetEntitiesOfClass<LivingEntity>(BoundingBox.Inflate(16.0, 16.0, 16.0)))
        {
            if (candidate is not Leashable leashable) continue;
            if (!ReferenceEquals(leashable.GetLeashHolder(), this)) continue;
            leashable.DropLeash();
            dropped = true;
        }
        if (dropped)
            level.PlaySound(SoundEvents.ShearsSnip, SoundSource.Blocks, BlockPosition(), 1f, 1f);
        return dropped;
    }
}

//ArmorStand an armor stand, maps to vanilla net.minecraft.world.entity.decoration.ArmorStand
//The client flags, six part poses, equipment interaction, incremental breaking, loot and persistence are ported
public sealed class ArmorStand : LivingEntity
{
    public const int WOBBLE_TIME = 5;
    public const int DISABLE_TAKING_OFFSET = 8;
    public const int DISABLE_PUTTING_OFFSET = 16;
    public const int CLIENT_FLAG_SMALL = 1;
    public const int CLIENT_FLAG_SHOW_ARMS = 4;
    public const int CLIENT_FLAG_NO_BASEPLATE = 8;
    public const int CLIENT_FLAG_MARKER = 16;

    private const bool ENABLE_ARMS = true;
    private const bool DEFAULT_INVISIBLE = false;
    private const int DEFAULT_DISABLED_SLOTS = 0;
    private const bool DEFAULT_SMALL = false;
    private const bool DEFAULT_SHOW_ARMS = false;
    private const bool DEFAULT_NO_BASE_PLATE = false;
    private const bool DEFAULT_MARKER = false;

    public static readonly Rotations DEFAULT_HEAD_POSE = new(0f, 0f, 0f);
    public static readonly Rotations DEFAULT_BODY_POSE = new(0f, 0f, 0f);
    public static readonly Rotations DEFAULT_LEFT_ARM_POSE = new(-10f, 0f, -10f);
    public static readonly Rotations DEFAULT_RIGHT_ARM_POSE = new(-15f, 0f, 10f);
    public static readonly Rotations DEFAULT_LEFT_LEG_POSE = new(-1f, 0f, -1f);
    public static readonly Rotations DEFAULT_RIGHT_LEG_POSE = new(1f, 0f, 1f);

    public static readonly Rotations DefaultHeadPose = DEFAULT_HEAD_POSE;
    public static readonly Rotations DefaultBodyPose = DEFAULT_BODY_POSE;
    public static readonly Rotations DefaultLeftArmPose = DEFAULT_LEFT_ARM_POSE;
    public static readonly Rotations DefaultRightArmPose = DEFAULT_RIGHT_ARM_POSE;
    public static readonly Rotations DefaultLeftLegPose = DEFAULT_LEFT_LEG_POSE;
    public static readonly Rotations DefaultRightLegPose = DEFAULT_RIGHT_LEG_POSE;

    public static readonly EntityDataAccessor<byte> DATA_CLIENT_FLAGS =
        new(15, EntityDataSerializers.Byte);

    public static readonly EntityDataAccessor<Rotations> DATA_HEAD_POSE =
        new(16, EntityDataSerializers.RotationsId);

    public static readonly EntityDataAccessor<Rotations> DATA_BODY_POSE =
        new(17, EntityDataSerializers.RotationsId);

    public static readonly EntityDataAccessor<Rotations> DATA_LEFT_ARM_POSE =
        new(18, EntityDataSerializers.RotationsId);

    public static readonly EntityDataAccessor<Rotations> DATA_RIGHT_ARM_POSE =
        new(19, EntityDataSerializers.RotationsId);

    public static readonly EntityDataAccessor<Rotations> DATA_LEFT_LEG_POSE =
        new(20, EntityDataSerializers.RotationsId);

    public static readonly EntityDataAccessor<Rotations> DATA_RIGHT_LEG_POSE =
        new(21, EntityDataSerializers.RotationsId);

    private static readonly EntityDimensions MARKER_DIMENSIONS = EntityDimensions.Fixed(0f, 0f);

    private static readonly EntityDimensions BABY_DIMENSIONS = EntityDimensions
        .Scalable(EntityTypes.ARMOR_STAND.Width, EntityTypes.ARMOR_STAND.Height)
        .Scale(0.5f)
        .WithEyeHeight(0.9875f);

    private static readonly EntityDimensions NORMAL_DIMENSIONS = EntityDimensions
        .Scalable(EntityTypes.ARMOR_STAND.Width, EntityTypes.ARMOR_STAND.Height)
        .WithEyeHeight(EntityTypes.ARMOR_STAND.EyeHeight);

    private readonly EntityType<object> _type;
    private bool _invisible = DEFAULT_INVISIBLE;
    private int _disabledSlots = DEFAULT_DISABLED_SLOTS;

    public long LastHit { get; set; }

    public ArmorStand(EntityType<object> type)
    {
        _type = type;
        SyncedData.Define(DATA_CLIENT_FLAGS, (byte)0);
        SyncedData.Define(DATA_HEAD_POSE, DEFAULT_HEAD_POSE);
        SyncedData.Define(DATA_BODY_POSE, DEFAULT_BODY_POSE);
        SyncedData.Define(DATA_LEFT_ARM_POSE, DEFAULT_LEFT_ARM_POSE);
        SyncedData.Define(DATA_RIGHT_ARM_POSE, DEFAULT_RIGHT_ARM_POSE);
        SyncedData.Define(DATA_LEFT_LEG_POSE, DEFAULT_LEFT_LEG_POSE);
        SyncedData.Define(DATA_RIGHT_LEG_POSE, DEFAULT_RIGHT_LEG_POSE);
        DefaultAttributes.Bootstrap();
        SetAttributes(new AttributeMap(DefaultAttributes.GetSupplier(EntityTypes.ARMOR_STAND) ?? AttributeSupplier.Empty));
        ApplyFlagDerivedState();
    }

    public ArmorStand(EntityType<object> type, double x, double y, double z) : this(type)
        => Pos = new Vec3(x, y, z);

    //Vanilla-style attribute supplier for the armor stand entity type
    public static AttributeSupplier.Builder CreateAttributes()
        => CreateLivingAttributes().Add(EntityAttributes.StepHeight, 0.0);

    private static AttributeSupplier.Builder CreateLivingAttributes()
        => AttributeSupplier.Builder.Create()
            .Add(EntityAttributes.MaxHealth)
            .Add(EntityAttributes.KnockbackResistance)
            .Add(EntityAttributes.MovementSpeed)
            .Add(EntityAttributes.Armor)
            .Add(EntityAttributes.ArmorToughness)
            .Add(EntityAttributes.MaxAbsorption)
            .Add(EntityAttributes.StepHeight)
            .Add(EntityAttributes.Scale)
            .Add(EntityAttributes.Gravity)
            .Add(EntityAttributes.SafeFallDistance)
            .Add(EntityAttributes.FallDamageMultiplier)
            .Add(EntityAttributes.JumpStrength)
            .Add(EntityAttributes.EntityInteractionRange)
            .Add(EntityAttributes.OxygenBonus)
            .Add(EntityAttributes.BurningTime)
            .Add(EntityAttributes.ExplosionKnockbackResistance)
            .Add(EntityAttributes.WaterMovementEfficiency)
            .Add(EntityAttributes.MovementEfficiency)
            .Add(EntityAttributes.AttackKnockback)
            .Add(EntityAttributes.CameraDistance)
            .Add(EntityAttributes.WaypointTransmitRange)
            .Add(EntityAttributes.Bounciness)
            .Add(EntityAttributes.AirDragModifier)
            .Add(EntityAttributes.FrictionModifier)
            .Add(EntityAttributes.NameTagDistance)
            .Add(EntityAttributes.BelowNameDistance);

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    //--- client flags, maps to the vanilla DATA_CLIENT_FLAGS byte ---

    private byte ClientFlags => SyncedData.Get(DATA_CLIENT_FLAGS);

    private void SetClientFlag(int bit, bool value)
    {
        var current = ClientFlags;
        var next = value ? (byte)(current | bit) : (byte)(current & ~bit);
        if (next == current) return;
        SyncedData.Set(DATA_CLIENT_FLAGS, next);
    }

    public bool IsSmall => (ClientFlags & CLIENT_FLAG_SMALL) != 0;
    public bool ShowArms => (ClientFlags & CLIENT_FLAG_SHOW_ARMS) != 0;
    public bool ShowBasePlate => (ClientFlags & CLIENT_FLAG_NO_BASEPLATE) == 0;
    public bool IsMarker => (ClientFlags & CLIENT_FLAG_MARKER) != 0;
    public bool IsHidden => IsMarker;

    public void SetSmall(bool small) => SetClientFlag(CLIENT_FLAG_SMALL, small);
    public void SetShowArms(bool showArms) => SetClientFlag(CLIENT_FLAG_SHOW_ARMS, showArms);
    public void SetNoBasePlate(bool noBasePlate) => SetClientFlag(CLIENT_FLAG_NO_BASEPLATE, noBasePlate);
    public void SetShowBasePlate(bool showBasePlate) => SetNoBasePlate(!showBasePlate);
    public void SetMarker(bool marker) => SetClientFlag(CLIENT_FLAG_MARKER, marker);
    public void SetHidden(bool hidden) => SetMarker(hidden);

    public override bool IsBaby
    {
        get => IsSmall;
        set => SetSmall(value);
    }

    public bool HasPhysics() => !IsMarker && !NoGravity;

    public override bool IsEffectiveAi() => base.IsEffectiveAi() && HasPhysics();

    public int DisabledSlots
    {
        get => _disabledSlots;
        set => _disabledSlots = value;
    }

    public override bool IsInvisible
    {
        get => base.IsInvisible;
        set
        {
            _invisible = value;
            base.IsInvisible = value;
        }
    }

    public override void SetInvisible(bool invisible)
    {
        _invisible = invisible;
        base.SetInvisible(invisible);
    }

    public void UpdateInvisibilityStatus() => SetInvisible(_invisible);

    //--- poses, maps to the six synced rotations ---

    public Rotations HeadPose
    {
        get => SyncedData.Get(DATA_HEAD_POSE);
        set => SyncedData.Set(DATA_HEAD_POSE, value);
    }

    public Rotations BodyPose
    {
        get => SyncedData.Get(DATA_BODY_POSE);
        set => SyncedData.Set(DATA_BODY_POSE, value);
    }

    public Rotations LeftArmPose
    {
        get => SyncedData.Get(DATA_LEFT_ARM_POSE);
        set => SyncedData.Set(DATA_LEFT_ARM_POSE, value);
    }

    public Rotations RightArmPose
    {
        get => SyncedData.Get(DATA_RIGHT_ARM_POSE);
        set => SyncedData.Set(DATA_RIGHT_ARM_POSE, value);
    }

    public Rotations LeftLegPose
    {
        get => SyncedData.Get(DATA_LEFT_LEG_POSE);
        set => SyncedData.Set(DATA_LEFT_LEG_POSE, value);
    }

    public Rotations RightLegPose
    {
        get => SyncedData.Get(DATA_RIGHT_LEG_POSE);
        set => SyncedData.Set(DATA_RIGHT_LEG_POSE, value);
    }

    public void SetHeadPose(Rotations headPose) => SyncedData.Set(DATA_HEAD_POSE, headPose);
    public void SetBodyPose(Rotations bodyPose) => SyncedData.Set(DATA_BODY_POSE, bodyPose);
    public void SetLeftArmPose(Rotations leftArmPose) => SyncedData.Set(DATA_LEFT_ARM_POSE, leftArmPose);
    public void SetRightArmPose(Rotations rightArmPose) => SyncedData.Set(DATA_RIGHT_ARM_POSE, rightArmPose);
    public void SetLeftLegPose(Rotations leftLegPose) => SyncedData.Set(DATA_LEFT_LEG_POSE, leftLegPose);
    public void SetRightLegPose(Rotations rightLegPose) => SyncedData.Set(DATA_RIGHT_LEG_POSE, rightLegPose);

    public Rotations GetHeadPose() => HeadPose;
    public Rotations GetBodyPose() => BodyPose;
    public Rotations GetLeftArmPose() => LeftArmPose;
    public Rotations GetRightArmPose() => RightArmPose;
    public Rotations GetLeftLegPose() => LeftLegPose;
    public Rotations GetRightLegPose() => RightLegPose;

    public void SetArmorStandPose(ArmorStandPose pose)
    {
        SetHeadPose(pose.Head);
        SetBodyPose(pose.Body);
        SetLeftArmPose(pose.LeftArm);
        SetRightArmPose(pose.RightArm);
        SetLeftLegPose(pose.LeftLeg);
        SetRightLegPose(pose.RightLeg);
    }

    public ArmorStandPose GetArmorStandPose()
        => new(HeadPose, BodyPose, LeftArmPose, RightArmPose, LeftLegPose, RightLegPose);

    //--- dimensions ---

    public EntityDimensions GetDimensionsMarker(bool isMarker)
    {
        if (isMarker) return MARKER_DIMENSIONS;
        return IsBaby ? BABY_DIMENSIONS : NORMAL_DIMENSIONS;
    }

    public override EntityDimensions GetDefaultDimensions(Pose pose) => GetDimensionsMarker(IsMarker);

    public override double Width => IsMarker ? 0.0 : IsBaby ? 0.25 : 0.5;
    public override double Height => IsMarker ? 0.0 : IsBaby ? 0.9875 : 1.975;
    public override double EyeHeight => IsMarker ? 0.0 : IsBaby ? 0.9875 : 1.7775;

    public override void RefreshDimensions()
    {
        var oldX = Pos.X;
        var oldY = Pos.Y;
        var oldZ = Pos.Z;
        base.RefreshDimensions();
        SetPos(oldX, oldY, oldZ);
    }

    private void ApplyFlagDerivedState()
    {
        NoPhysics = !HasPhysics();
        UpdateInvisibilityStatus();
    }

    //--- equipment interaction ---

    public override bool CanUseSlot(EquipmentSlot slot)
        => slot != EquipmentSlot.BODY && slot != EquipmentSlot.SADDLE && !IsDisabled(slot);

    public bool IsDisabled(EquipmentSlot slot)
        => (DisabledSlots & (1 << slot.GetFilterBit(0))) != 0
           || (slot.GetSlotType() == EquipmentSlotType.HAND && !ShowArms);

    //Interact handles equipment placement and swaps, maps to vanilla ArmorStand.interact
    public InteractionResult Interact(Player player, InteractionHand hand, Vec3? hitLocation = null)
    {
        if (IsRemoved) return InteractionResult.Pass;
        var held = player.GetItemInHand(hand);
        if (IsMarker || (!held.IsEmpty() && held.GetItem() is NameTagItem)) return InteractionResult.Pass;
        if (player.IsSpectator()) return InteractionResult.Success;
        var itemInHandSlot = GetEquipmentSlotForItem(held);
        if (held.IsEmpty())
        {
            var clickedSlot = GetClickedSlot(hitLocation ?? new Vec3(0, Height / 2, 0));
            var targetSlot = IsDisabled(clickedSlot) ? itemInHandSlot : clickedSlot;
            if (HasItemInSlot(targetSlot) && SwapItem(player, targetSlot, held, hand))
                return InteractionResult.SuccessServer;
        }
        else
        {
            if (IsDisabled(itemInHandSlot)) return InteractionResult.Fail;
            if (itemInHandSlot.GetSlotType() == EquipmentSlotType.HAND && !ShowArms)
                return InteractionResult.Fail;
            if (SwapItem(player, itemInHandSlot, held, hand))
                return InteractionResult.SuccessServer;
        }
        return InteractionResult.Pass;
    }

    //GetClickedSlot resolves the equipment slot under the hit point, maps to vanilla ArmorStand.getClickedSlot
    public EquipmentSlot GetClickedSlot(Vec3 location)
    {
        var slotClicked = EquipmentSlot.MAINHAND;
        var small = IsSmall;
        var scale = Math.Max(0.0001, (double)GetScale() * GetAgeScale());
        var clickYPosition = location.Y / scale;
        const EquipmentSlot feet = EquipmentSlot.FEET;
        if (clickYPosition >= 0.1)
        {
            var d = small ? 0.8 : 0.45;
            if (clickYPosition < 0.1 + d && HasItemInSlot(feet))
                return EquipmentSlot.FEET;
        }
        var chestOffset = small ? 0.3 : 0.0;
        if (clickYPosition >= 0.9 + chestOffset)
        {
            var chestHeight = small ? 1.0 : 0.7;
            if (clickYPosition < 0.9 + chestOffset + chestHeight && HasItemInSlot(EquipmentSlot.CHEST))
                return EquipmentSlot.CHEST;
        }
        if (clickYPosition >= 0.4)
        {
            var legsHeight = small ? 1.0 : 0.8;
            if (clickYPosition < 0.4 + legsHeight && HasItemInSlot(EquipmentSlot.LEGS))
                return EquipmentSlot.LEGS;
        }
        if (clickYPosition >= 1.6 && HasItemInSlot(EquipmentSlot.HEAD))
            return EquipmentSlot.HEAD;
        if (HasItemInSlot(EquipmentSlot.MAINHAND)) return slotClicked;
        if (HasItemInSlot(EquipmentSlot.OFFHAND)) return EquipmentSlot.OFFHAND;
        return slotClicked;
    }

    //SwapItem exchanges the slot and the player's hand stack, maps to vanilla ArmorStand.swapItem
    public bool SwapItem(Player player, EquipmentSlot slot, ItemStack playerStack, InteractionHand hand)
    {
        var current = GetItemBySlot(slot);
        if (!current.IsEmpty() && (DisabledSlots & (1 << slot.GetFilterBit(DISABLE_TAKING_OFFSET))) != 0)
            return false;
        if (current.IsEmpty() && (DisabledSlots & (1 << slot.GetFilterBit(DISABLE_PUTTING_OFFSET))) != 0)
            return false;
        if (player.HasInfiniteMaterials() && current.IsEmpty() && !playerStack.IsEmpty())
        {
            SetItemSlot(slot, playerStack.CopyWithCount(1));
            return true;
        }
        if (!playerStack.IsEmpty() && playerStack.GetCount() > 1)
        {
            if (!current.IsEmpty()) return false;
            SetItemSlot(slot, playerStack.Split(1));
            return true;
        }
        SetItemSlot(slot, playerStack);
        player.SetItemInHand(hand, current);
        return true;
    }

    //--- damage and breaking, maps to the vanilla armor stand hurt flow ---

    public override bool HurtServer(ServerLevel level, DamageSource source, float amount)
    {
        if (IsRemoved) return false;
        if (level.GameRules?.GetBool(GameRules.MobGriefing) == false && source.CausingEntity is Mob)
            return false;
        if (source.Is(DamageTypeTags.BYPASSES_INVULNERABILITY))
        {
            Kill(level);
            return false;
        }
        if (IsInvulnerableTo(level, source) || IsInvisible || IsMarker) return false;
        if (source.Is(DamageTypeTags.IS_EXPLOSION))
        {
            BrokenByAnything(level, source);
            Kill(level);
            return false;
        }
        if (source.Is(DamageTypeTags.IGNITES_ARMOR_STANDS))
        {
            if (IsOnFire) CauseDamage(level, source, 0.15f);
            else IgniteForSeconds(5.0f);
            return false;
        }
        if (source.Is(DamageTypeTags.BURNS_ARMOR_STANDS) && Health > 0.5f)
        {
            CauseDamage(level, source, 4.0f);
            return false;
        }
        var allowIncrementalBreaking = source.Is(DamageTypeTags.CAN_BREAK_ARMOR_STAND);
        var shouldKill = source.Is(DamageTypeTags.ALWAYS_KILLS_ARMOR_STANDS);
        if (!allowIncrementalBreaking && !shouldKill) return false;
        if (source.CausingEntity is Player player && !player.Abilities.MayBuild) return false;
        if (source.IsCreativePlayer())
        {
            PlayBrokenSound();
            ShowBreakingParticles();
            Kill(level);
            return true;
        }
        var time = level.GameTime;
        if (time - LastHit <= WOBBLE_TIME || shouldKill)
        {
            BrokenByPlayer(level, source);
            ShowBreakingParticles();
            Kill(level);
        }
        else
        {
            BroadcastEntityEvent(EntityEvent.ARMORSTAND_WOBBLE);
            level.GameEvent(source.CausingEntity, GameEvent.EntityDamage, BlockPosition());
            LastHit = time;
        }
        return true;
    }

    private void CauseDamage(ServerLevel level, DamageSource source, float damage)
    {
        var health = Health - damage;
        if (health <= 0.5f)
        {
            BrokenByAnything(level, source);
            Kill(level);
            return;
        }
        SetHealth(health);
        level.GameEvent(source.CausingEntity, GameEvent.EntityDamage, BlockPosition());
    }

    private void BrokenByPlayer(ServerLevel level, DamageSource source)
    {
        var result = new ItemStack(
            BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("armor_stand"))!.BuiltInRegistryHolder,
            1, DataComponentPatch.Empty);
        if (!string.IsNullOrEmpty(CustomName))
            result.Set<object>(DataComponents.CUSTOM_NAME, ChatComponent.Literal(CustomName));
        BlockBehaviour.PopResource(level, BlockPosition(), result);
        BrokenByAnything(level, source);
    }

    private void BrokenByAnything(ServerLevel level, DamageSource source)
    {
        PlayBrokenSound();
        DropAllDeathLoot(level, source);
        foreach (var slot in Enum.GetValues<EquipmentSlot>())
        {
            var stack = Equipment.Get(slot);
            Equipment.Set(slot, ItemStack.Empty);
            if (stack.IsEmpty()
                || EnchantmentHelper.Has(stack, EnchantmentEffectComponents.PREVENT_EQUIPMENT_DROP))
                continue;
            BlockBehaviour.PopResource(level, BlockPosition().Offset(0, 1, 0), stack);
        }
    }

    private void PlayBrokenSound()
        => PlaySound(SoundEvents.ArmorStandBreak, GetSoundSource(), 1f, 1f);

    private void ShowBreakingParticles()
    {
        if (Level is not ServerLevel level) return;
        var planks = Blocks.GetBlock("oak_planks").DefaultBlockState;
        level.SendParticles(new BlockParticleOption(ParticleTypes.Block, planks),
            new Vec3(Pos.X, Pos.Y + Height * 2.0 / 3.0, Pos.Z),
            new Vec3(Width / 4.0, Height / 4.0, Width / 4.0), 0.05f, 10);
    }

    public override void Kill(ServerLevel level)
    {
        Remove(NacreCraft.Registry.RemovalReason.KILLED);
        level.GameEvent(this, GameEvent.EntityDie, BlockPosition());
    }

    public override bool CanBeHitByProjectile => true;

    public override bool IsPickable => base.IsPickable && !IsMarker;

    public override bool SkipAttackInteraction(NacreCraft.Registry.Entity? source)
    {
        if (source is not Player player) return false;
        return !player.Abilities.MayBuild;
    }

    public override bool IsPushable => false;

    public override void DoPush(NacreCraft.Registry.Entity entity)
    {
    }

    public override void PushEntities()
    {
        if (Level is not ServerLevel level) return;
        foreach (var cart in level.GetEntitiesOfClass<NacreCraft.Game.World.Entity.Vehicle.Minecart.AbstractMinecart>(
                     BoundingBox, candidate => candidate.MinecartType == NacreCraft.Game.World.Entity.Vehicle.Minecart.MinecartType.Rideable))
        {
            if (DistanceToSqr(cart.Pos.X, cart.Pos.Y, cart.Pos.Z) > 0.2) continue;
            var dx = cart.Pos.X - Pos.X;
            var dz = cart.Pos.Z - Pos.Z;
            var max = Math.Max(Math.Abs(dx), Math.Abs(dz));
            if (max < 0.01f) continue;
            var distance = Math.Sqrt(dx * dx + dz * dz);
            if (distance <= 0) continue;
            var power = Math.Min(1.0, 1.0 / distance);
            cart.Push(-(dx / max) * power * 0.05, 0.0, -(dz / max) * power * 0.05);
        }
    }

    public override void Move(Vec3 delta)
    {
        if (!IsMarker) base.Move(delta);
    }

    protected override void ApplyDefaultPhysics()
    {
        if (!HasPhysics()) return;
        base.ApplyDefaultPhysics();
    }

    public override void Travel(Vec3 input)
    {
        if (!HasPhysics()) return;
        base.Travel(input);
    }

    protected override void TickHeadTurn(float yBodyRotT)
    {
        YBodyRotO = YRot;
        YBodyRot = YRot;
    }

    public override void SetYBodyRot(float yBodyRot)
    {
        YBodyRotO = yBodyRot;
        YHeadRotO = YHeadRot = yBodyRot;
    }

    public override void SetYHeadRot(float yHeadRot)
    {
        YBodyRotO = yHeadRot;
        YHeadRotO = YHeadRot = yHeadRot;
    }

    public override bool IgnoreExplosion(IExplosion explosion)
        => explosion.ShouldAffectBlocklikeEntities ? IsInvisible : true;

    public override NacreCraft.Registry.Enums.PushReaction PistonPushReaction
        => IsMarker ? NacreCraft.Registry.Enums.PushReaction.ignore : base.PistonPushReaction;

    public override bool IsIgnoringBlockTriggers => IsMarker;

    public override bool BlocksBuilding => !IsMarker;

    public override bool IsAffectedByPotions() => false;

    public override bool Attackable() => false;

    public override bool CanBeSeenByAnyone() => !IsInvisible && !IsMarker;

    public override LivingEntity.Fallsounds GetFallSounds()
        => new(SoundEvents.ArmorStandFall, SoundEvents.ArmorStandFall);

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.ArmorStandHit;

    public override SoundEvent? GetDeathSound() => SoundEvents.ArmorStandBreak;

    public override void ThunderHit(ServerLevel level, LightningBolt lightningBolt)
    {
    }

    public HumanoidArm GetMainArm() => HumanoidArm.Right;

    public override bool IsInvulnerableTo(ServerLevel? level, DamageSource source)
        => base.IsInvulnerableTo(level, source);

    public override void OnSyncedDataUpdated<T>(EntityDataAccessor<T> accessor)
    {
        if (accessor.Index == DATA_CLIENT_FLAGS.Index
            && accessor.SerializerId == DATA_CLIENT_FLAGS.SerializerId)
        {
            RefreshDimensions();
            NoPhysics = !HasPhysics();
        }
        base.OnSyncedDataUpdated(accessor);
    }

    public override Vec3 GetLightProbePosition(float partialTickTime)
    {
        if (!IsMarker || Level is not ServerLevel level) return base.GetLightProbePosition(partialTickTime);
        var box = GetDimensionsMarker(false).MakeBoundingBox(Pos);
        var probePos = BlockPosition();
        var brightestLight = int.MinValue;
        var minX = Mth.Floor(box.Min.X);
        var minY = Mth.Floor(box.Min.Y);
        var minZ = Mth.Floor(box.Min.Z);
        var maxX = Mth.Floor(box.Max.X);
        var maxY = Mth.Floor(box.Max.Y);
        var maxZ = Mth.Floor(box.Max.Z);
        for (var x = minX; x <= maxX; x++)
        for (var y = minY; y <= maxY; y++)
        for (var z = minZ; z <= maxZ; z++)
        {
            var pos = new BlockPos(x, y, z);
            var blockBrightness = Math.Max(level.GetLightValue(LightLayer.Block, pos),
                level.GetLightValue(LightLayer.Sky, pos));
            if (blockBrightness == 15)
                return new Vec3(pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5);
            if (blockBrightness <= brightestLight) continue;
            brightestLight = blockBrightness;
            probePos = pos;
        }
        return new Vec3(probePos.X + 0.5, probePos.Y + 0.5, probePos.Z + 0.5);
    }

    public override bool ShouldRenderAtSqrDistance(double distance)
    {
        var sizeVector = BoundingBox.Size;
        var size = (sizeVector.X + sizeVector.Y + sizeVector.Z) / 3.0 * 4.0;
        if (double.IsNaN(size) || size == 0.0) size = 4.0;
        size *= 64.0;
        return distance < size * size;
    }

    //GetPickResult the armor stand item, maps to vanilla getPickResult
    public ItemStack GetPickResult()
        => new(BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("armor_stand"))!.BuiltInRegistryHolder,
            1, DataComponentPatch.Empty);

    public override void ApplyImplicitComponents(DataComponentGetter components)
    {
        base.ApplyImplicitComponents(components);
        if (components.Get<object>(DataComponents.CUSTOM_NAME) is ChatComponent name)
            SetCustomName(name.GetString());
    }

    protected override void AddAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutBoolean("Invisible", IsInvisible);
        tag.PutBoolean("Small", IsSmall);
        tag.PutBoolean("ShowArms", ShowArms);
        tag.PutInt("DisabledSlots", DisabledSlots);
        tag.PutBoolean("NoBasePlate", !ShowBasePlate);
        if (IsMarker) tag.PutBoolean("Marker", true);
        tag.Store("Pose", ArmorStandPose.Codec, GetArmorStandPose());
    }

    protected override void ReadAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetInvisible(tag.GetBooleanOr("Invisible", false));
        SetSmall(tag.GetBooleanOr("Small", false));
        SetShowArms(tag.GetBooleanOr("ShowArms", false));
        DisabledSlots = tag.GetIntOr("DisabledSlots", 0);
        SetNoBasePlate(tag.GetBooleanOr("NoBasePlate", false));
        SetMarker(tag.GetBooleanOr("Marker", false));
        NoPhysics = !HasPhysics();
        var pose = tag.Read("Pose", ArmorStandPose.Codec);
        if (pose.IsPresent) SetArmorStandPose(pose.Get());
    }

    public override void Tick()
    {
        base.Tick();
    }

    //ArmorStandPose the six rotations of an armor stand, maps to vanilla ArmorStand.ArmorStandPose
    public sealed record ArmorStandPose(Rotations Head, Rotations Body, Rotations LeftArm, Rotations RightArm,
        Rotations LeftLeg, Rotations RightLeg)
    {
        public static readonly ArmorStandPose DEFAULT = new(DEFAULT_HEAD_POSE, DEFAULT_BODY_POSE,
            DEFAULT_LEFT_ARM_POSE, DEFAULT_RIGHT_ARM_POSE, DEFAULT_LEFT_LEG_POSE, DEFAULT_RIGHT_LEG_POSE);

        public static readonly ArmorStandPose Default = DEFAULT;

        public static readonly Codec<ArmorStandPose> Codec =
            RecordCodecBuilder.Of6<ArmorStandPose, Rotations, Rotations, Rotations, Rotations, Rotations, Rotations>(
                Rotations.Codec.OptionalFieldOf("Head", DEFAULT_HEAD_POSE)
                    .ForGetter<ArmorStandPose, Rotations>(pose => pose.Head),
                Rotations.Codec.OptionalFieldOf("Body", DEFAULT_BODY_POSE)
                    .ForGetter<ArmorStandPose, Rotations>(pose => pose.Body),
                Rotations.Codec.OptionalFieldOf("LeftArm", DEFAULT_LEFT_ARM_POSE)
                    .ForGetter<ArmorStandPose, Rotations>(pose => pose.LeftArm),
                Rotations.Codec.OptionalFieldOf("RightArm", DEFAULT_RIGHT_ARM_POSE)
                    .ForGetter<ArmorStandPose, Rotations>(pose => pose.RightArm),
                Rotations.Codec.OptionalFieldOf("LeftLeg", DEFAULT_LEFT_LEG_POSE)
                    .ForGetter<ArmorStandPose, Rotations>(pose => pose.LeftLeg),
                Rotations.Codec.OptionalFieldOf("RightLeg", DEFAULT_RIGHT_LEG_POSE)
                    .ForGetter<ArmorStandPose, Rotations>(pose => pose.RightLeg),
                (head, body, leftArm, rightArm, leftLeg, rightLeg) =>
                    new ArmorStandPose(head, body, leftArm, rightArm, leftLeg, rightLeg));

        public static readonly Codec<ArmorStandPose> CODEC = Codec;

        public Rotations head() => Head;
        public Rotations body() => Body;
        public Rotations leftArm() => LeftArm;
        public Rotations rightArm() => RightArm;
        public Rotations leftLeg() => LeftLeg;
        public Rotations rightLeg() => RightLeg;
    }
}

//Mannequin a player-like mannequin, maps to vanilla net.minecraft.world.entity.decoration.Mannequin
//Carries the profile, immovable flag, hidden model layers and description with the Avatar pose dimensions
public sealed class Mannequin : Avatar, DataComponentGetter
{
    public const byte ALL_LAYERS = 0x7F;

    public static readonly EntityDataAccessor<ResolvableProfile> DATA_PROFILE =
        new(17, EntityDataSerializers.ResolvableProfileId);

    public static readonly EntityDataAccessor<bool> DATA_IMMOVABLE =
        new(18, EntityDataSerializers.BooleanId);

    public static readonly EntityDataAccessor<ChatComponent?> DATA_DESCRIPTION =
        new(19, EntityDataSerializers.OptionalComponentId);

    public static readonly ResolvableProfile DEFAULT_PROFILE = ResolvableProfile.Empty;
    public static readonly ResolvableProfile DefaultProfile = ResolvableProfile.Empty;

    public static readonly ChatComponent DEFAULT_DESCRIPTION =
        ChatComponent.Translatable("entity.minecraft.mannequin.label");

    public static readonly IReadOnlySet<Pose> VALID_POSES = new HashSet<Pose>
    {
        Pose.Standing, Pose.Crouching, Pose.Swimming, Pose.FallFlying, Pose.Sleeping,
    };

    public static readonly Codec<Pose> POSE_CODEC = PoseExtensions.Codec.ComapFlatMap(
        pose => VALID_POSES.Contains(pose)
            ? DataResult<Pose>.Success(pose)
            : DataResult<Pose>.Error(() => $"Invalid pose: {pose.GetSerializedName()}"),
        pose => pose);

    public static readonly Codec<Pose> PoseCodec = POSE_CODEC;

    public static readonly Codec<byte> LAYERS_CODEC = PlayerModelPartExtensions.Codec.ListOf().ComapFlatMap(
        list =>
        {
            var mask = ALL_LAYERS;
            foreach (var part in list)
                mask &= (byte)~(byte)part.GetMask();
            return DataResult<byte>.Success((byte)(mask & ALL_LAYERS));
        },
        mask => PlayerModelPartExtensions.AllParts
            .Where(part => (mask & part.GetMask()) == 0)
            .ToArray());

    public static readonly Codec<byte> LayersCodec = LAYERS_CODEC;

    public static readonly Codec<HumanoidArm> HumanoidArmCodec = new StringEnumCodec<HumanoidArm>(
        (HumanoidArm.Left, "left"),
        (HumanoidArm.Right, "right"));

    public static readonly Codec<HumanoidArm> MainHandCodec = HumanoidArmCodec;

    private readonly EntityType<object> _type;
    private ChatComponent _description = DEFAULT_DESCRIPTION;
    private bool _hideDescription;

    public Mannequin(EntityType<object> type, ResolvableProfile? profile = null)
    {
        _type = type;
        SyncedData.Define(DATA_PROFILE, profile ?? DEFAULT_PROFILE);
        SyncedData.Define(DATA_IMMOVABLE, false);
        SyncedData.Define(DATA_DESCRIPTION, _description);
        DefaultAttributes.Bootstrap();
        SetAttributes(new AttributeMap(DefaultAttributes.GetSupplier(EntityTypes.MANNEQUIN) ?? AttributeSupplier.Empty));
        SetModelCustomization(ALL_LAYERS);
    }

    public static Mannequin Create(EntityType<object> type) => new(type);

    public static Mannequin Create(EntityType<object> type, object? level)
    {
        var mannequin = new Mannequin(type);
        mannequin.Level = level;
        return mannequin;
    }

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    public override ResolvableProfile GetProfile() => SyncedData.Get(DATA_PROFILE);

    public override double Width => GetDimensions(GetPose()).Width;
    public override double Height => GetDimensions(GetPose()).Height;
    public override double EyeHeight => GetDimensions(GetPose()).EyeHeight;

    public void SetProfile(ResolvableProfile profile) => SyncedData.Set(DATA_PROFILE, profile);

    public bool GetImmovable() => SyncedData.Get(DATA_IMMOVABLE);

    public void SetImmovable(bool immovable) => SyncedData.Set(DATA_IMMOVABLE, immovable);

    public bool IsImmovable
    {
        get => GetImmovable();
        set => SetImmovable(value);
    }

    public override bool IsImmobile() => GetImmovable() || base.IsImmobile();

    public override bool IsEffectiveAi() => !GetImmovable() && base.IsEffectiveAi();

    public ChatComponent? GetDescription() => SyncedData.Get(DATA_DESCRIPTION);

    public void SetDescription(ChatComponent? description)
    {
        _description = description ?? DEFAULT_DESCRIPTION;
        UpdateDescription();
    }

    public void SetHideDescription(bool hideDescription)
    {
        _hideDescription = hideDescription;
        UpdateDescription();
    }

    public bool HideDescription
    {
        get => _hideDescription;
        set => SetHideDescription(value);
    }

    private void UpdateDescription()
        => SyncedData.Set(DATA_DESCRIPTION, _hideDescription ? null : _description);

    public override T? Get<T>(DataComponentType<T> type) where T : class
    {
        if (ReferenceEquals(type, DataComponents.PROFILE))
            return (T)(object)GetProfile();
        return base.Get(type);
    }

    public override void ApplyImplicitComponents(DataComponentGetter components)
    {
        base.ApplyImplicitComponents(components);
        if (components.Get<object>(DataComponents.PROFILE) is ResolvableProfile profile)
            SetProfile(profile);
        if (components.Get<object>(DataComponents.CUSTOM_NAME) is ChatComponent name)
            SetCustomName(name.GetString());
    }

    protected override void AddAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.Store("profile", ResolvableProfile.Codec, GetProfile());
        tag.Store("hidden_layers", LAYERS_CODEC, GetModelCustomization());
        tag.Store("main_hand", HumanoidArmCodec, GetMainArm());
        tag.Store("pose", POSE_CODEC, GetPose());
        tag.PutBoolean("immovable", GetImmovable());
        var description = GetDescription();
        if (description is not null)
        {
            if (!description.Equals(DEFAULT_DESCRIPTION))
                tag.Store("description", NacreCraft.Network.Chat.ComponentSerialization.Codec, description);
        }
        else
        {
            tag.PutBoolean("hide_description", true);
        }
    }

    protected override void ReadAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        var profile = tag.Read("profile", ResolvableProfile.Codec);
        if (profile.IsPresent) SetProfile(profile.Get());
        var layers = tag.Read("hidden_layers", LAYERS_CODEC);
        SetModelCustomization(layers.IsPresent ? layers.Get() : ALL_LAYERS);
        var mainHand = tag.Read("main_hand", HumanoidArmCodec);
        SetMainArm(mainHand.IsPresent ? mainHand.Get() : DefaultMainHand);
        var pose = tag.Read("pose", POSE_CODEC);
        SetPose(pose.IsPresent ? pose.Get() : Pose.Standing);
        SetImmovable(tag.GetBooleanOr("immovable", false));
        SetHideDescription(tag.GetBooleanOr("hide_description", false));
        var description = tag.Read("description", NacreCraft.Network.Chat.ComponentSerialization.Codec);
        SetDescription(description.IsPresent ? description.Get() : DEFAULT_DESCRIPTION);
    }

    public override void Tick()
    {
        base.Tick();
    }
}
