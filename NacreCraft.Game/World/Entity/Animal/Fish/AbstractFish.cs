using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Navigation;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Animal.Fish;

//AbstractFish shared base of all fish, maps to vanilla net.minecraft.world.entity.animal.fish.AbstractFish
//Provides the from-bucket flag, fish move control, water physics, flopping on land and the bucket interaction hooks
public abstract class AbstractFish : PathfinderMob, Bucketable
{
    //Vanilla AbstractFish metadata id 16 (global metadata allocation after Entity/LivingEntity/Mob)
    private static readonly EntityDataAccessor<bool> DataFromBucket =
        new(16, EntityDataSerializers.BooleanId);

    protected AbstractFish(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataFromBucket, false);
        SetPathfindingMalus(NacreCraft.Game.World.Pathfinder.PathType.WATER, 0f);
        MoveControl = new FishMoveControl(this);
    }

    public virtual bool FromBucket() => SyncedData.Get(DataFromBucket);

    public virtual void SetFromBucket(bool fromBucket) => SyncedData.Set(DataFromBucket, fromBucket);

    public override bool RequiresCustomPersistence() => base.RequiresCustomPersistence() || FromBucket();

    public override bool RemoveWhenFarAway(double distSqr) => !FromBucket() && !HasCustomName;

    public override int GetMaxSpawnClusterSize() => 8;

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(0, new PanicGoal(this, 1.25));
        GoalSelector.AddGoal(2, new AvoidEntityGoal<Player>(this, typeof(Player), 8f, 1.6, 1.4));
        GoalSelector.AddGoal(4, new FishSwimGoal(this));
    }

    protected override PathNavigation CreateNavigation(ServerLevel level)
        => new WaterBoundPathNavigation(this, level);

    //ApplyDefaultPhysics uses water drag in water and falls back to normal air/ground physics on land
    protected override void ApplyDefaultPhysics()
    {
        if (IsInWater)
        {
            Move(Velocity);
            var velocity = Velocity;
            Velocity = new Vec3(velocity.X * 0.9, velocity.Y * 0.9, velocity.Z * 0.9);
            return;
        }
        base.ApplyDefaultPhysics();
    }

    public override void Tick()
    {
        if (!IsInWater && OnGround && VerticalCollision)
        {
            var random = GetRandom();
            SetDeltaMovement(Velocity.Add(new Vec3(
                (random.NextFloat() * 2f - 1f) * 0.05f, 0.4, (random.NextFloat() * 2f - 1f) * 0.05f)));
            OnGround = false;
            PlaySound(GetFlopSound(), 1f, 1f);
        }
        base.Tick();
    }

    public override InteractionResult MobInteract(Player player, InteractionHand hand)
        => Bucketable.TryBucketMobPickup(player, hand, this) ?? base.MobInteract(player, hand);

    public virtual void SaveToBucketTag(ItemStack bucket)
        => Bucketable.SaveDefaultDataToBucketTag(this, bucket);

    public virtual void LoadFromBucketTag(CompoundTag tag)
        => Bucketable.LoadDefaultDataFromBucketTag(this, tag);

    public virtual SoundEvent GetPickupSound() => SoundEvents.BucketFillFish;

    public abstract ItemStack GetBucketItemStack();

    protected abstract SoundEvent GetFlopSound();

    public virtual bool CanRandomSwim() => true;

    public override bool CanBeLeashed() => false;

    public override bool CheckSpawnObstruction(ServerLevel level)
    {
        var collision = new LevelCollisionGetter(level, level.MinBuildHeight >> 4,
            (level.MaxBuildHeight - level.MinBuildHeight) >> 4);
        return collision.IsUnobstructed(this, NacreCraft.Primitives.Phys.Shapes.Create(BoundingBox));
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutBoolean("FromBucket", FromBucket());
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetFromBucket(tag.GetBooleanOr("FromBucket", false));
    }

    //CheckSurfaceWaterAnimalSpawnRules surface water spawn rule, maps to vanilla WaterAnimal.checkSurfaceWaterAnimalSpawnRules
    public static bool CheckSurfaceWaterAnimalSpawnRules(EntityType<object> type, ServerLevel level,
        EntitySpawnReason spawnReason, BlockPos pos, NacreCraft.Util.Random.RandomSource random)
    {
        if (pos.Y < 50 || pos.Y > 63) return false;
        if (!level.GetFluidState(pos.Offset(0, -1, 0)).IsWater) return false;
        var above = level.GetBlockState(pos.Offset(0, 1, 0));
        return above is not { } state || state.FluidState.IsWater;
    }

    //BucketStack builds a filled bucket stack from an item id
    protected static ItemStack BucketStack(string itemId)
    {
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace(itemId))
                   ?? throw new InvalidOperationException($"Missing item {itemId}");
        return new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
    }
}

//AbstractSchoolingFish shared base of cod, salmon and tropical fish, maps to vanilla net.minecraft.world.entity.animal.fish.AbstractSchoolingFish
public abstract class AbstractSchoolingFish : AbstractFish
{
    private AbstractSchoolingFish? _leader;
    private int _schoolSize = 1;

    protected AbstractSchoolingFish(EntityType<object> type) : base(type)
    {
    }

    protected override void RegisterGoals()
    {
        base.RegisterGoals();
        GoalSelector.AddGoal(5, new FollowFlockLeaderGoal(this));
    }

    public override int GetMaxSpawnClusterSize() => GetMaxSchoolSize();

    public virtual int GetMaxSchoolSize() => base.GetMaxSpawnClusterSize();

    public override bool CanRandomSwim() => !IsFollower();

    public bool IsFollower() => _leader is not null && _leader.IsAlive();

    public AbstractSchoolingFish StartFollowing(AbstractSchoolingFish leader)
    {
        _leader = leader;
        leader.AddFollower();
        return leader;
    }

    public void StopFollowing()
    {
        if (_leader is null) return;
        _leader.RemoveFollower();
        _leader = null;
    }

    private void AddFollower() => _schoolSize++;

    private void RemoveFollower()
    {
        if (_schoolSize > 0) _schoolSize--;
    }

    public bool CanBeFollowed() => HasFollowers() && _schoolSize < GetMaxSchoolSize();

    public override void Tick()
    {
        base.Tick();
        if (HasFollowers() && GetRandom().NextInt(200) == 1)
        {
            if (Level is ServerLevel level)
            {
                var neighbors = level.GetEntitiesOfClass<AbstractSchoolingFish>(
                    BoundingBox.Inflate(8.0, 8.0, 8.0),
                    fish => ReferenceEquals(fish.GetType(), GetType()));
                if (neighbors.Count <= 1) _schoolSize = 1;
            }
        }
    }

    public bool HasFollowers() => _schoolSize > 1;

    public bool InRangeOfLeader() => _leader is not null && DistanceToSqr(_leader.Pos) <= 121.0;

    public void PathToLeader()
    {
        if (IsFollower() && _leader is not null) GetNavigation().MoveTo(_leader, 1.0);
    }

    public void AddFollowers(IEnumerable<AbstractSchoolingFish> followers)
    {
        var limit = Math.Max(0, GetMaxSchoolSize() - _schoolSize);
        var count = 0;
        foreach (var fish in followers)
        {
            if (count >= limit) break;
            if (ReferenceEquals(fish, this)) continue;
            fish.StartFollowing(this);
            count++;
        }
    }

    public override SpawnGroupData? FinalizeSpawn(ServerLevel level, EntitySpawnReason spawnReason,
        SpawnGroupData? groupData)
    {
        base.FinalizeSpawn(level, spawnReason, groupData);
        if (groupData is null)
        {
            groupData = new SchoolSpawnGroupData(this);
        }
        else if (groupData is SchoolSpawnGroupData schoolData)
        {
            StartFollowing(schoolData.Leader);
        }
        return groupData;
    }

    private double DistanceToSqr(Vec3 pos)
    {
        var dx = Pos.X - pos.X;
        var dy = Pos.Y - pos.Y;
        var dz = Pos.Z - pos.Z;
        return dx * dx + dy * dy + dz * dz;
    }

    public class SchoolSpawnGroupData : SpawnGroupData
    {
        public AbstractSchoolingFish Leader { get; }

        public SchoolSpawnGroupData(AbstractSchoolingFish leader) => Leader = leader;
    }
}
