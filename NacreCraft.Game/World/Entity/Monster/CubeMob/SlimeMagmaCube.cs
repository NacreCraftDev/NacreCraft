using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Particle;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.Environment;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;

namespace NacreCraft.Game.World.Entity.Monster;

//Slime a cube-shaped hostile mob whose size drives health, damage, vision and split children, maps to vanilla net.minecraft.world.entity.monster.cubemob.Slime
public sealed class Slime : AbstractCubeMob, Enemy
{
    public Slime(EntityType<object> type) : base(type)
    {
    }

    protected override void AddBehaviourGoals()
        => GoalSelector.AddGoal(2, new CubeMobAttackGoal(this));

    protected override void AddTargetingGoals()
    {
        TargetSelector.AddGoal(1, new NearestAttackableTargetGoal(this, typeof(Player), 10, true, false,
            (target, level) => Math.Abs(target.Pos.Y - Pos.Y) <= 4.0));
    }

    public override SoundEvent? GetHurtSound(DamageSource source)
        => IsTiny() ? SoundEvents.SlimeHurtSmall : SoundEvents.SlimeHurt;

    public override SoundEvent? GetDeathSound()
        => IsTiny() ? SoundEvents.SlimeDeathSmall : SoundEvents.SlimeDeath;

    protected override object? GetParticleType() => ParticleTypes.ItemSlime;

    protected override SoundEvent GetSquishSound()
        => IsTiny() ? SoundEvents.SlimeSquishSmall : SoundEvents.SlimeSquish;

    protected override SoundEvent GetJumpSound()
        => IsTiny() ? SoundEvents.SlimeJumpSmall : SoundEvents.SlimeJump;

    protected override bool CanBeABaby() => false;

    public override SpawnGroupData? FinalizeSpawn(ServerLevel level, EntitySpawnReason spawnReason,
        SpawnGroupData? groupData)
    {
        groupData ??= new AgeableMobGroupData(false);
        return base.FinalizeSpawn(level, spawnReason, groupData);
    }

    public override void SetSize(int size, bool updateHealth)
    {
        base.SetSize(size, updateHealth);
        var actualSize = GetSize();
        Attributes?.GetInstance(EntityAttributes.AttackDamage)?.SetBaseValue(actualSize);
        XpReward = actualSize;
    }

    //CheckSlimeSpawnRules swamp surface spawn chance and chunk slime chunks, maps to vanilla Slime.checkSlimeSpawnRules
    public static bool CheckSlimeSpawnRules(EntityType<object> type, ServerLevel level,
        EntitySpawnReason spawnReason, BlockPos pos, RandomSource random)
    {
        var difficulty = Difficulty.ByName(level.DifficultyName) ?? Difficulty.Normal;
        if (ReferenceEquals(difficulty, Difficulty.Peaceful)) return false;
        if (spawnReason.IsSpawner()) return CheckMobSpawnRules(type, level, pos);
        if (level.GetBiome(pos)?.Is(BiomeTags.AllowsSurfaceSlimeSpawns) == true && pos.Y > 50 && pos.Y < 70)
        {
            var chance = level.GetEnvironmentAttributes()
                .GetValue(EnvironmentAttributes.SurfaceSlimeSpawnChance, pos);
            if (random.NextFloat() < chance && level.GetMaxLocalRawBrightness(pos) <= random.NextInt(8))
                return CheckMobSpawnRules(type, level, pos);
        }
        if (level is WorldGenLevel worldGenLevel)
        {
            var chunkX = pos.X >> 4;
            var chunkZ = pos.Z >> 4;
            var isSlimeChunk = WorldgenRandom.SeedSlimeChunk(chunkX, chunkZ, worldGenLevel.GetSeed(), 987234911L)
                .NextInt(10) == 0;
            if (random.NextInt(10) == 0 && isSlimeChunk && pos.Y < 40)
                return CheckMobSpawnRules(type, level, pos);
        }
        return false;
    }

    private static bool CheckMobSpawnRules(EntityType<object> type, ServerLevel level, BlockPos pos)
        => SpawnPlacementTypes.OnGround.IsSpawnPositionOk(level, pos, type);
}

//MagmaCube the nether variant of the cube mobs, immune to fire and able to swim in lava, maps to vanilla net.minecraft.world.entity.monster.cubemob.MagmaCube
public sealed class MagmaCube : AbstractCubeMob, Enemy
{
    public MagmaCube(EntityType<object> type) : base(type)
    {
    }

    protected override void AddBehaviourGoals()
        => GoalSelector.AddGoal(2, new CubeMobAttackGoal(this));

    protected override void AddTargetingGoals()
    {
        TargetSelector.AddGoal(1, new NearestAttackableTargetGoal(this, typeof(Player), 10, true, false,
            (target, level) => Math.Abs(target.Pos.Y - Pos.Y) <= 4.0));
    }

    public static bool CheckMagmaCubeSpawnRules(EntityType<object> type, ServerLevel level,
        EntitySpawnReason spawnReason, BlockPos pos, RandomSource random)
    {
        var difficulty = Difficulty.ByName(level.DifficultyName) ?? Difficulty.Normal;
        return !ReferenceEquals(difficulty, Difficulty.Peaceful);
    }

    public override void SetSize(int size, bool updateHealth)
    {
        base.SetSize(size, updateHealth);
        var actualSize = GetSize();
        Attributes?.GetInstance(EntityAttributes.AttackDamage)?.SetBaseValue(actualSize);
        Attributes?.GetInstance(EntityAttributes.Armor)?.SetBaseValue(size * 3);
        XpReward = actualSize;
    }

    protected override object? GetParticleType() => ParticleTypes.Flame;

    protected override bool IsDealsDamage => !NoAi && IsAlive();

    protected override float GetAttackDamage() => base.GetAttackDamage() + 2.0f;

    protected override int GetJumpDelay() => base.GetJumpDelay() * 4;

    protected override void DecreaseSquish() => TargetSquish *= 0.9f;

    public override void JumpFromGround()
    {
        var movement = Velocity;
        var sizeJumpBoost = GetSize() * 0.1f;
        Velocity = new Vec3(movement.X, GetJumpPower() + sizeJumpBoost, movement.Z);
    }

    public override void JumpInLiquid(TagKey<Fluid> type)
    {
        if (type == FluidTags.Lava)
        {
            var movement = Velocity;
            Velocity = new Vec3(movement.X, 0.22f + GetSize() * 0.05f, movement.Z);
            return;
        }
        base.JumpInLiquid(type);
    }

    protected override bool CanBeABaby() => false;

    public override SpawnGroupData? FinalizeSpawn(ServerLevel level, EntitySpawnReason spawnReason,
        SpawnGroupData? groupData)
    {
        groupData ??= new AgeableMobGroupData(false);
        return base.FinalizeSpawn(level, spawnReason, groupData);
    }

    public override SoundEvent? GetHurtSound(DamageSource source)
        => IsTiny() ? SoundEvents.MagmaCubeHurtSmall : SoundEvents.MagmaCubeHurt;

    public override SoundEvent? GetDeathSound()
        => IsTiny() ? SoundEvents.MagmaCubeDeathSmall : SoundEvents.MagmaCubeDeath;

    protected override SoundEvent GetSquishSound()
        => IsTiny() ? SoundEvents.MagmaCubeSquishSmall : SoundEvents.MagmaCubeSquish;

    protected override SoundEvent GetJumpSound() => SoundEvents.MagmaCubeJump;

    //ApplyDefaultPhysics applies lava drag and buoyancy instead of air gravity while submerged, maps to vanilla travelInLava
    protected override void ApplyDefaultPhysics()
    {
        if (IsInLava)
        {
            Move(Velocity);
            var movement = Velocity;
            var shallow = GetFluidHeight(FluidTags.Lava) <= GetFluidJumpThreshold();
            var slowDown = shallow ? 0.8f : 0.5f;
            Velocity = new Vec3(movement.X * 0.5, movement.Y * slowDown - DefaultGravity / 4.0, movement.Z * 0.5);
            return;
        }
        base.ApplyDefaultPhysics();
    }
}
