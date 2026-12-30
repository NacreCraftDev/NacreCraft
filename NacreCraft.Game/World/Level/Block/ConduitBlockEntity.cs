using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Monster;
using NacreCraft.Game.World.Particle;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.Block;

//ConduitBlockEntity conduit frame detection, effect aura and hostile target damage, maps to vanilla net.minecraft.world.level.block.entity.ConduitBlockEntity
//Rechecks its 5x5x5 frame every 40 ticks, powers nearby players in water and shoots hostile targets once 42 frame blocks surround it
public sealed class ConduitBlockEntity : BlockEntity
{
    private const int EffectDuration = 13;
    private const float RotationSpeed = -0.0375f;
    private const int MinActiveSize = 16;
    private const int MinKillSize = 42;
    private const int KillRange = 8;

    private static readonly NacreCraft.Registry.Block[] ValidBlocks =
    {
        Blocks.GetBlock("prismarine"),
        Blocks.GetBlock("prismarine_bricks"),
        Blocks.GetBlock("sea_lantern"),
        Blocks.GetBlock("dark_prismarine"),
    };

    private readonly List<BlockPos> _effectBlocks = new();
    private float _activeRotation;
    private bool _isActive;
    private bool _isHunting;
    private EntityReference<LivingEntity>? _destroyTarget;
    private long _nextAmbientSoundActivation;

    public ConduitBlockEntity(BlockPos pos) : base(BlockEntityTypes.CONDUIT, pos) { }

    public int TickCount { get; private set; }

    public IReadOnlyList<BlockPos> EffectBlocks => _effectBlocks;

    public EntityReference<LivingEntity>? DestroyTarget => _destroyTarget;

    public bool IsActive => _isActive;

    public bool IsHunting => _isHunting;

    //GetActiveRotation animation progress for the client rotation renderer, maps to vanilla getActiveRotation
    public float GetActiveRotation(float partialTick) => (_activeRotation + partialTick) * RotationSpeed;

    public override void Tick()
    {
        if (Level is ServerLevel level && level.GetBlockState(Pos) is { } state)
            ServerTick(level, Pos, state, this);
    }

    //ClientTick client-side visual update, maps to vanilla clientTick
    //The server-side level type is used because the project has no separate client level in this layer
    public static void ClientTick(ServerLevel level, BlockPos pos, BlockState state, ConduitBlockEntity entity)
    {
        entity.TickCount++;
        var gameTime = level.GameTime;
        var effectBlocks = entity._effectBlocks;
        if (gameTime % 40L == 0L)
        {
            entity._isActive = UpdateShape(level, pos, effectBlocks);
            UpdateHunting(entity, effectBlocks);
        }
        AnimationTick(level, pos, entity, level.Random);
        if (entity.IsActive) entity._activeRotation += 1.0f;
    }

    //ServerTick server frame scan, activation sounds, player effects and target attacks, maps to vanilla serverTick
    public static void ServerTick(ServerLevel level, BlockPos pos, BlockState state, ConduitBlockEntity entity)
    {
        entity.TickCount++;
        var gameTime = level.GameTime;
        var effectBlocks = entity._effectBlocks;
        if (gameTime % 40L == 0L)
        {
            var active = UpdateShape(level, pos, effectBlocks);
            if (active != entity._isActive)
            {
                var sound = active ? SoundEvents.ConduitActivate : SoundEvents.ConduitDeactivate;
                level.PlaySound(sound, SoundSource.Blocks, pos, 1.0f, 1.0f);
            }
            entity._isActive = active;
            UpdateHunting(entity, effectBlocks);
            if (active)
            {
                ApplyEffects(level, pos, effectBlocks);
                UpdateAndAttackTarget(level, pos, entity, effectBlocks.Count >= MinKillSize);
            }
        }
        if (!entity._isActive) return;
        if (gameTime % 80L == 0L)
            level.PlaySound(SoundEvents.ConduitAmbient, SoundSource.Blocks, pos, 1.0f, 1.0f);
        if (gameTime > entity._nextAmbientSoundActivation)
        {
            entity._nextAmbientSoundActivation = gameTime + 60L + level.Random.NextInt(40);
            level.PlaySound(SoundEvents.ConduitAmbientShort, SoundSource.Blocks, pos, 1.0f, 1.0f);
        }
    }

    private static void UpdateHunting(ConduitBlockEntity entity, List<BlockPos> effectBlocks)
        => entity._isHunting = effectBlocks.Count >= MinKillSize;

    //UpdateShape checks the inner 3x3x3 water cube and counts valid frame blocks in the surrounding shell, maps to vanilla updateShape
    public static bool UpdateShape(ServerLevel level, BlockPos worldPosition, List<BlockPos> effectBlocks)
    {
        effectBlocks.Clear();
        for (var ox = -1; ox <= 1; ox++)
        for (var oy = -1; oy <= 1; oy++)
        for (var oz = -1; oz <= 1; oz++)
        {
            var testPos = worldPosition.Offset(ox, oy, oz);
            if (!level.GetFluidState(testPos).IsWater) return false;
        }
        for (var ox = -2; ox <= 2; ox++)
        for (var oy = -2; oy <= 2; oy++)
        for (var oz = -2; oz <= 2; oz++)
        {
            var ax = Math.Abs(ox);
            var ay = Math.Abs(oy);
            var az = Math.Abs(oz);
            if (ax <= 1 && ay <= 1 && az <= 1) continue;
            if ((ox != 0 || (ay != 2 && az != 2))
                && (oy != 0 || (ax != 2 && az != 2))
                && (oz != 0 || (ax != 2 && ay != 2))) continue;
            var testPos = worldPosition.Offset(ox, oy, oz);
            var testBlock = level.GetBlockState(testPos);
            if (testBlock is not { } blockState) continue;
            foreach (var type in ValidBlocks)
                if (blockState.Is(type))
                {
                    effectBlocks.Add(testPos);
                    break;
                }
        }
        return effectBlocks.Count >= MinActiveSize;
    }

    //ApplyEffects grants conduit power to players in water or rain inside the range derived from the frame size, maps to vanilla applyEffects
    public static void ApplyEffects(ServerLevel level, BlockPos worldPosition, List<BlockPos> effectBlocks)
    {
        var activeSize = effectBlocks.Count;
        var effectRange = activeSize / 7 * 16;
        var x = worldPosition.X;
        var y = worldPosition.Y;
        var z = worldPosition.Z;
        var area = new AABB(x, y, z, x + 1, y + 1, z + 1)
            .Inflate(effectRange, effectRange, effectRange)
            .ExpandTowards(new Vec3(0.0, level.MaxBuildHeight - level.MinBuildHeight, 0.0));
        var players = level.GetEntitiesOfClass<Player>(area);
        foreach (var player in players)
        {
            if (!player.BlockPosition().AsVec3i().CloserThan(worldPosition.AsVec3i(), effectRange)
                || !player.IsInWaterOrRain(level)) continue;
            player.AddEffect(new MobEffectInstance(MobEffects.CONDUIT_POWER, EffectDuration * 20, 0, true, true));
        }
    }

    private static void UpdateAndAttackTarget(ServerLevel level, BlockPos worldPosition,
        ConduitBlockEntity entity, bool isActive)
    {
        var newDestroyTarget = UpdateDestroyTarget(entity._destroyTarget, level, worldPosition, isActive);
        var targetEntity = EntityReference<LivingEntity>.GetLivingEntity(newDestroyTarget, level);
        if (targetEntity is not null)
        {
            level.PlaySound(SoundEvents.ConduitAttackTarget, SoundSource.Blocks, targetEntity.Pos.X,
                targetEntity.Pos.Y, targetEntity.Pos.Z, 1.0f, 1.0f);
            targetEntity.HurtServer(level, targetEntity.DamageSources().Magic(), 4.0f);
        }
        if (Equals(newDestroyTarget, entity._destroyTarget)) return;
        entity._destroyTarget = newDestroyTarget;
        level.BlockEntityChanged(worldPosition);
    }

    //UpdateDestroyTarget keeps a living target within kill range or picks a new one while active, maps to vanilla updateDestroyTarget
    public static EntityReference<LivingEntity>? UpdateDestroyTarget(EntityReference<LivingEntity>? target,
        ServerLevel level, BlockPos pos, bool isActive)
    {
        if (!isActive) return null;
        if (target is null) return SelectNewTarget(level, pos);
        var targetEntity = EntityReference<LivingEntity>.GetLivingEntity(target, level);
        if (targetEntity is null || !targetEntity.IsAlive()
            || !targetEntity.BlockPosition().AsVec3i().CloserThan(pos.AsVec3i(), KillRange)) return null;
        return target;
    }

    //SelectNewTarget picks a random hostile entity in water or rain within 8 blocks, maps to vanilla selectNewTarget
    public static EntityReference<LivingEntity>? SelectNewTarget(ServerLevel level, BlockPos pos)
    {
        var area = new AABB(pos.X, pos.Y, pos.Z, pos.X + 1, pos.Y + 1, pos.Z + 1)
            .Inflate(KillRange, KillRange, KillRange);
        var candidates = level.GetEntitiesOfClass<LivingEntity>(area,
            input => input is Enemy && input.IsInWaterOrRain(level));
        if (candidates.Count == 0) return null;
        return EntityReference<LivingEntity>.Of(candidates[level.Random.NextInt(candidates.Count)]);
    }

    //AnimationTick emits nautilus particles from frame blocks and the hunted target, maps to vanilla animationTick
    public static void AnimationTick(ServerLevel level, BlockPos worldPosition, ConduitBlockEntity entity,
        RandomSource random)
    {
        var hh = Mth.Sin((entity.TickCount + 35) * 0.1f) / 2.0f + 0.5;
        hh = (hh * hh + hh) * 0.3;
        var particleEnd = new Vec3(worldPosition.X + 0.5, worldPosition.Y + 1.5 + hh, worldPosition.Z + 0.5);
        foreach (var effectPos in entity._effectBlocks)
        {
            if (random.NextInt(50) != 0) continue;
            var delta = new BlockPos(effectPos.X - worldPosition.X, effectPos.Y - worldPosition.Y,
                effectPos.Z - worldPosition.Z);
            var dx = -0.5f + random.NextFloat() + delta.X;
            var dy = -2.0f + random.NextFloat() + delta.Y;
            var dz = -0.5f + random.NextFloat() + delta.Z;
            level.SendParticles(ParticleTypes.Nautilus.Options, particleEnd, new Vec3(dx, dy, dz), 0.0f, 1);
        }
        var destroyTarget = EntityReference<LivingEntity>.GetLivingEntity(entity._destroyTarget, level);
        if (destroyTarget is null) return;
        var targetPosition = new Vec3(destroyTarget.Pos.X, destroyTarget.Pos.Y + destroyTarget.EyeHeight,
            destroyTarget.Pos.Z);
        var randx = (-0.5f + random.NextFloat()) * (3.0f + (float)destroyTarget.Width);
        var randy = -1.0f + random.NextFloat() * (float)destroyTarget.Height;
        var randz = (-0.5f + random.NextFloat()) * (3.0f + (float)destroyTarget.Width);
        level.SendParticles(ParticleTypes.Nautilus.Options, targetPosition, new Vec3(randx, randy, randz), 0.0f, 1);
    }

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        _destroyTarget?.Store(tag, "Target");
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        _destroyTarget = EntityReference<LivingEntity>.Read(tag, "Target");
    }
}
