using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.EntityAttribute;
using NacreCraft.Storage;
using NacreCraft.Util;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;
using AttributeSupplier = NacreCraft.Registry.EntityAttribute.AttributeSupplier;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Entity.Monster;

//Shulker a shelled monster that shoots homing bullets and teleports when hurt, maps to vanilla net.minecraft.world.entity.monster.Shulker
//Attachment face, shell opening animation, peek based aiming, armor modifier, teleportation and color variant are implemented
public class Shulker : Monster
{
    public const int TeleportSteps = 6;
    public const byte NoColor = 16;
    public const int MaxTeleportDistance = 8;
    public const int OtherShulkerScanRadius = 8;
    public const int OtherShulkerLimit = 5;
    public const float PeekPerTick = 0.05f;
    public const float MaxScale = 3.0f;
    public const float MaxLidOpen = 1.0f;

    public static readonly EntityDataAccessor<Direction> DATA_ATTACH_FACE_ID =
        new(16, EntityDataSerializers.DirectionId);
    public static readonly EntityDataAccessor<byte> DATA_PEEK_ID =
        new(17, EntityDataSerializers.Byte);
    public static readonly EntityDataAccessor<byte> DATA_COLOR_ID =
        new(18, EntityDataSerializers.Byte);

    private static readonly Identifier CoveredArmorModifierId = Identifier.WithDefaultNamespace("covered");
    private static readonly AttributeModifier CoveredArmorModifier =
        new(CoveredArmorModifierId, 20.0, AttributeOperation.AddValue);

    private float _currentPeekAmountO;
    private float _currentPeekAmount;
    private int _attackCooldown;
    private int _peekTime;

    public Shulker(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DATA_ATTACH_FACE_ID, Direction.Down);
        SyncedData.Define(DATA_PEEK_ID, (byte)0);
        SyncedData.Define(DATA_COLOR_ID, NoColor);
        XpReward = 5;
    }

    public static AttributeSupplier.Builder CreateAttributes()
        => AttributeSupplier.Builder.Create().Add(EntityAttributes.MaxHealth, 30.0);

    public Direction GetAttachFace() => SyncedData.Get(DATA_ATTACH_FACE_ID);

    public void SetAttachFace(Direction attachmentDirection)
    {
        SyncedData.Set(DATA_ATTACH_FACE_ID, attachmentDirection);
        RefreshDimensions();
    }

    public int GetRawPeekAmount() => SyncedData.Get(DATA_PEEK_ID);

    public int GetPeek() => GetRawPeekAmount();

    public void SetPeek(int peek) => SetRawPeekAmount(Math.Clamp(peek, 0, 100));

    public void SetRawPeekAmount(int amount)
    {
        if (Level is ServerLevel)
        {
            var armor = Attributes?.GetInstance(EntityAttributes.Armor);
            armor?.RemoveModifier(CoveredArmorModifierId);
            if (amount == 0)
            {
                armor?.AddTransientModifier(CoveredArmorModifier);
                PlaySound(SoundEvents.ShulkerClose, 1.0f, 1.0f);
                if (Level is ServerLevel closeLevel) closeLevel.GameEvent(this, GameEvent.ContainerClose, BlockPosition());
            }
            else
            {
                PlaySound(SoundEvents.ShulkerOpen, 1.0f, 1.0f);
                if (Level is ServerLevel openLevel) openLevel.GameEvent(this, GameEvent.ContainerOpen, BlockPosition());
            }
        }
        SyncedData.Set(DATA_PEEK_ID, (byte)Math.Clamp(amount, 0, 100));
    }

    public bool IsClosed() => GetRawPeekAmount() == 0;

    public float GetClientPeekAmount(float partialTick)
        => Mth.Lerp(partialTick, _currentPeekAmountO, _currentPeekAmount);

    public DyeColor? GetColor()
    {
        var color = SyncedData.Get(DATA_COLOR_ID);
        if (color == NoColor || color > 15) return null;
        return DyeColor.ById(color);
    }

    public DyeColor? GetVariant() => GetColor();

    public void SetVariant(DyeColor? color)
        => SyncedData.Set(DATA_COLOR_ID, color is null ? NoColor : (byte)color.Id);

    //CanBeCollidedWith a closed or open shulker is solid while alive, maps to vanilla Shulker.canBeCollidedWith
    public override bool CanBeCollidedWith(NacreCraft.Registry.Entity? other) => IsAlive();

    public override double Width => 1.0;
    public override double Height => 1.0;

    public override EntityDimensions GetDefaultDimensions(NacreCraft.Game.World.Entity.Pose pose)
    {
        var dimension = base.GetDefaultDimensions(pose);
        if (GetAttachFace() == Direction.Down && _currentPeekAmount > 0.0f)
            return dimension.Scale(1.0f, 1.0f + _currentPeekAmount);
        return dimension;
    }

    public override AABB MakeBoundingBox(Vec3 pos)
    {
        var physicalPeek = GetPhysicalPeek(_currentPeekAmount);
        var direction = GetAttachFace().Opposite;
        return GetProgressAabb(GetScale(), direction, physicalPeek, pos);
    }

    public static float GetPhysicalPeek(float amount)
        => 0.5f - MathF.Sin((0.5f + amount) * MathF.PI) * 0.5f;

    public static AABB GetProgressAabb(float size, Direction direction, float progressTo, Vec3 position)
        => GetProgressDeltaAabb(size, direction, -1.0f, progressTo, position);

    public static AABB GetProgressDeltaAabb(float size, Direction direction, float progressFrom, float progressTo,
        Vec3 position)
    {
        var boundsAtBottomCenter = new AABB(-size * 0.5, 0.0, -size * 0.5, size * 0.5, size, size * 0.5);
        var maxMovement = Math.Max(progressFrom, progressTo);
        var minMovement = Math.Min(progressFrom, progressTo);
        var aabb = boundsAtBottomCenter
            .ExpandTowards(new Vec3(direction.StepX * maxMovement * size, direction.StepY * maxMovement * size,
                direction.StepZ * maxMovement * size))
            .Inflate(direction.StepX * (1.0 + minMovement) * size, direction.StepY * (1.0 + minMovement) * size,
                direction.StepZ * (1.0 + minMovement) * size);
        return aabb.Move(position);
    }

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(1, new LookAtPlayerGoal(this, typeof(Player), 8.0f));
        GoalSelector.AddGoal(8, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new HurtByTargetGoal(this));
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(Player), true));
    }

    public override void Tick()
    {
        base.Tick();
        Velocity = Vec3.Zero;
        if (Level is ServerLevel && !IsPassenger && !CanStayAt(BlockPosition(), GetAttachFace()))
            FindNewAttachment();
        if (UpdatePeekAmount()) OnPeekAmountChange();
    }

    private void FindNewAttachment()
    {
        var attachmentDirection = FindAttachableSurface(BlockPosition());
        if (attachmentDirection is { } face) SetAttachFace(face);
        else TeleportSomewhere();
    }

    private bool UpdatePeekAmount()
    {
        _currentPeekAmountO = _currentPeekAmount;
        var targetPeekAmount = GetRawPeekAmount() * 0.01f;
        if (_currentPeekAmount == targetPeekAmount) return false;
        if (_currentPeekAmount > targetPeekAmount)
        {
            _currentPeekAmount = Mth.Clamp(_currentPeekAmount - PeekPerTick, targetPeekAmount, MaxLidOpen);
            return true;
        }
        _currentPeekAmount = Mth.Clamp(_currentPeekAmount + PeekPerTick, 0.0f, targetPeekAmount);
        return true;
    }

    private void OnPeekAmountChange()
    {
        RefreshDimensions();
        var physicalPeek = GetPhysicalPeek(_currentPeekAmount);
        var physicalPeekOld = GetPhysicalPeek(_currentPeekAmountO);
        var direction = GetAttachFace().Opposite;
        var push = (physicalPeek - physicalPeekOld) * GetScale();
        if (push <= 0.0f || Level is not ServerLevel level) return;
        var box = GetProgressDeltaAabb(GetScale(), direction, physicalPeekOld, physicalPeek, Pos);
        foreach (var entity in level.GetEntitiesOfClass<NacreCraft.Registry.Entity>(box))
        {
            if (entity is Shulker || entity.NoPhysics || entity.IsSpectator() || ReferenceEquals(entity, this)) continue;
            entity.Move(new Vec3(push * direction.StepX, push * direction.StepY, push * direction.StepZ));
        }
    }

    public override bool StartRiding(NacreCraft.Registry.Entity vehicle, bool force = false, bool suppressEvents = false)
    {
        SetAttachFace(Direction.Down);
        return base.StartRiding(vehicle, force, suppressEvents);
    }

    public override void StopRiding()
    {
        base.StopRiding();
        SetYBodyRot(0.0f);
        SetYHeadRot(0.0f);
    }

    public override void Move(Vec3 delta)
    {
        //Shulkers never move freely; teleportation drives all position changes
    }

    public override void SetPos(double x, double y, double z)
    {
        var oldPos = BlockPosition();
        if (IsPassenger) base.SetPos(x, y, z);
        else base.SetPos(Math.Floor(x) + 0.5, Math.Floor(y + 0.5), Math.Floor(z) + 0.5);
        if (TickCount == 0) return;
        if (!BlockPosition().Equals(oldPos)) SyncedData.Set(DATA_PEEK_ID, (byte)0);
    }

    public Direction? FindAttachableSurface(BlockPos target)
    {
        foreach (var direction in Direction.Values)
            if (CanStayAt(target, direction)) return direction;
        return null;
    }

    private bool CanStayAt(BlockPos target, Direction face)
    {
        if (Level is not ServerLevel level) return false;
        if (IsPositionBlocked(level, target)) return false;
        var oppositeFace = face.Opposite;
        var supportPos = target.Offset(face);
        if (level.GetBlockState(supportPos) is not { } supportState) return false;
        if (supportState.Owner is not BlockBehaviour behaviour
            || !behaviour.IsFaceSturdy(level, supportPos, supportState, oppositeFace)) return false;
        var fullyOpened = GetProgressAabb(GetScale(), oppositeFace, 1.0f,
            new Vec3(target.X, target.Y, target.Z)).Deflate(1.0e-6);
        return HasNoCollision(fullyOpened);
    }

    private bool IsPositionBlocked(ServerLevel level, BlockPos target)
    {
        var state = level.GetBlockState(target);
        if (state is not { } blockState || blockState.IsAir) return false;
        var movingPistonHere = blockState.Is(Blocks.MOVING_PISTON) && target.Equals(BlockPosition());
        return !movingPistonHere;
    }

    private bool HasNoCollision(AABB box)
    {
        if (CollisionShapes is not { } query) return true;
        foreach (var shape in query(box))
            if (!shape.IsEmpty) return false;
        return true;
    }

    public bool TeleportSomewhere()
    {
        if (NoAi || !IsAlive() || Level is not ServerLevel level) return false;
        var current = BlockPosition();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var target = current.Offset(
                Mth.RandomBetweenInclusive(level.Random, -MaxTeleportDistance, MaxTeleportDistance),
                Mth.RandomBetweenInclusive(level.Random, -MaxTeleportDistance, MaxTeleportDistance),
                Mth.RandomBetweenInclusive(level.Random, -MaxTeleportDistance, MaxTeleportDistance));
            if (target.Y <= level.MinBuildHeight) continue;
            if (level.GetBlockState(target) is { } state && !state.IsAir) continue;
            if (!level.WorldBorder.IsWithinBounds(target)) continue;
            var targetBox = new AABB(target.X, target.Y, target.Z, target.X + 1, target.Y + 1, target.Z + 1)
                .Deflate(1.0e-6);
            if (!HasNoCollision(targetBox)) continue;
            if (FindAttachableSurface(target) is not { } attachmentDirection) continue;
            StopRiding();
            SetAttachFace(attachmentDirection);
            PlaySound(SoundEvents.ShulkerTeleport, 1.0f, 1.0f);
            SetPos(target.X + 0.5, target.Y, target.Z + 0.5);
            level.GameEvent(this, GameEvent.Teleport, current);
            SyncedData.Set(DATA_PEEK_ID, (byte)0);
            SetTarget(null);
            return true;
        }
        return false;
    }

    public override bool HurtServer(ServerLevel level, DamageSource source, float amount)
    {
        if ((IsClosed() && source.DirectEntity is AbstractArrow) || !base.HurtServer(level, source, amount))
            return false;
        if (Health < MaxHealth * 0.5f && GetRandom().NextInt(4) == 0)
        {
            TeleportSomewhere();
            return true;
        }
        if (source.Is(NacreCraft.Registry.DamageTypeTags.IS_PROJECTILE)
            && source.DirectEntity is ShulkerBullet)
        {
            HitByShulkerBullet(level);
            return true;
        }
        return true;
    }

    private void HitByShulkerBullet(ServerLevel level)
    {
        var oldPosition = Pos;
        var oldAabb = BoundingBox;
        if (IsClosed() || !TeleportSomewhere()) return;
        var shulkerCount = level.GetEntitiesOfClass<Shulker>(
            oldAabb.Inflate(OtherShulkerScanRadius, OtherShulkerScanRadius, OtherShulkerScanRadius),
            shulker => shulker.IsAlive()).Count;
        var failureChance = (shulkerCount - 1) / 5.0f;
        if (level.Random.NextFloat() < failureChance) return;
        if (EntityTypes.SHULKER.Create(level) is not Shulker baby) return;
        baby.SetVariant(GetVariant());
        baby.SnapTo(oldPosition.X, oldPosition.Y, oldPosition.Z, YRot, XRot);
        level.AddEntity(baby);
    }

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level) return;
        if (_attackCooldown > 0) _attackCooldown--;
        var target = GetTarget() ?? MonsterSupport.FindNearestPlayer(this, level, 16.0);
        if (target is not null && !ReferenceEquals(target, GetTarget())) SetTarget(target);
        target = GetTarget();
        if (target is null || !target.IsAlive())
        {
            if (_peekTime > 0)
            {
                _peekTime--;
                if (_peekTime == 0) SetRawPeekAmount(0);
            }
            else if (GetRawPeekAmount() == 0 && GetRandom().NextInt(40) == 0
                     && CanStayAt(BlockPosition(), GetAttachFace()))
            {
                _peekTime = 20 * (1 + GetRandom().NextInt(3));
                SetRawPeekAmount(30);
            }
            return;
        }
        LookControl.SetLookAt(target);
        if (Pos.DistanceToSqr(target.Pos) >= 400.0) return;
        if (_attackCooldown <= 0)
        {
            SetRawPeekAmount(100);
            _attackCooldown = 20 + GetRandom().NextInt(10) * 20 / 2;
            var bullet = new ShulkerBullet(EntityTypes.SHULKER_BULLET, this, target, GetAttachFace().AxisValue)
            {
                Level = level,
            };
            level.AddEntity(bullet);
            PlaySound(SoundEvents.ShulkerShoot, 2.0f, (GetRandom().NextFloat() - GetRandom().NextFloat()) * 0.2f + 1.0f);
        }
    }

    public override SoundEvent? GetAmbientSound() => SoundEvents.ShulkerAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source)
        => IsClosed() ? SoundEvents.ShulkerHurtClosed : SoundEvents.ShulkerHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.ShulkerDeath;

    public override void ApplyImplicitComponents(DataComponentGetter components)
    {
        base.ApplyImplicitComponents(components);
        if (components.Get<object>(DataComponents.SHULKER_COLOR) is DyeColor color) SetVariant(color);
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutString("AttachFace", DirectionName(GetAttachFace()));
        tag.PutByte("Peek", (byte)GetRawPeekAmount());
        tag.PutByte("Color", SyncedData.Get(DATA_COLOR_ID));
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetAttachFace(ParseDirection(tag.GetStringValue("AttachFace")));
        SyncedData.Set(DATA_PEEK_ID, tag.GetByteOr("Peek", (byte)0));
        SyncedData.Set(DATA_COLOR_ID, tag.GetByteOr("Color", NoColor));
    }

    private static string DirectionName(Direction direction) => direction.Id3D switch
    {
        Direction.DownId => "down",
        Direction.UpId => "up",
        Direction.NorthId => "north",
        Direction.SouthId => "south",
        Direction.WestId => "west",
        Direction.EastId => "east",
        _ => "down",
    };

    private static Direction ParseDirection(string? name) => name switch
    {
        "up" => Direction.Up,
        "north" => Direction.North,
        "south" => Direction.South,
        "west" => Direction.West,
        "east" => Direction.East,
        _ => Direction.Down,
    };
}
