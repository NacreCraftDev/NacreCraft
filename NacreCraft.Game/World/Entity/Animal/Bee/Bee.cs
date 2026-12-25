using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Animal;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Level.Block.Entity;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.EntityAttribute;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;

namespace NacreCraft.Game.World.Entity.Animal.Bee;

//Bee a flying pollinator that stores nectar in beehives, pollinates flowers and stings attackers, maps to vanilla net.minecraft.world.entity.animal.bee.Bee
public class Bee : Animal
{
    public const string TagCropsGrownSincePollination = "CropsGrownSincePollination";
    public const string TagCannotEnterHiveTicks = "CannotEnterHiveTicks";
    public const string TagTicksSincePollination = "TicksSincePollination";
    public const string TagHasStung = "HasStung";
    public const string TagHasNectar = "HasNectar";
    public const string TagFlowerPos = "flower_pos";
    public const string TagHivePos = "hive_pos";

    private const int StingDeathCountdown = 1200;
    private const int TicksBeforeGoingHome = 3600;
    private const int MaxCropsGrowable = 10;
    private const int TooFarDistance = 48;
    private const int HiveCloseEnoughDistance = 2;
    private const int CooldownBeforeLocatingNewHive = 200;
    private const int CooldownBeforeLocatingNewFlower = 200;

    private static readonly SoundEvent StingSound = new(Identifier.WithDefaultNamespace("entity.bee.sting"));
    private static readonly SoundEvent HurtSound = new(Identifier.WithDefaultNamespace("entity.bee.hurt"));
    private static readonly SoundEvent DeathSound = new(Identifier.WithDefaultNamespace("entity.bee.death"));
    private static readonly SoundEvent PollinateSound = new(Identifier.WithDefaultNamespace("entity.bee.pollinate"));

    private readonly List<BlockPos> _blacklistedHives = new();
    private int _ticksWithoutNectarSinceExitingHive;
    private int _stayOutOfHiveCountdown;
    private int _numCropsGrownSincePollination;
    private int _remainingCooldownBeforeLocatingNewHive;
    private int _remainingCooldownBeforeLocatingNewFlower = 40;
    private int _timeSinceSting;
    private int _underWaterTicks;
    private bool _hasNectar;
    private bool _hasStung;
    private bool _isRolling;
    private float _rollAmount;
    private float _rollAmountO;
    private BlockPos? _savedFlowerPos;
    private BlockPos? _hivePos;
    private BlockPos? _pollinatingTarget;
    private int _pollinateTicks;
    private int _wanderCooldown;

    public Bee(EntityType<object> type) : base(type)
    {
        MoveControl = new BeeMoveControl(this);
        NoGravity = false;
    }

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(0, new FloatGoal(this));
        GoalSelector.AddGoal(1, new BeeEnterHiveGoal(this));
        GoalSelector.AddGoal(2, new BreedGoal(this, 1.0));
        GoalSelector.AddGoal(3, new TemptGoal(this, 1.25, IsFood, false));
        GoalSelector.AddGoal(4, new BeePollinateGoal(this));
        GoalSelector.AddGoal(5, new FollowParentGoal(this, 1.25));
        GoalSelector.AddGoal(6, new BeeGoToHiveGoal(this));
        GoalSelector.AddGoal(7, new BeeWanderGoal(this));
        GoalSelector.AddGoal(8, new LookAtPlayerGoal(this, typeof(Player), 8.0f));
        GoalSelector.AddGoal(9, new RandomLookAroundGoal(this));
        GoalSelector.AddGoal(10, new MeleeAttackGoal(this, 1.4, true));
    }

    public override bool IsFood(ItemStack stack)
        => !stack.IsEmpty() && stack.GetItem().Id.Path is "dandelion" or "poppy" or "blue_orchid" or "allium"
            or "azure_bluet" or "red_tulip" or "orange_tulip" or "white_tulip" or "pink_tulip" or "oxeye_daisy"
            or "cornflower" or "lily_of_the_valley" or "sunflower" or "lilac" or "rose_bush" or "peony"
            or "wildflowers" or "pink_petals" or "torchflower" or "open_eyeblossom" or "closed_eyeblossom" or "sugar";

    public bool HasNectar() => _hasNectar;

    public void SetHasNectar(bool hasNectar)
    {
        _hasNectar = hasNectar;
        if (hasNectar) _ticksWithoutNectarSinceExitingHive = 0;
    }

    public bool HasStung() => _hasStung;

    public void SetHasStung(bool hasStung) => _hasStung = hasStung;

    public void DropOffNectar()
    {
        SetHasNectar(false);
        _numCropsGrownSincePollination = 0;
    }

    public bool HasSavedFlowerPos() => _savedFlowerPos is not null;

    public BlockPos? GetSavedFlowerPos() => _savedFlowerPos;

    public void SetSavedFlowerPos(BlockPos? flowerPos) => _savedFlowerPos = flowerPos;

    public bool HasHive() => _hivePos is not null;

    public BlockPos? GetHivePos() => _hivePos;

    public void SetHivePos(BlockPos? hivePos) => _hivePos = hivePos;

    public void SetStayOutOfHiveCountdown(int ticks) => _stayOutOfHiveCountdown = Math.Max(0, ticks);

    public int GetTravellingTicks() => 0;

    public IReadOnlyList<BlockPos> GetBlacklistedHives() => _blacklistedHives;

    public void ResetTicksWithoutNectarSinceExitingHive() => _ticksWithoutNectarSinceExitingHive = 0;

    public float GetRollAmount(float partialTick) => Mth.Lerp(partialTick, _rollAmountO, _rollAmount);

    public bool IsFlapping() => IsFlying() && TickCount % 2 == 0;

    public bool IsFlying() => !OnGround;

    public override bool IsBaby
    {
        get => GetAge() < 0;
        set => SetAge(value ? BabyStartAge : 0);
    }

    public override EntityDimensions GetDefaultDimensions(Pose pose)
        => IsBaby
            ? EntityDimensions.Scalable(0.275f, 0.25f)
            : EntityDimensions.Scalable((float)Width, (float)Height);

    public override AgeableMob? GetBreedOffspring(ServerLevel level, AgeableMob partner)
        => EntityTypes.BEE.Create(level) as Bee;

    public override SoundEvent? GetAmbientSound() => null;

    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => HurtSound;

    public override SoundEvent? GetDeathSound() => DeathSound;

    public override float GetSoundVolume() => 0.4f;

    public override bool DoHurtTarget(ServerLevel level, LivingEntity target)
    {
        var source = DamageSources().Sting(this);
        if (!target.HurtServer(level, source, (float)GetAttributeValue(EntityAttributes.AttackDamage))) return false;
        var poisonSeconds = level.DifficultyName == "hard" ? 18 : 10;
        target.AddEffect(new MobEffectInstance(MobEffects.POISON, poisonSeconds * 20, 0, false, true));
        SetHasStung(true);
        SetTarget(null);
        PlaySound(StingSound, GetSoundSource(), 1.0f, 1.0f);
        return true;
    }

    public override bool HurtServer(ServerLevel level, NacreCraft.Game.World.Damage.DamageSource source, float damage)
    {
        if (!base.HurtServer(level, source, damage)) return false;
        if (source.CausingEntity is LivingEntity attacker && !ReferenceEquals(attacker, this)) SetTarget(attacker);
        return true;
    }

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level) return;
        _underWaterTicks = IsInWater ? _underWaterTicks + 1 : 0;
        if (_underWaterTicks > 20) HurtServer(level, DamageSources().Drown(), 1.0f);
        if (_hasStung)
        {
            _timeSinceSting++;
            if (_timeSinceSting % 5 == 0 && GetRandom().NextInt(Mth.Clamp(StingDeathCountdown - _timeSinceSting, 1, StingDeathCountdown)) == 0)
                HurtServer(level, DamageSources().Generic(), Health);
        }
        if (!_hasNectar) _ticksWithoutNectarSinceExitingHive++;
        if (_stayOutOfHiveCountdown > 0) _stayOutOfHiveCountdown--;
        if (_remainingCooldownBeforeLocatingNewHive > 0) _remainingCooldownBeforeLocatingNewHive--;
        if (_remainingCooldownBeforeLocatingNewFlower > 0) _remainingCooldownBeforeLocatingNewFlower--;
        var shouldRoll = GetTarget() is { } target && !_hasStung
                         && target.Pos.DistanceToSqr(Pos) < 4.0
                         && !_isRolling;
        _rollAmountO = _rollAmount;
        _isRolling = shouldRoll || (_isRolling && GetTarget() is not null);
        _rollAmount = _isRolling
            ? Math.Min(1.0f, _rollAmount + 0.2f)
            : Math.Max(0.0f, _rollAmount - 0.24f);
    }

    public void SetPollinatingTarget(BlockPos? target, int ticks)
    {
        _pollinatingTarget = target;
        _pollinateTicks = ticks;
    }

    public BlockPos? PollinatingTarget => _pollinatingTarget;

    public int PollinateTicks => _pollinateTicks;

    public bool WantsToEnterHive()
    {
        if (_stayOutOfHiveCountdown > 0 || _hasStung || GetTarget() is not null) return false;
        if (_pollinatingTarget is not null) return false;
        return _hasNectar || _ticksWithoutNectarSinceExitingHive > TicksBeforeGoingHome;
    }

    public bool IsHiveValid()
    {
        if (_hivePos is not { } hivePos || Level is not ServerLevel level) return false;
        if (!level.IsLoaded(hivePos)) return false;
        return level.GetBlockEntity<BeehiveBlockEntity>(hivePos) is not null;
    }

    public void DropHive()
    {
        _hivePos = null;
        _remainingCooldownBeforeLocatingNewHive = CooldownBeforeLocatingNewHive;
    }

    public void DropFlower()
    {
        _savedFlowerPos = null;
        _remainingCooldownBeforeLocatingNewFlower = CooldownBeforeLocatingNewFlower / 4;
    }

    public bool CanLocateNewHive => _remainingCooldownBeforeLocatingNewHive <= 0;

    public bool CanLocateNewFlower => _remainingCooldownBeforeLocatingNewFlower <= 0;

    public void SetLocateHiveCooldown(int ticks) => _remainingCooldownBeforeLocatingNewHive = ticks;

    public void SetLocateFlowerCooldown(int ticks) => _remainingCooldownBeforeLocatingNewFlower = ticks;

    public void IncrementCropsGrownSincePollination()
    {
        if (_numCropsGrownSincePollination < MaxCropsGrowable) _numCropsGrownSincePollination++;
    }

    public int CropsGrownSincePollination => _numCropsGrownSincePollination;

    public bool IsNearHive(int distance) => _hivePos is { } hivePos && IsWithinDistance(hivePos, distance);

    public bool IsHiveTooFar() => _hivePos is { } hivePos && !IsWithinDistance(hivePos, TooFarDistance);

    public void BlacklistHive(BlockPos hivePos)
    {
        if (!_blacklistedHives.Contains(hivePos)) _blacklistedHives.Add(hivePos);
        if (_hivePos == hivePos) DropHive();
    }

    public void SetWanderCooldown(int ticks) => _wanderCooldown = ticks;

    public int WanderCooldown => _wanderCooldown;

    public bool IsPollinating => _pollinatingTarget is not null;

    public bool IsWithinDistance(BlockPos target, double distance)
    {
        var origin = BlockPosition();
        return origin.AsVec3i().DistSqr(target.AsVec3i()) <= distance * distance;
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        if (_hivePos is { } hivePos) tag.Put("hive_pos", BlockPosToTag(hivePos));
        if (_savedFlowerPos is { } flowerPos) tag.Put("flower_pos", BlockPosToTag(flowerPos));
        tag.PutBoolean(TagHasNectar, _hasNectar);
        tag.PutBoolean(TagHasStung, _hasStung);
        tag.PutInt(TagTicksSincePollination, _ticksWithoutNectarSinceExitingHive);
        tag.PutInt(TagCannotEnterHiveTicks, _stayOutOfHiveCountdown);
        tag.PutInt(TagCropsGrownSincePollination, _numCropsGrownSincePollination);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        _hasNectar = tag.GetBooleanOr(TagHasNectar, false);
        _hasStung = tag.GetBooleanOr(TagHasStung, false);
        _ticksWithoutNectarSinceExitingHive = tag.GetIntOr(TagTicksSincePollination, 0);
        _stayOutOfHiveCountdown = tag.GetIntOr(TagCannotEnterHiveTicks, 0);
        _numCropsGrownSincePollination = tag.GetIntOr(TagCropsGrownSincePollination, 0);
        _hivePos = ReadBlockPos(tag, TagHivePos);
        _savedFlowerPos = ReadBlockPos(tag, TagFlowerPos);
    }

    private static CompoundTag BlockPosToTag(BlockPos pos)
    {
        var tag = new CompoundTag();
        tag.PutInt("X", pos.X);
        tag.PutInt("Y", pos.Y);
        tag.PutInt("Z", pos.Z);
        return tag;
    }

    private static BlockPos? ReadBlockPos(CompoundTag parent, string key)
        => parent.GetCompound(key ?? string.Empty) is { } tag && parent.Contains(key ?? string.Empty)
            ? new BlockPos(tag.GetIntValue("X"), tag.GetIntValue("Y"), tag.GetIntValue("Z"))
            : null;

    internal static bool IsFlowerBlock(BlockState state)
    {
        var path = state.Owner.Id.Path;
        return path.Contains("flower", StringComparison.Ordinal)
               || path.Contains("tulip", StringComparison.Ordinal)
               || path.Contains("dandelion", StringComparison.Ordinal)
               || path.Contains("poppy", StringComparison.Ordinal)
               || path.Contains("orchid", StringComparison.Ordinal)
               || path.Contains("allium", StringComparison.Ordinal)
               || path.Contains("bluet", StringComparison.Ordinal)
               || path.Contains("daisy", StringComparison.Ordinal)
               || path.Contains("cornflower", StringComparison.Ordinal)
               || path.Contains("valley", StringComparison.Ordinal)
               || path.Contains("sunflower", StringComparison.Ordinal)
               || path.Contains("lilac", StringComparison.Ordinal)
               || path.Contains("rose_bush", StringComparison.Ordinal)
               || path.Contains("peony", StringComparison.Ordinal)
               || path.Contains("petals", StringComparison.Ordinal)
               || path.Contains("wildflowers", StringComparison.Ordinal)
               || path.Contains("spore_blossom", StringComparison.Ordinal);
    }

    private sealed class BeeMoveControl : MoveControl
    {
        public BeeMoveControl(Mob mob) : base(mob) { }

        public override void Tick()
        {
            if (CurrentOperation != Operation.MoveTo)
            {
                base.Tick();
                return;
            }
            var dx = WantedX - Mob.Pos.X;
            var dy = WantedY - Mob.Pos.Y;
            var dz = WantedZ - Mob.Pos.Z;
            var distance = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (distance < 0.1)
            {
                Mob.Velocity = new Vec3(0, 0, 0);
                CurrentOperation = Operation.Wait;
                return;
            }
            var speed = (float)SpeedModifier * Math.Max(0.15f, (float)Mob.GetAttributeValue(EntityAttributes.FlyingSpeed));
            speed = Math.Max(speed, 0.08f);
            var yaw = (float)(Mth.Atan2(dz, dx) * (180.0 / Math.PI)) - 90f;
            Mob.YRot = ((Control)this).RotateTowards(Mob.YRot, yaw, MaxTurn);
            Mob.Velocity = new Vec3(dx / distance * speed, dy / distance * speed, dz / distance * speed);
            Mob.SetSpeed(speed);
        }
    }

    private sealed class BeeEnterHiveGoal(Bee bee) : Goal
    {
        public override bool CanUse()
        {
            if (bee._hivePos is not { } hivePos || !bee.WantsToEnterHive() || !bee.IsHiveValid()) return false;
            if (!bee.IsWithinDistance(hivePos, HiveCloseEnoughDistance)) return false;
            if (bee.Level is not ServerLevel level) return false;
            if (level.GetBlockEntity<BeehiveBlockEntity>(hivePos) is not { } hive) return false;
            if (hive.IsFull()) bee.DropHive();
            return !hive.IsFull();
        }

        public override bool CanContinueToUse() => false;

        public override void Start()
        {
            if (bee._hivePos is not { } hivePos || bee.Level is not ServerLevel level) return;
            if (level.GetBlockEntity<BeehiveBlockEntity>(hivePos) is { } hive) hive.AddOccupant(bee);
        }
    }

    private sealed class BeePollinateGoal(Bee bee) : Goal
    {
        public override bool CanUse()
        {
            if (bee._hasNectar || bee.Level is not ServerLevel level) return false;
            if (bee._pollinatingTarget is not null) return true;
            if (bee._savedFlowerPos is { } saved && IsValidFlower(level, saved))
            {
                bee._pollinatingTarget = saved;
                bee._pollinateTicks = 0;
                return true;
            }
            if (!bee.CanLocateNewFlower) return false;
            var origin = bee.BlockPosition();
            var found = FindFlower(level, origin);
            if (found is null)
            {
                bee.SetLocateFlowerCooldown(20);
                return false;
            }
            bee._savedFlowerPos = found;
            bee._pollinatingTarget = found;
            bee._pollinateTicks = 0;
            return true;
        }

        public override bool CanContinueToUse()
            => bee._pollinatingTarget is not null && !bee._hasNectar && bee.Level is ServerLevel level
               && IsValidFlower(level, bee._pollinatingTarget.Value);

        public override void Tick()
        {
            if (bee._pollinatingTarget is not { } target || bee.Level is not ServerLevel level) return;
            var targetVec = new Vec3(target.X + 0.5, target.Y + 0.4, target.Z + 0.5);
            if (bee.Pos.DistanceToSqr(targetVec) > 2.25)
            {
                bee.MoveControl.SetWantedPosition(targetVec.X, targetVec.Y, targetVec.Z, 1.0);
                bee._pollinateTicks = 0;
                return;
            }
            bee.SetDeltaMovement(new Vec3(0, 0, 0));
            bee._pollinateTicks++;
            if (bee._pollinateTicks < 20) return;
            bee.SetHasNectar(true);
            bee.IncrementCropsGrownSincePollination();
            bee.PlaySound(PollinateSound, bee.GetSoundSource(), 1.0f, 1.0f);
            bee._pollinatingTarget = null;
            bee._pollinateTicks = 0;
            bee.SetLocateFlowerCooldown(CooldownBeforeLocatingNewFlower / 4);
        }

        public override void Stop()
        {
            bee._pollinatingTarget = null;
            bee._pollinateTicks = 0;
        }

        private static bool IsValidFlower(ServerLevel level, BlockPos pos)
            => level.GetBlockState(pos) is { } state && IsFlowerBlock(state);

        private static BlockPos? FindFlower(ServerLevel level, BlockPos origin)
        {
            for (var i = 0; i < 20; i++)
            {
                var x = origin.X + level.Random.NextInt(17) - 8;
                var y = origin.Y + level.Random.NextInt(7) - 3;
                var z = origin.Z + level.Random.NextInt(17) - 8;
                var candidate = new BlockPos(x, y, z);
                if (IsValidFlower(level, candidate)) return candidate;
            }
            return null;
        }
    }

    private sealed class BeeGoToHiveGoal(Bee bee) : Goal
    {
        public override bool CanUse()
        {
            if (bee._hivePos is not { } hivePos || bee.WantsToEnterHive() || !bee.IsHiveValid()) return false;
            if (bee.IsWithinDistance(hivePos, HiveCloseEnoughDistance)) return false;
            return !bee.IsHiveTooFar();
        }

        public override bool CanContinueToUse() => CanUse();

        public override void Tick()
        {
            if (bee._hivePos is not { } hivePos) return;
            var target = new Vec3(hivePos.X + 0.5, hivePos.Y + 1.0, hivePos.Z + 0.5);
            bee.MoveControl.SetWantedPosition(target.X, target.Y, target.Z, 1.0);
        }

        public override void Stop() => bee.MoveControl.SetWait();
    }

    private sealed class BeeWanderGoal(Bee bee) : Goal
    {
        private int _nextMoveTick;

        public override bool CanUse()
        {
            if (bee.IsPollinating || bee.GetTarget() is not null) return false;
            if (bee.TickCount < _nextMoveTick) return false;
            _nextMoveTick = bee.TickCount + 40 + bee.GetRandom().NextInt(60);
            return true;
        }

        public override bool CanContinueToUse() => true;

        public override void Tick()
        {
            var random = bee.GetRandom();
            var x = bee.Pos.X + (random.NextDouble() - 0.5) * 16.0;
            var z = bee.Pos.Z + (random.NextDouble() - 0.5) * 16.0;
            var y = bee.Pos.Y + (random.NextDouble() - 0.5) * 6.0;
            bee.MoveControl.SetWantedPosition(x, y, z, 1.0);
        }

        public override void Stop() => bee.MoveControl.SetWait();
    }
}
