using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using TrialSpawnerState = NacreCraft.Registry.Enums.TrialSpawnerState;

namespace NacreCraft.Game.World.Level.Block;

//TrialSpawnerBlockEntity trial spawner block entity, maps to vanilla net.minecraft.world.level.block.entity.TrialSpawnerBlockEntity
public sealed class TrialSpawnerBlockEntity : BlockEntity, TrialSpawner.StateAccessor, Spawner
{
    private readonly TrialSpawner _trialSpawner;

    public TrialSpawnerBlockEntity(BlockPos pos) : base(BlockEntityTypes.TRIAL_SPAWNER, pos)
    {
        _trialSpawner = new TrialSpawner(TrialSpawner.FullConfig.DEFAULT, this,
            PlayerDetector.NoCreativePlayers, PlayerDetector.EntitySelector.SelectFromLevel);
    }

    public TrialSpawner GetTrialSpawner() => _trialSpawner;

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        _trialSpawner.Load(tag);
        if (Level is not null) MarkUpdated();
    }

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        _trialSpawner.Store(tag);
    }

    public override CompoundTag GetUpdateTag()
        => _trialSpawner.GetStateData().GetUpdateTag(GetState());

    public void SetEntityId(EntityType<object>? type, RandomSource random)
    {
        if (type is null || Level is not ServerLevel level) return;
        _trialSpawner.OverrideEntityToSpawn(type, level);
        MarkUpdated();
    }

    public TrialSpawnerState GetState()
    {
        if (Level is null) return TrialSpawnerState.inactive;
        var state = Level.GetBlockState(Pos);
        if (state is not { } blockState || blockState.Owner is not TrialSpawnerBlock) return TrialSpawnerState.inactive;
        return blockState.HasProperty(TrialSpawnerBlock.StateProperty)
            ? blockState.GetValue(TrialSpawnerBlock.StateProperty)
            : TrialSpawnerState.inactive;
    }

    public void SetState(ServerLevel level, TrialSpawnerState state)
    {
        var current = level.GetBlockState(Pos);
        if (current is not { } blockState || blockState.Owner is not TrialSpawnerBlock) return;
        level.SetBlock(Pos, blockState.SetValue(TrialSpawnerBlock.StateProperty, state), 3);
    }

    public void MarkUpdated() => Level?.BlockEntityChanged(Pos);

    public override void Tick()
    {
        if (Level is not ServerLevel level) return;
        var state = level.GetBlockState(Pos);
        if (state is not { } blockState || blockState.Owner is not TrialSpawnerBlock) return;
        _trialSpawner.TickServer(level, Pos, blockState.GetValue(TrialSpawnerBlock.OminousProperty));
    }
}
