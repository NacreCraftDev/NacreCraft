using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.Block;

//SpawnerBlockEntity mob spawner block entity, maps to vanilla net.minecraft.world.level.block.entity.SpawnerBlockEntity
//Wraps BaseSpawner, broadcasts the block event used to reset client spin, and saves/loads its spawn data
public sealed class SpawnerBlockEntity : BlockEntity, Spawner, IBlockEntityTriggerEvent
{
    private readonly BaseSpawner _spawner;

    public SpawnerBlockEntity(BlockPos pos) : base(BlockEntityTypes.SPAWNER, pos)
        => _spawner = new SpawnerImpl(this);

    public BaseSpawner GetSpawner() => _spawner;

    public override void Tick()
    {
        if (Level is ServerLevel level) _spawner.ServerTick(level, Pos);
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        _spawner.Load(Level as ServerLevel, Pos, tag);
    }

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        _spawner.Save(tag);
    }

    public override CompoundTag GetUpdateTag()
    {
        var tag = base.GetUpdateTag();
        tag.Remove("SpawnPotentials");
        return tag;
    }

    public bool TriggerEvent(int paramA, int paramB) => _spawner.OnEventTriggered(paramA);

    public void SetEntityId(EntityType<object>? type, RandomSource random)
    {
        _spawner.SetEntityId(type, Level as ServerLevel, random, Pos);
        SetChanged();
    }

    private void SetChanged() => Level?.BlockEntityChanged(Pos);

    //SpawnerImpl binds BaseSpawner to the spawner block and syncs spawn data changes
    private sealed class SpawnerImpl(SpawnerBlockEntity owner) : BaseSpawner
    {
        public override void BroadcastEvent(ServerLevel level, BlockPos pos, int id)
            => level.BlockEvent(pos, Blocks.GetBlock("spawner"), id, 0);

        protected override void SetNextSpawnData(ServerLevel? level, BlockPos pos, SpawnData nextSpawnData)
        {
            base.SetNextSpawnData(level, pos, nextSpawnData);
            if (level is not null) owner.SetChanged();
        }
    }
}
