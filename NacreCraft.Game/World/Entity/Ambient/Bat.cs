using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai.Targeting;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Entity.Ambient;

//Bat an ambient flying mob that rests on ceilings and avoids players, maps to vanilla net.minecraft.world.entity.ambient.Bat
//Vanilla client-only animation states and render sync are carried as plain state because NC has no bat renderer yet
public class Bat : AmbientCreature
{
    public const float FLAP_LENGTH_SECONDS = 0.5f;
    public const float TICKS_PER_FLAP = 10.0f;
    private const byte FlagResting = 1;
    private const byte DefaultFlags = 0;

    private static readonly EntityDataAccessor<byte> DataFlags =
        new(16, EntityDataSerializers.Byte);

    private static readonly TargetingConditions BatRestingTargeting =
        TargetingConditions.ForNonCombat().Range(4.0);

    private readonly AnimationState _flyAnimationState;
    private readonly AnimationState _restAnimationState;
    private BlockPos? _targetPosition;

    public Bat(EntityType<object> type) : base(type)
    {
        _flyAnimationState = new AnimationState();
        _restAnimationState = new AnimationState();
        SyncedData.Define(DataFlags, DefaultFlags);
        //Vanilla sets resting true for server levels in the constructor; NC cannot see the level until after construction
        SetResting(true);
    }

    public AnimationState FlyAnimationState => _flyAnimationState;

    public AnimationState RestAnimationState => _restAnimationState;

    public override double EyeHeight => 0.45;

    public override bool IsFlapping() => !IsResting() && TickCount % 10 == 0;

    public override float GetSoundVolume() => 0.1f;

    public override float GetVoicePitch() => base.GetVoicePitch() * 0.95f;

    public override SoundEvent? GetAmbientSound()
    {
        if (IsResting() && GetRandom().NextInt(4) != 0) return null;
        return SoundEvents.BatAmbient;
    }

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.BatHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.BatDeath;

    public override bool IsPushable => false;

    public override void DoPush(NacreCraft.Registry.Entity entity)
    {
    }

    public override void PushEntities()
    {
    }

    public bool IsResting() => (SyncedData.Get(DataFlags) & FlagResting) != 0;

    public void SetResting(bool resting)
    {
        var current = SyncedData.Get(DataFlags);
        SyncedData.Set(DataFlags, resting ? (byte)(current | FlagResting) : (byte)(current & ~FlagResting));
    }

    public override void Tick()
    {
        //NC runs gravity before server AI within Mob.tick, so pin the resting body to the ceiling before the base tick
        //and again after it; otherwise the one-tick gravity step changes the block above the bat mid-tick
        if (IsResting())
        {
            SetDeltaMovement(Vec3.Zero);
            SetPosRaw(Pos.X, Math.Floor(Pos.Y) + 1.0 - Height, Pos.Z);
        }
        base.Tick();
        if (IsResting())
        {
            SetDeltaMovement(Vec3.Zero);
            SetPosRaw(Pos.X, Math.Floor(Pos.Y) + 1.0 - Height, Pos.Z);
        }
        else
        {
            SetDeltaMovement(new Vec3(Velocity.X, Velocity.Y * 0.6, Velocity.Z));
        }
        SetupAnimationStates();
    }

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel level) return;
        var pos = BlockPosition();
        var above = pos.Offset(0, 1, 0);
        if (IsResting())
        {
            if (IsRedstoneConductor(level, above))
            {
                if (GetRandom().NextInt(200) == 0) YRot = GetRandom().NextInt(360);
                if (FindNearestPlayer(level) is not null)
                {
                    SetResting(false);
                    level.LevelEvent(LevelEvent.SoundBatLiftoff, pos, 0);
                }
            }
            else
            {
                SetResting(false);
                level.LevelEvent(LevelEvent.SoundBatLiftoff, pos, 0);
            }
            return;
        }

        if (_targetPosition is { } currentTarget
            && (currentTarget.Y <= level.MinBuildHeight || level.GetBlockState(currentTarget) is { IsAir: false }))
            _targetPosition = null;

        if (_targetPosition is null || GetRandom().NextInt(30) == 0 || TargetCloserToCenter())
        {
            var x = Pos.X + GetRandom().NextInt(7) - GetRandom().NextInt(7);
            var y = Pos.Y + GetRandom().NextInt(6) - 2.0;
            var z = Pos.Z + GetRandom().NextInt(7) - GetRandom().NextInt(7);
            _targetPosition = new BlockPos(Mth.Floor(x), Mth.Floor(y), Mth.Floor(z));
        }

        var target = _targetPosition.Value;
        var dx = target.X + 0.5 - Pos.X;
        var dy = target.Y + 0.1 - Pos.Y;
        var dz = target.Z + 0.5 - Pos.Z;
        var movement = Velocity;
        var nextMovement = new Vec3(
            movement.X + (Math.Sign(dx) * 0.5 - movement.X) * 0.10000000149011612,
            movement.Y + (Math.Sign(dy) * 0.699999988079071 - movement.Y) * 0.10000000149011612,
            movement.Z + (Math.Sign(dz) * 0.5 - movement.Z) * 0.10000000149011612);
        SetDeltaMovement(nextMovement);
        var targetYaw = (float)(Math.Atan2(nextMovement.Z, nextMovement.X) * (180.0 / Math.PI)) - 90.0f;
        var yawDiff = Mth.WrapDegrees(targetYaw - YRot);
        YRot += yawDiff;
        if (GetRandom().NextInt(100) == 0 && IsRedstoneConductor(level, above))
            SetResting(true);
    }

    public override bool HurtServer(ServerLevel level, DamageSource source, float amount)
    {
        if (IsResting()) SetResting(false);
        return base.HurtServer(level, source, amount);
    }

    public override bool CauseFallDamage(double fallDistance, float damageModifier) => false;

    public override bool IsIgnoringBlockTriggers => true;

    public static bool CheckBatSpawnRules(EntityType<object> type, ServerLevel level, EntitySpawnReason spawnReason,
        BlockPos pos, RandomSource random)
    {
        var surface = level.GetHeight(Heightmap.Types.WorldSurface, pos.X, pos.Z);
        if (pos.Y >= surface || random.NextBoolean()
            || level.GetMaxLocalRawBrightness(pos) > random.NextInt(4)
            || level.GetBlockState(pos.Offset(0, -1, 0)) is not { } below
            || !below.Is(BlockTags.BatsSpawnableOn))
            return false;
        return SpawnPlacementTypes.OnGround.IsSpawnPositionOk(level, pos, type);
    }

    public static void BootstrapSpawnPlacements()
        => SpawnPlacements.Register(EntityTypes.BAT, SpawnPlacementTypes.OnGround,
            NacreCraft.Registry.Heightmap.Types.MotionBlockingNoLeaves, CheckBatSpawnRules);

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutByte("BatFlags", SyncedData.Get(DataFlags));
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SyncedData.Set(DataFlags, tag.GetByteOr("BatFlags", (byte)0));
    }

    private bool TargetCloserToCenter() => _targetPosition is { } target
        && new Vec3(target.X + 0.5, target.Y + 0.5, target.Z + 0.5).DistanceToSqr(Pos) <= 4.0;

    private Player? FindNearestPlayer(ServerLevel level)
    {
        var candidates = level.GetEntitiesOfClass<Player>(BoundingBox.Inflate(4.0, 4.0, 4.0));
        Player? nearest = null;
        var nearestDistance = double.MaxValue;
        foreach (var candidate in candidates)
        {
            if (!BatRestingTargeting.Test(level, this, candidate)) continue;
            var distance = Pos.DistanceToSqr(candidate.Pos);
            if (distance >= nearestDistance) continue;
            nearestDistance = distance;
            nearest = candidate;
        }
        return nearest;
    }

    private static bool IsRedstoneConductor(ServerLevel level, BlockPos pos)
        => level.GetBlockState(pos) is { } state
           && state.Owner is BlockBehaviour behaviour
           && behaviour.IsRedstoneConductor(level, pos, state);

    private void SetupAnimationStates()
    {
        if (IsResting())
        {
            _flyAnimationState.Stop();
            _restAnimationState.StartIfStopped(TickCount);
        }
        else
        {
            _restAnimationState.Stop();
            _flyAnimationState.StartIfStopped(TickCount);
        }
    }
}
