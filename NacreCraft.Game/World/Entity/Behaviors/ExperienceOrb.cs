using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Enchanting;
using NacreCraft.Game.World.Level;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Entity;

//ExperienceOrb an experience orb, maps to vanilla net.minecraft.world.entity.ExperienceOrb
//Follows vanilla: gravity 0.03 / air drag 0.98 / underwater and lava movement / merging within 0.5 blocks every 20 ticks /
//following the nearest player within 8 blocks / picked up on contact with a two tick delay / saved with Health, Age, Value and Count
public sealed class ExperienceOrb : NacreCraft.Registry.Entity
{
    public const int Lifetime = 6000;
    public const int EntityScanPeriod = 20;
    public const int MaxFollowDist = 8;
    public const int OrbGroupsPerArea = 40;
    public const double OrbMergeDistance = 0.5;
    public const int DefaultHealth = 5;
    public const int DefaultAge = 0;
    public const int DefaultValue = 0;
    public const int DefaultCount = 1;

    public static readonly EntityDataAccessor<int> DATA_VALUE =
        new(8, NacreCraft.Game.Network.Protocol.Game.EntityDataSerializers.IntId);

    private readonly EntityType<object> _type;
    private readonly InterpolationHandler _interpolation;
    private Player? _followingPlayer;
    private int _health = DefaultHealth;
    private int _count = DefaultCount;

    public ExperienceOrb(EntityType<object> type, object? level = null)
    {
        _type = type;
        Level = level;
        Age = DefaultAge;
        SyncedData.Define(DATA_VALUE, DefaultValue);
        _interpolation = new InterpolationHandler(this);
    }

    public ExperienceOrb(object? level, double x, double y, double z, int value)
        : this(level, new Vec3(x, y, z), Vec3.Zero, value)
    {
    }

    public ExperienceOrb(object? level, Vec3 pos, Vec3 roughDirection, int value)
        : this(EntityTypes.EXPERIENCE_ORB, level)
    {
        SetPos(pos);
        var random = level is ServerLevel serverLevel ? serverLevel.Random : RandomSource.Create();
        if (level is not null)
        {
            YRot = random.NextFloat() * 360.0f;
            var movement = new Vec3(
                (random.NextDouble() * 0.2 - 0.1) * 2.0,
                random.NextDouble() * 0.2 * 2.0,
                (random.NextDouble() * 0.2 - 0.1) * 2.0);
            if (roughDirection.LengthSqr() > 0.0 && roughDirection.Dot(movement) < 0.0)
                movement = movement.Multiply(-1.0);
            var sizeBox = BoundingBox.Size;
            var size = (sizeBox.X + sizeBox.Y + sizeBox.Z) / 3.0;
            if (roughDirection.LengthSqr() > 0.0)
                SetPos(pos.Add(roughDirection.Normalize().Multiply(size * 0.5)));
            else
                SetPos(pos);
            SetDeltaMovement(movement);
            if (!NoCollision(BoundingBox)) UnstuckIfPossible(size);
        }
        SetValue(value);
    }

    //Legacy constructors kept for call sites that attach the orb to a level afterwards
    public ExperienceOrb() : this(EntityTypes.EXPERIENCE_ORB, null)
    {
    }

    public ExperienceOrb(int value) : this(EntityTypes.EXPERIENCE_ORB, null) => SetValue(value);

    public override Identifier Id => _type.Id;
    public override EntityType<object>? Type => _type;
    public override bool CanBeHitByProjectile => false;
    public override bool IsPickable => false;
    public override double DefaultGravity => 0.03;
    public override double AirDrag => 0.98;
    public override SoundSource GetSoundSource() => SoundSource.Ambient;

    public int Value => SyncedData.Get(DATA_VALUE);
    public int Age { get; private set; }
    public int Count => _count;
    public int OrbHealth => _health;
    public int Icon => GetIcon(Value);
    public InterpolationHandler GetInterpolation() => _interpolation;
    public InterpolationHandler Interpolation => _interpolation;

    public void SetValue(int value) => SyncedData.Set(DATA_VALUE, value);

    public static int GetExperienceValue(int maxValue)
    {
        if (maxValue >= 2477) return 2477;
        if (maxValue >= 1237) return 1237;
        if (maxValue >= 617) return 617;
        if (maxValue >= 307) return 307;
        if (maxValue >= 149) return 149;
        if (maxValue >= 73) return 73;
        if (maxValue >= 37) return 37;
        if (maxValue >= 17) return 17;
        if (maxValue >= 7) return 7;
        if (maxValue >= 3) return 3;
        return 1;
    }

    public static int GetIcon(int value)
    {
        if (value >= 2477) return 10;
        if (value >= 1237) return 9;
        if (value >= 617) return 8;
        if (value >= 307) return 7;
        if (value >= 149) return 6;
        if (value >= 73) return 5;
        if (value >= 37) return 4;
        if (value >= 17) return 3;
        if (value >= 7) return 2;
        if (value >= 3) return 1;
        return 0;
    }

    public static void Award(ServerLevel level, Vec3 pos, int amount)
        => AwardWithDirection(level, pos, Vec3.Zero, amount);

    public static void AwardWithDirection(ServerLevel level, Vec3 pos, Vec3 roughDirection, int amount)
    {
        while (amount > 0)
        {
            var newCount = GetExperienceValue(amount);
            amount -= newCount;
            if (!TryMergeToExisting(level, pos, newCount))
            {
                var orb = new ExperienceOrb(level, pos, roughDirection, newCount);
                level.AddEntity(orb);
            }
        }
    }

    private static bool TryMergeToExisting(ServerLevel level, Vec3 pos, int value)
    {
        var box = new AABB(pos.X - 0.5, pos.Y - 0.5, pos.Z - 0.5, pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5);
        var id = level.Random.NextInt(OrbGroupsPerArea);
        foreach (var orb in level.GetEntitiesOfClass<ExperienceOrb>(box, candidate => CanMerge(candidate, id, value)))
        {
            if (orb.IsRemoved) continue;
            orb._count++;
            orb.Age = 0;
            return true;
        }
        return false;
    }

    private static bool CanMerge(ExperienceOrb orb, int id, int value)
        => !orb.IsRemoved && (orb.EntityId - id) % OrbGroupsPerArea == 0 && orb.Value == value;

    private bool CanMergeWith(ExperienceOrb orb) => !ReferenceEquals(orb, this) && CanMerge(orb, EntityId, Value);

    private void MergeWith(ExperienceOrb other)
    {
        _count += other._count;
        Age = Math.Min(Age, other.Age);
        other.Discard();
    }

    private void ScanForMerges()
    {
        if (Level is not ServerLevel level) return;
        var box = BoundingBox.Inflate(OrbMergeDistance, OrbMergeDistance, OrbMergeDistance);
        foreach (var other in level.GetEntitiesOfClass<ExperienceOrb>(box, CanMergeWith))
        {
            if (!box.Intersects(other.BoundingBox)) continue;
            MergeWith(other);
        }
    }

    private void UnstuckIfPossible(double maxDistance)
    {
        if (Level is not ServerLevel level) return;
        //Search upward and outward for a free position; the entity's own collision query is reused for candidate boxes
        var halfWidth = (float)Width / 2f;
        var height = (float)Height;
        var center = Pos;
        for (var attempt = 0; attempt < 16; attempt++)
        {
            var candidate = center.Add(0, attempt * 0.25, 0);
            var box = new AABB(candidate.X - halfWidth, candidate.Y, candidate.Z - halfWidth,
                candidate.X + halfWidth, candidate.Y + height, candidate.Z + halfWidth);
            if (!NoCollision(box))
            {
                SetPos(candidate);
                return;
            }
        }
    }

    public override void Tick()
    {
        _interpolation.Interpolate();
        TickBase();
        var colliding = !NoCollision(BoundingBox);
        var level = Level as ServerLevel;
        if (level is not null && IsEyeInWater(level))
        {
            var movement = Velocity;
            SetDeltaMovement(new Vec3(movement.X * 0.99, Math.Min(movement.Y + 0.0005, 0.06), movement.Z * 0.99));
        }
        else if (!colliding)
        {
            SetDeltaMovement(new Vec3(Velocity.X, Velocity.Y - (NoGravity ? 0.0 : DefaultGravity), Velocity.Z));
        }
        if (level is not null && IsInLava(level))
        {
            var random = level.Random;
            SetDeltaMovement(new Vec3(
                (random.NextFloat() - random.NextFloat()) * 0.2,
                0.2,
                (random.NextFloat() - random.NextFloat()) * 0.2));
        }
        if (TickCount % EntityScanPeriod == 1) ScanForMerges();
        FollowNearbyPlayer();
        if (_followingPlayer is null && level is not null && colliding)
        {
            var nextColliding = !NoCollision(BoundingBox.Move(Velocity));
            if (nextColliding) MoveTowardsClosestSpace(Pos.X, (BoundingBox.Min.Y + BoundingBox.Max.Y) / 2.0, Pos.Z);
        }
        var fallSpeed = Velocity.Y;
        Move(Velocity);
        var friction = AirDrag;
        if (OnGround && level is not null)
            friction *= level.GetBlockState(GetBlockPosBelowThatAffectsMyMovement())?.Owner.Friction ?? 0.6;
        SetDeltaMovement(new Vec3(Velocity.X * friction, Velocity.Y * friction, Velocity.Z * friction));
        if (VerticalCollisionBelow && fallSpeed < -(NoGravity ? 0.0 : DefaultGravity))
            SetDeltaMovement(new Vec3(Velocity.X, -fallSpeed * 0.4, Velocity.Z));
        Age++;
        if (Age >= Lifetime) Discard();
    }

    private void FollowNearbyPlayer()
    {
        if (Level is not ServerLevel level) return;
        if (_followingPlayer is null || _followingPlayer.IsSpectator()
            || _followingPlayer.Pos.DistanceToSqr(Pos) > MaxFollowDist * MaxFollowDist)
        {
            var nearest = FindNearestPlayer(level);
            _followingPlayer = nearest is not null && !nearest.IsSpectator() && !nearest.IsDeadOrDying ? nearest : null;
        }
        if (_followingPlayer is null) return;
        var delta = new Vec3(
            _followingPlayer.Pos.X - Pos.X,
            _followingPlayer.Pos.Y + _followingPlayer.EyeHeight / 2.0 - Pos.Y,
            _followingPlayer.Pos.Z - Pos.Z);
        var lengthSqr = delta.LengthSqr();
        if (lengthSqr < 1.0e-7) return;
        var power = 1.0 - Math.Sqrt(lengthSqr) / MaxFollowDist;
        SetDeltaMovement(Velocity.Add(delta.Normalize().Multiply(power * power * 0.1)));
    }

    private Player? FindNearestPlayer(ServerLevel level)
    {
        var box = BoundingBox.Inflate(MaxFollowDist, MaxFollowDist, MaxFollowDist);
        Player? nearest = null;
        var best = double.MaxValue;
        foreach (var player in level.GetEntitiesOfClass<Player>(box))
        {
            if (player.IsSpectator() || player.IsDeadOrDying) continue;
            var distance = player.Pos.DistanceToSqr(Pos);
            if (distance > MaxFollowDist * MaxFollowDist || distance >= best) continue;
            best = distance;
            nearest = player;
        }
        return nearest;
    }

    private void MoveTowardsClosestSpace(double x, double y, double z)
    {
        //Push the orb out of the block it is stuck in by testing the four horizontal directions and the upward direction
        var directions = new[]
        {
            new Vec3(1, 0, 0), new Vec3(-1, 0, 0), new Vec3(0, 0, 1), new Vec3(0, 0, -1), new Vec3(0, 1, 0),
        };
        foreach (var direction in directions)
        {
            var candidate = Pos.Add(direction.Multiply(0.05));
            var box = new AABB(candidate.X - Width / 2, candidate.Y, candidate.Z - Width / 2,
                candidate.X + Width / 2, candidate.Y + Height, candidate.Z + Width / 2);
            if (!NoCollision(box))
            {
                SetPos(candidate);
                return;
            }
        }
    }

    private bool NoCollision(AABB box)
    {
        if (CollisionShapes is not { } query) return true;
        foreach (var shape in query(box))
            if (!shape.IsEmpty) return false;
        return true;
    }

    private bool IsEyeInWater(ServerLevel level)
    {
        var eyePos = GetEyePosition();
        var state = level.GetFluidState(new BlockPos(
            Mth.Floor(eyePos.X), Mth.Floor(eyePos.Y), Mth.Floor(eyePos.Z)));
        return state.IsWater;
    }

    private bool IsInLava(ServerLevel level) => level.GetFluidState(BlockPosition()).IsLava;

    public override bool Hurt(float amount, Vec3? knockbackSource = null)
    {
        if (Invulnerable) return false;
        MarkHurt();
        _health = (int)(_health - amount);
        if (_health <= 0) Discard();
        return true;
    }

    public bool HurtServer(ServerLevel level, DamageSource source, float amount)
    {
        if (Invulnerable) return false;
        MarkHurt();
        _health = (int)(_health - amount);
        if (_health <= 0) Discard();
        return true;
    }

    //PlayerTouch picks up one experience point batch and repairs damaged enchanted items, maps to vanilla playerTouch
    public void PlayerTouch(Player player)
    {
        if (player is not NacreCraft.Game.Server.ServerPlayer serverPlayer) return;
        if (player.TakeXpDelay != 0) return;
        player.TakeXpDelay = 2;
        var remaining = RepairPlayerItems(serverPlayer, Value);
        if (remaining > 0) player.GiveExperiencePoints(remaining);
        _count--;
        if (_count == 0) Discard();
    }

    //RepairPlayerItems applies repair_with_xp enchantments, maps to vanilla repairPlayerItems
    private static int RepairPlayerItems(NacreCraft.Game.Server.ServerPlayer player, int amount)
    {
        if (player.Inventory is not { } inventory) return amount;
        for (var slot = 0; slot < inventory.Size; slot++)
        {
            var stack = inventory.GetItem(slot);
            if (stack.IsEmpty() || !stack.IsDamaged()) continue;
            var enchantments = EnchantmentHelper.GetEnchantmentsForCrafting(stack);
            foreach (var (holder, level) in enchantments.EntrySet)
            {
                if (holder.Value is not NacreCraft.Game.World.Items.Enchanting.Enchantment enchantment) continue;
                if (enchantment.Effects.Get<object>(EnchantmentEffectComponents.REPAIR_WITH_XP)
                    is not IReadOnlyList<ConditionalEffect<NacreCraft.Registry.EnchantmentValueEffect>> effects)
                    continue;
                foreach (var effect in effects)
                {
                    if (effect.Requirements.IsPresent) continue;
                    var toRepairFromXp = effect.Effect.Process(level, player.GetRandom(), amount);
                    if (toRepairFromXp <= 0) continue;
                    var maxDamage = stack.Get<object>(DataComponents.MAX_DAMAGE) is int max ? max : 0;
                    var damage = stack.Get<object>(DataComponents.DAMAGE) is int current ? current : 0;
                    var repair = Math.Min(toRepairFromXp, damage);
                    var newDamage = Math.Max(0, damage - repair);
                    stack.Set<object>(DataComponents.DAMAGE, newDamage);
                    inventory.SetItem(slot, stack);
                    if (repair > 0)
                    {
                        var remaining = amount - (int)(repair * amount / toRepairFromXp);
                        if (remaining > 0) return RepairPlayerItems(player, remaining);
                    }
                    return 0;
                }
            }
        }
        return amount;
    }

    protected override void AddAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutShort("Health", (short)_health);
        tag.PutShort("Age", (short)Age);
        tag.PutShort("Value", (short)Value);
        tag.PutInt("Count", _count);
    }

    protected override void ReadAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        _health = tag.GetShort("Health")?.Value ?? DefaultHealth;
        Age = tag.GetShort("Age")?.Value ?? DefaultAge;
        SetValue(tag.GetShort("Value")?.Value ?? DefaultValue);
        var count = tag.GetIntOr("Count", DefaultCount);
        _count = count > 0 ? count : DefaultCount;
    }
}
