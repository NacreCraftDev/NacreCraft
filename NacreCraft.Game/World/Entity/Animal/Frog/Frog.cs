using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Navigation;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Particle;
using NacreCraft.Game.World.Entity.Monster;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using RegistryFrogVariant = NacreCraft.Registry.FrogVariant;

namespace NacreCraft.Game.World.Entity.Animal.Frog;

//Frog a breedable amphibian that grows from a tadpole, eats small cube mobs and lives in three biome variants, maps to vanilla net.minecraft.world.entity.animal.frog.Frog
public sealed class Frog : Animal
{
    private Holder<RegistryFrogVariant> _variant;
    private LivingEntity? _tongueTarget;

    public Frog(EntityType<object> type) : base(type)
    {
        _variant = DefaultVariant();
        SetPathfindingMalus(NacreCraft.Game.World.Pathfinder.PathType.WATER, 4.0f);
        MoveControl = new FishMoveControl(this);
    }

    private static Holder<RegistryFrogVariant> DefaultVariant()
    {
        var registry = BuiltInRegistries.FROG_VARIANT;
        return registry.Get(FrogVariants.Temperate.Identifier) ?? registry.GetAny()
               ?? throw new InvalidOperationException("Frog variant registry is empty; FrogVariants.Bootstrap must run first");
    }

    public Holder<RegistryFrogVariant> GetVariant() => _variant;

    public void SetVariant(Holder<RegistryFrogVariant> variant) => _variant = variant;

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(2, new BreedGoal(this, 1.0));
        GoalSelector.AddGoal(3, new TemptGoal(this, 1.0, stack => stack.Is(ItemTags.FrogFood), false));
        GoalSelector.AddGoal(4, new FollowParentGoal(this, 1.1));
        GoalSelector.AddGoal(5, new RandomStrollGoal(this, 1.0));
    }

    protected override PathNavigation CreateNavigation(ServerLevel level)
        => new AmphibiousPathNavigation(this, level);

    public override bool IsFood(ItemStack stack) => stack.Is(ItemTags.FrogFood);

    //CheckFrogSpawnRules frogs spawn on grass or mud in light, maps to vanilla Frog.checkFrogSpawnRules
    public static bool CheckFrogSpawnRules(EntityType<object> type, ServerLevel level,
        EntitySpawnReason spawnReason, BlockPos pos, NacreCraft.Util.Random.RandomSource random)
        => level.GetBlockState(pos.Offset(0, -1, 0)) is { } below
           && below.Is(BlockTags.FrogsSpawnableOn)
           && level.GetMaxLocalRawBrightness(pos) > 8;

    public override bool CheckSpawnObstruction(ServerLevel level)
    {
        var collision = new NacreCraft.Game.World.Phys.Collision.LevelCollisionGetter(level,
            level.MinBuildHeight >> 4, (level.MaxBuildHeight - level.MinBuildHeight) >> 4);
        return collision.IsUnobstructed(this, NacreCraft.Primitives.Phys.Shapes.Create(BoundingBox));
    }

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

    public override SoundEvent? GetAmbientSound() => SoundEvents.FrogAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.FrogHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.FrogDeath;

    public override SoundEvent? GetStepSound() => SoundEvents.FrogStep;

    public override AgeableMob? GetBreedOffspring(ServerLevel level, AgeableMob partner)
        => EntityTypes.FROG.Create(level) as AgeableMob;

    //CanEat whether a living entity is small enough frog food, maps to vanilla Frog.canEat
    public static bool CanEat(LivingEntity entity)
    {
        if (entity is AbstractCubeMob cube && cube.GetSize() != 1) return false;
        return entity.Type is { } type
               && BuiltInRegistries.ENTITY_TYPE.Get(EntityTypeTags.FROG_FOOD)?.Contains(
                   BuiltInRegistries.ENTITY_TYPE.WrapAsHolder(type)) == true;
    }

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level || NoAi || !IsAlive()) return;
        var target = GetTargetUnchecked();
        if (target is not null && (!target.IsAlive() || !CanEat(target))) target = null;
        if (target is null)
        {
            target = FindFood(level);
            SetTarget(target);
        }
        if (target is null) return;
        GetNavigation().MoveTo(target, 1.0);
        if (Pos.DistanceToSqr(target.Pos) <= 4.0 && DoHurtTarget(level, target))
        {
            if (target.IsDeadOrDying) PlaySound(SoundEvents.FrogEat, 1f, 1f);
        }
    }

    private LivingEntity? FindFood(ServerLevel level)
    {
        LivingEntity? closest = null;
        var closestDistance = double.MaxValue;
        foreach (var candidate in level.GetEntitiesOfClass<LivingEntity>(BoundingBox.Inflate(10.0, 4.0, 10.0)))
        {
            if (!CanEat(candidate) || !candidate.IsAlive()) continue;
            var distance = Pos.DistanceToSqr(candidate.Pos);
            if (distance >= closestDistance) continue;
            closestDistance = distance;
            closest = candidate;
        }
        return closest;
    }

    public override SpawnGroupData? FinalizeSpawn(ServerLevel level, EntitySpawnReason spawnReason,
        SpawnGroupData? groupData)
    {
        if (level.GetBiome(BlockPosition()) is { } biome)
        {
            if (BuiltInRegistries.BIOME.Get(BiomeTags.SpawnsColdVariantFrogs)?.Contains(biome) == true
                && BuiltInRegistries.FROG_VARIANT.Get(FrogVariants.Cold.Identifier) is { } cold)
                SetVariant(cold);
            else if (BuiltInRegistries.BIOME.Get(BiomeTags.SpawnsWarmVariantFrogs)?.Contains(biome) == true
                     && BuiltInRegistries.FROG_VARIANT.Get(FrogVariants.Warm.Identifier) is { } warm)
                SetVariant(warm);
        }
        return base.FinalizeSpawn(level, spawnReason, groupData);
    }

    public override void ApplyImplicitComponents(DataComponentGetter components)
    {
        base.ApplyImplicitComponents(components);
        if (components.Get<object>(DataComponents.FROG_VARIANT) is Holder<RegistryFrogVariant> variant)
            SetVariant(variant);
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        if (_variant.UnwrapKey() is { } key) tag.PutString("variant", key.Identifier.ToString());
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        if (Identifier.TryParse(tag.GetStringValue("variant")) is { } id
            && BuiltInRegistries.FROG_VARIANT.Get(id) is { } variant)
            SetVariant(variant);
    }
}
