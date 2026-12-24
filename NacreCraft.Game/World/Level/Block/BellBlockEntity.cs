using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Entity.Raid;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//BellBlockEntity bell block entity, maps to vanilla net.minecraft.world.level.block.entity.BellBlockEntity
//Runs the ring shake animation, notifies nearby mobs through their brain memory and makes nearby raiders glow when resonating
public sealed class BellBlockEntity : BlockEntity, IBlockEntityTriggerEvent
{
    public const int EventBellRing = 1;
    private const int Duration = 50;
    private const int GlowDuration = 60;
    private const int MinTicksBetweenSearches = 60;
    private const int MaxResonationTicks = 40;
    private const int TicksBeforeResonation = 5;
    private const int SearchRadius = 48;
    private const int HearBellRadius = 32;
    private const int HighlightRaidersRadius = 48;

    private static readonly SoundEvent BellResonateSound =
        new(Identifier.WithDefaultNamespace("block.bell.resonate"));

    private long _lastRingTimestamp;
    private List<LivingEntity>? _nearbyEntities;
    private bool _resonating;
    private int _resonationTicks;
    private int _ticks;
    private bool _shaking;
    private Direction? _clickDirection;

    public BellBlockEntity(BlockPos pos) : base(BlockEntityTypes.BELL, pos) { }

    //Ticks tick count since the bell started shaking, maps to vanilla ticks
    public int Ticks => _ticks;

    //Shaking whether the bell is still swinging, maps to vanilla shaking
    public bool Shaking => _shaking;

    //ClickDirection direction the last hit came from, maps to vanilla clickDirection
    public Direction? ClickDirection => _clickDirection;

    //Resonating whether the bell is resonating with nearby raiders, maps to vanilla resonating
    public bool Resonating => _resonating;

    //ResonationTicks ticks the bell has been resonating, maps to vanilla resonationTicks
    public int ResonationTicks => _resonationTicks;

    //TriggerEvent starts the ring animation when the block receives event 1, maps to vanilla triggerEvent
    public bool TriggerEvent(int paramA, int paramB)
    {
        if (paramA != EventBellRing) return false;
        UpdateEntities();
        _resonationTicks = 0;
        _clickDirection = Direction.From3DDataValue(paramB);
        _ticks = 0;
        _shaking = true;
        return true;
    }

    //OnHit starts the ring animation and broadcasts the block event, maps to vanilla onHit
    public void OnHit(Direction clickDirection)
    {
        _clickDirection = clickDirection;
        if (_shaking) _ticks = 0;
        else _shaking = true;
        if (Level is ServerLevel level && level.GetBlockState(Pos) is { } state)
            level.BlockEvent(Pos, state.Owner, EventBellRing, clickDirection.Id3D);
    }

    //UpdateEntities refreshes the nearby living entities and stores the heard-bell time in their brains, maps to vanilla updateEntities
    private void UpdateEntities()
    {
        if (Level is not ServerLevel level) return;
        if (level.GameTime > _lastRingTimestamp + MinTicksBetweenSearches || _nearbyEntities is null)
        {
            _lastRingTimestamp = level.GameTime;
            var area = new AABB(Pos.X, Pos.Y, Pos.Z, Pos.X + 1.0, Pos.Y + 1.0, Pos.Z + 1.0)
                .Inflate(SearchRadius, SearchRadius, SearchRadius);
            _nearbyEntities = level.GetEntitiesOfClass<LivingEntity>(area).ToList();
        }
        foreach (var entity in _nearbyEntities)
        {
            if (!entity.IsAlive() || entity.IsRemoved || !CloserToCenterThan(Pos, entity.Pos, HearBellRadius)) continue;
            entity.GetBrainOrNull()?.SetMemory(MemoryModuleType.HeardBellTime, level.GameTime);
        }
    }

    //Tick advances the ring animation, starts resonation when raiders are nearby and glows them when it ends, maps to vanilla serverTick
    public override void Tick()
    {
        if (Level is not ServerLevel level) return;
        if (_shaking) _ticks++;
        if (_ticks >= Duration)
        {
            _shaking = false;
            _ticks = 0;
        }
        if (_ticks >= TicksBeforeResonation && _resonationTicks == 0 && AreRaidersNearby(Pos, _nearbyEntities))
        {
            _resonating = true;
            level.PlaySound(BellResonateSound, SoundSource.Blocks, Pos, 1.0f, 1.0f);
        }
        if (!_resonating) return;
        if (_resonationTicks < MaxResonationTicks)
        {
            _resonationTicks++;
            return;
        }
        MakeRaidersGlow(Pos, _nearbyEntities!);
        _resonating = false;
    }

    private static bool CloserToCenterThan(BlockPos center, Vec3 point, double distance)
        => new Vec3(center.X + 0.5, center.Y + 0.5, center.Z + 0.5).DistanceToSqr(point) < distance * distance;

    //AreRaidersNearby whether any living raider is within 32 blocks of the bell, maps to vanilla areRaidersNearby
    private static bool AreRaidersNearby(BlockPos bellPos, List<LivingEntity>? nearbyEntities)
    {
        if (nearbyEntities is null) return false;
        foreach (var entity in nearbyEntities)
        {
            if (!entity.IsAlive() || entity.IsRemoved
                || !CloserToCenterThan(bellPos, entity.Pos, HearBellRadius)
                || entity is not Raider) continue;
            return true;
        }
        return false;
    }

    //MakeRaidersGlow applies the glowing effect to raiders within 48 blocks, maps to vanilla makeRaidersGlow
    private static void MakeRaidersGlow(BlockPos bellPos, List<LivingEntity> nearbyEntities)
    {
        foreach (var entity in nearbyEntities)
        {
            if (!IsRaiderWithinRange(bellPos, entity)) continue;
            entity.AddEffect(new MobEffectInstance(MobEffects.GLOWING, GlowDuration, 0, false, true));
        }
    }

    private static bool IsRaiderWithinRange(BlockPos bellPos, LivingEntity entity)
        => entity.IsAlive() && !entity.IsRemoved
           && CloserToCenterThan(bellPos, entity.Pos, HighlightRaidersRadius)
           && entity is Raider;
}
