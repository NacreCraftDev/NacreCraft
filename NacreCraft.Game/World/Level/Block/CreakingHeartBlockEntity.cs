using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Monster.Creaking;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using CreakingHeartState = NacreCraft.Registry.Enums.CreakingHeartState;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//CreakingHeartBlockEntity creaking heart block entity, maps to vanilla net.minecraft.world.level.block.entity.CreakingHeartBlockEntity
//Spawns and tracks the creaking protector, removes it on heart destruction, exposes distance based comparator output and resin hurt feedback
public sealed class CreakingHeartBlockEntity : BlockEntity
{
    public const int CreakingRoamingRadius = 32;
    private const int DistanceCreakingTooFar = 34;
    private const int UpdateTicks = 20;
    private const int UpdateTicksVariance = 5;
    private const int HurtCallTotalTicks = 100;

    private static readonly SoundEvent HurtSound = new(Identifier.WithDefaultNamespace("block.creaking_heart.hurt"));
    private static readonly SoundEvent SpawnSound = new(Identifier.WithDefaultNamespace("block.creaking_heart.spawn"));
    private static readonly SoundEvent CreakingSpawnSound = new(Identifier.WithDefaultNamespace("entity.creaking.spawn"));
    private static readonly SoundEvent ResinPlaceSound = new(Identifier.WithDefaultNamespace("block.resin.place"));

    private Creaking? _creaking;
    private Guid? _creakingId;
    private long _ticksExisted;
    private int _ticker;
    private int _emitter;
    private Vec3? _emitterTarget;
    private int _outputSignal;

    public CreakingHeartBlockEntity(BlockPos pos) : base(BlockEntityTypes.CREAKING_HEART, pos) { }

    public override void Tick()
    {
        if (Level is ServerLevel level && level.GetBlockState(Pos) is { } state) ServerTick(level, Pos, state, this);
    }

    public static void ServerTick(ServerLevel level, BlockPos pos, BlockState state, CreakingHeartBlockEntity entity)
    {
        entity._ticksExisted++;
        var computed = entity.ComputeAnalogOutputSignal();
        if (entity._outputSignal != computed)
        {
            entity._outputSignal = computed;
            level.UpdateNeighbourForOutputSignal(pos, state.Owner);
        }
        if (entity._emitter > 0)
        {
            if (entity._emitter % 10 == 0 && entity._emitterTarget is { } emitterTarget)
            {
                var heartCenter = new Vec3(pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5);
                var progress = 0.2f + 0.8f * (HurtCallTotalTicks - entity._emitter) / (float)HurtCallTotalTicks;
                var location = heartCenter.Subtract(emitterTarget).Multiply(progress).Add(emitterTarget);
                var soundPos = new BlockPos(Mth.Floor(location.X), Mth.Floor(location.Y), Mth.Floor(location.Z));
                var volume = entity._emitter / 2.0f / HurtCallTotalTicks + 0.5f;
                level.PlaySound(HurtSound, SoundSource.Blocks, soundPos, volume, 1.0f);
            }
            entity._emitter--;
        }
        if (entity._ticker-- >= 0) return;
        entity._ticker = level.Random.NextInt(UpdateTicksVariance) + UpdateTicks;
        var updatedState = UpdateCreakingState(level, state, pos, entity);
        if (updatedState != state)
        {
            level.SetBlock(pos, updatedState, 3);
            if (updatedState.GetValue(CreakingHeartBlock.StateProperty) == CreakingHeartState.uprooted) return;
        }
        var protector = entity.GetCreakingProtector();
        if (entity._creakingId is not null || entity._creaking is not null)
        {
            if (protector is { } creaking)
            {
                if (creaking.GetHomePos() is { } home && home != pos
                    || entity.DistanceToCreaking() > DistanceCreakingTooFar
                    || creaking.PlayerIsStuckInYou())
                    entity.RemoveProtector(null);
            }
            return;
        }
        if (updatedState.GetValue(CreakingHeartBlock.StateProperty) != CreakingHeartState.awake) return;
        var rules = level.GameRules;
        if (rules is not null && !rules.GetBool(GameRules.SpawnMonsters)) return;
        if (level.DifficultyName == Difficulty.Peaceful.Name) return;
        var hasPlayer = false;
        foreach (var player in level.GetEntitiesOfClass<Player>(new AABB(pos.X - 32.0, pos.Y - 32.0, pos.Z - 32.0,
                     pos.X + 33.0, pos.Y + 33.0, pos.Z + 33.0)))
        {
            if (player.IsSpectator() || player.IsRemoved) continue;
            if (player.DistanceToSqr(pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5) <= 32.0 * 32.0)
            {
                hasPlayer = true;
                break;
            }
        }
        if (!hasPlayer) return;
        if (SpawnProtector(level, entity) is { } spawned)
        {
            entity.SetCreakingInfo(spawned);
            spawned.PlaySound(CreakingSpawnSound, SoundSource.Neutral, 1.0f, 1.0f);
            level.PlaySound(SpawnSound, SoundSource.Blocks, pos, 1.0f, 1.0f);
        }
    }

    private static BlockState UpdateCreakingState(ServerLevel level, BlockState state, BlockPos pos,
        CreakingHeartBlockEntity entity)
    {
        if (!CreakingHeartBlock.HasRequiredLogs(state, level, pos) && entity._creaking is null && entity._creakingId is null)
            return state.SetValue(CreakingHeartBlock.StateProperty, CreakingHeartState.uprooted);
        var hasLogs = CreakingHeartBlock.HasRequiredLogs(state, level, pos);
        return state.SetValue(CreakingHeartBlock.StateProperty,
            hasLogs ? CreakingHeartState.awake : CreakingHeartState.dormant);
    }

    private double DistanceToCreaking()
        => _creaking is { } creaking
            ? Math.Sqrt(creaking.Pos.DistanceToSqr(new Vec3(Pos.X + 0.5, Pos.Y, Pos.Z + 0.5)))
            : 0.0;

    private void ClearCreakingInfo()
    {
        _creaking = null;
        _creakingId = null;
        _outputSignal = 0;
        MarkUpdated();
    }

    public void SetCreakingInfo(Creaking creaking)
    {
        _creaking = creaking;
        _creakingId = creaking.Uuid;
        MarkUpdated();
    }

    public void SetCreakingInfo(Guid uuid)
    {
        _creaking = null;
        _creakingId = uuid;
        _ticksExisted = 0;
        MarkUpdated();
    }

    public Creaking? GetCreakingProtector()
    {
        if (_creaking is { } direct)
        {
            if (!direct.IsRemoved) return direct;
            SetCreakingInfo(direct.Uuid);
        }
        if (_creakingId is not { } id || Level is not ServerLevel level) return null;
        if (level.GetEntity(id) is Creaking resolved)
        {
            SetCreakingInfo(resolved);
            return resolved;
        }
        if (_ticksExisted >= 30) ClearCreakingInfo();
        return null;
    }

    private static Creaking? SpawnProtector(ServerLevel level, CreakingHeartBlockEntity entity)
    {
        var type = EntityTypes.CREAKING;
        var collision = new LevelCollisionGetter(level, level.MinBuildHeight >> 4,
            (level.MaxBuildHeight - level.MinBuildHeight) >> 4);
        CollisionGetter collisionGetter = collision;
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var x = entity.Pos.X + level.Random.NextInt(33) - 16 + 0.5;
            var y = entity.Pos.Y + level.Random.NextInt(17) - 8;
            var z = entity.Pos.Z + level.Random.NextInt(33) - 16 + 0.5;
            if (!collisionGetter.NoCollision(type.GetSpawnAABB(x, y, z))) continue;
            if (type.Create(level) is not Creaking creaking) continue;
            creaking.SetTransient(entity.Pos);
            creaking.SetPos(new Vec3(x, y, z));
            if (!level.AddEntity(creaking)) continue;
            level.GameEvent(creaking, NacreCraft.Registry.GameEvent.EntityPlace, new BlockPos(Mth.Floor(x), Mth.Floor(y), Mth.Floor(z)));
            level.BroadcastEntityEvent(creaking, 60);
            return creaking;
        }
        return null;
    }

    public void CreakingHurt()
    {
        if (GetCreakingProtector() is not { } creaking || Level is not ServerLevel level) return;
        if (_emitter > 0) return;
        _emitter = HurtCallTotalTicks;
        _emitterTarget = creaking.Pos.Add(0.0, creaking.Height * 0.5, 0.0);
        if (level.GetBlockState(Pos) is { } state
            && state.GetValue(CreakingHeartBlock.StateProperty) == CreakingHeartState.awake)
        {
            for (var i = 0; i < level.Random.NextInt(2) + 2; i++)
            {
                if (SpreadResin(level) is not { } resinPos) continue;
                level.PlaySound(ResinPlaceSound, SoundSource.Blocks, resinPos, 1.0f, 1.0f);
                level.GameEvent(null, NacreCraft.Registry.GameEvent.BlockPlace, resinPos);
            }
        }
    }

    private BlockPos? SpreadResin(ServerLevel level)
    {
        var resinBlock = Blocks.GetBlock("resin_clump");
        if (resinBlock is null) return null;
        for (var attempt = 0; attempt < 16; attempt++)
        {
            var offset = new BlockPos(level.Random.NextInt(9) - 4, level.Random.NextInt(5) - 2,
                level.Random.NextInt(9) - 4);
            var logPos = new BlockPos(Pos.X + offset.X, Pos.Y + offset.Y, Pos.Z + offset.Z);
            var logState = level.GetBlockState(logPos);
            if (logState is not { } log || !IsPaleOakLog(log)) continue;
            var direction = Direction.Values[level.Random.NextInt(Direction.Values.Length)];
            var targetPos = logPos.Offset(direction);
            var targetState = level.GetBlockState(targetPos);
            if (targetState is { } target && !target.IsAir) continue;
            level.SetBlock(targetPos, resinBlock.DefaultBlockState, 3);
            return targetPos;
        }
        return null;
    }

    private static bool IsPaleOakLog(BlockState state)
    {
        var path = state.Owner.Id.Path;
        return path.Contains("pale_oak_", StringComparison.Ordinal)
               && (path.Contains("log", StringComparison.Ordinal) || path.Contains("wood", StringComparison.Ordinal));
    }

    public void RemoveProtector(DamageSource? damageSource)
    {
        if (GetCreakingProtector() is not { } creaking)
        {
            if (_creakingId is not null || _creaking is not null) ClearCreakingInfo();
            return;
        }
        if (damageSource is null)
        {
            creaking.TearDown();
        }
        else
        {
            creaking.CreakingDeathEffects(damageSource);
        }
        ClearCreakingInfo();
    }

    public bool IsProtector(Creaking creaking) => ReferenceEquals(GetCreakingProtector(), creaking);

    public int GetAnalogOutputSignal() => _outputSignal;

    public int ComputeAnalogOutputSignal()
    {
        if (_creaking is null && _creakingId is null) return 0;
        if (GetCreakingProtector() is null) return 0;
        var distance = Math.Clamp(DistanceToCreaking(), 0.0, 32.0) / 32.0;
        return 15 - (int)Math.Floor(distance * 15.0);
    }

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        if (_creaking is { } creaking) tag.PutString("creaking", creaking.Uuid.ToString());
        else if (_creakingId is { } id) tag.PutString("creaking", id.ToString());
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        _creaking = null;
        _creakingId = null;
        if (tag.GetString("creaking") is { } idText && Guid.TryParse(idText.Value, out var id))
            SetCreakingInfo(id);
    }

    public override void OnRemoved() => RemoveProtector(null);

    private void MarkUpdated() => Level?.BlockEntityChanged(Pos);
}
