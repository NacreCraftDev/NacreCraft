using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//EnderChestBlockEntity ender chest block entity, maps to vanilla net.minecraft.world.level.block.entity.EnderChestBlockEntity
//Tracks the lid animation and the number of active viewers; the per-player inventory lives in PlayerEnderChestContainer
public sealed class EnderChestBlockEntity : BlockEntity, IBlockEntityTriggerEvent
{
    //Vanilla open/close sound ids; SoundEvents does not expose them yet, matching the chest constants
    private static readonly SoundEvent EnderChestOpenSound =
        new(Identifier.WithDefaultNamespace("block.ender_chest.open"));
    private static readonly SoundEvent EnderChestCloseSound =
        new(Identifier.WithDefaultNamespace("block.ender_chest.close"));

    private const double ContainerDistanceSqr = 64.0;
    private const int EventSetOpenCount = 1;
    private const int RecheckDelay = 5;

    private int _openCount;
    private bool _shouldBeOpen;
    private float _openness;
    private float _oOpenness;

    public EnderChestBlockEntity(BlockPos pos) : base(BlockEntityTypes.ENDER_CHEST, pos) { }

    //OpenCount current viewer count, maps to vanilla ContainerOpenersCounter.openerCount
    public int OpenCount => _openCount;

    //ShouldBeOpen whether the lid is currently swinging open, maps to vanilla ChestLidController.shouldBeOpen
    public bool ShouldBeOpen => _shouldBeOpen;

    //Openness current lid openness used by the block entity renderer, maps to vanilla openness
    public float Openness => _openness;

    //OOpenness previous lid openness, maps to vanilla oOpenness
    public float OOpenness => _oOpenness;

    //GetOpenNess interpolated lid openness for partial ticks, maps to vanilla LidBlockEntity.getOpenNess
    public float GetOpenNess(float partialTicks) => _oOpenness + (_openness - _oOpenness) * partialTicks;

    //StartOpen increments the viewer count and plays the open sound when the first viewer arrives
    public void StartOpen(Player? player)
    {
        if (player is not null && player.IsSpectator()) return;
        if (_openCount < 0) _openCount = 0;
        var previous = _openCount++;
        if (previous == 0)
        {
            if (Level is ServerLevel level)
            {
                PlayOpenCloseSound(level, opening: true);
                level.GameEvent(player, GameEvent.ContainerOpen, Pos);
                ScheduleRecheck(level);
            }
        }
        SignalOpenCount(previous, _openCount);
    }

    //StopOpen decrements the viewer count clamped at zero and plays the close sound when the last viewer leaves
    public void StopOpen(Player? player)
    {
        if (player is not null && player.IsSpectator()) return;
        if (_openCount <= 0)
        {
            SignalOpenCount(_openCount, 0);
            _openCount = 0;
            return;
        }
        var previous = _openCount--;
        if (_openCount == 0 && Level is ServerLevel level)
        {
            PlayOpenCloseSound(level, opening: false);
            level.GameEvent(player, GameEvent.ContainerClose, Pos);
        }
        SignalOpenCount(previous, _openCount);
    }

    //RecheckOpen recounts players whose ender chest menu is still open and closes stale viewers, maps to vanilla recheckOpen
    public void RecheckOpen()
    {
        if (Level is not ServerLevel level) return;
        var center = new Vec3(Pos.X + 0.5, Pos.Y + 0.5, Pos.Z + 0.5);
        var openers = 0;
        foreach (var player in level.GetEntitiesOfClass<Player>(
                     new AABB(center.X - 8.0, center.Y - 8.0, center.Z - 8.0,
                         center.X + 8.0, center.Y + 8.0, center.Z + 8.0)))
        {
            if (player.IsSpectator() || !player.EnderChestInventory.IsActiveChest(this)) continue;
            if (player.Pos.DistanceToSqr(center) > ContainerDistanceSqr) continue;
            openers++;
        }
        var previous = _openCount;
        if (previous != openers)
        {
            if (openers > 0 && previous == 0)
            {
                PlayOpenCloseSound(level, opening: true);
                level.GameEvent(null, GameEvent.ContainerOpen, Pos);
            }
            else if (openers == 0)
            {
                PlayOpenCloseSound(level, opening: false);
                level.GameEvent(null, GameEvent.ContainerClose, Pos);
            }
            _openCount = openers;
        }
        SignalOpenCount(previous, openers);
        if (openers > 0) ScheduleRecheck(level);
    }

    private void ScheduleRecheck(ServerLevel level)
    {
        if (level.GetBlockState(Pos) is { } state) level.ScheduleTick(Pos, state.Owner, RecheckDelay);
    }

    private void SignalOpenCount(int previous, int current)
    {
        if (previous == current || Level is not ServerLevel level) return;
        if (level.GetBlockState(Pos) is { } state) level.BlockEvent(Pos, state.Owner, EventSetOpenCount, current);
    }

    //PlayOpenCloseSound plays the ender chest sound with the vanilla pitch jitter
    private void PlayOpenCloseSound(ServerLevel level, bool opening)
        => level.PlaySound(opening ? EnderChestOpenSound : EnderChestCloseSound, SoundSource.Blocks, Pos, 0.5f,
            level.Random.NextFloat() * 0.1f + 0.9f);

    //StillValid whether the player is still close enough to keep the ender chest menu open
    public bool StillValid(ServerPlayer player)
    {
        if (Level is not ServerLevel level) return false;
        if (level.GetBlockEntity<EnderChestBlockEntity>(Pos) is not { } current) return false;
        if (!ReferenceEquals(current, this)) return false;
        var center = new Vec3(Pos.X + 0.5, Pos.Y + 0.5, Pos.Z + 0.5);
        return player.Position.DistanceToSqr(center) <= ContainerDistanceSqr;
    }

    //Tick advances the lid animation toward the requested open state, maps to the ChestLidController ticker
    public override void Tick() => TickLid();

    //TickLid advances the lid one tick, maps to vanilla ChestLidController.tickLid
    public void TickLid()
    {
        _oOpenness = _openness;
        if (!_shouldBeOpen && _openness > 0f)
            _openness = Math.Max(_openness - 0.1f, 0f);
        else if (_shouldBeOpen && _openness < 1f)
            _openness = Math.Min(_openness + 0.1f, 1f);
    }

    //TriggerEvent handles the block event that updates the lid open state, maps to vanilla BlockEntity.triggerEvent
    public bool TriggerEvent(int paramA, int paramB)
    {
        if (paramA == EventSetOpenCount)
        {
            _shouldBeOpen = paramB > 0;
            return true;
        }
        return false;
    }
}
