using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Particle;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Entity;

//OminousItemSpawner a delayed item spawner, maps to vanilla net.minecraft.world.entity.OminousItemSpawner
//After a random 60..120 tick delay the stored item is spawned as an item or projectile with a wind-up sound and particle trail
public sealed class OminousItemSpawner : NacreCraft.Registry.Entity
{
    public const int SpawnItemDelayMin = 60;
    public const int SpawnItemDelayMax = 120;
    public const int TicksBeforeAboutToSpawnSound = 36;
    public const string TagSpawnItemAfterTicks = "spawn_item_after_ticks";
    public const string TagItem = "item";

    private const byte DataItemIndex = 8;

    private readonly EntityType<object> _type;
    private long _spawnItemAfterTicks;
    private ItemStack _item = ItemStack.Empty;

    public OminousItemSpawner() : this(EntityTypes.OMINOUS_ITEM_SPAWNER) { }

    public OminousItemSpawner(EntityType<object> type) : base()
    {
        _type = type;
        SyncedData.Define(DataItemIndex, EntityDataSerializers.ItemStackId, ItemStack.Empty);
    }

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    public override bool CanBeHitByProjectile => false;

    public override bool IsPickable => false;

    public override bool IsIgnoringBlockTriggers => true;

    public override bool IsPushable => false;

    public override NacreCraft.Registry.Enums.PushReaction PistonPushReaction
        => NacreCraft.Registry.Enums.PushReaction.ignore;

    public override bool Hurt(float amount, Vec3? knockbackSource = null) => false;

    public ItemStack Item
    {
        get => _item;
        set
        {
            _item = value.IsEmpty() ? ItemStack.Empty : value;
            SyncedData.Set(DataItemIndex, _item);
        }
    }

    public long SpawnItemAfterTicks => _spawnItemAfterTicks;

    //Create builds a spawner with a random delay in the vanilla 60..120 tick range, maps to vanilla create
    public static OminousItemSpawner Create(ServerLevel level, ItemStack item)
    {
        var spawner = new OminousItemSpawner(EntityTypes.OMINOUS_ITEM_SPAWNER)
        {
            Level = level,
            _spawnItemAfterTicks = level.Random.NextIntBetweenInclusive(SpawnItemDelayMin, SpawnItemDelayMax),
        };
        spawner.Item = item;
        return spawner;
    }

    //Create with an explicit delay, kept for tooling and tests
    public static OminousItemSpawner Create(ItemStack item, int delay)
    {
        var spawner = new OminousItemSpawner(EntityTypes.OMINOUS_ITEM_SPAWNER)
        {
            _spawnItemAfterTicks = delay,
        };
        spawner.Item = item;
        return spawner;
    }

    public override void Tick()
    {
        TickBase();
        if (Level is not ServerLevel level) return;
        TickServer(level);
    }

    private void TickServer(ServerLevel level)
    {
        if (TickCount == _spawnItemAfterTicks - TicksBeforeAboutToSpawnSound)
            level.PlaySound(SoundEvents.TrialSpawnerAboutToSpawnItem, SoundSource.Neutral, BlockPosition(), 1.0f, 1.0f);
        if (TickCount < _spawnItemAfterTicks) return;
        SpawnItem(level);
        Discard();
    }

    private void SpawnItem(ServerLevel level)
    {
        if (Item.IsEmpty()) return;
        NacreCraft.Registry.Entity spawned;
        if (Item.GetItem() is ProjectileItem projectileItem)
        {
            var config = projectileItem.CreateDispenseConfig();
            if (config.OverrideDispenseEvent is { } overrideEvent)
                level.LevelEvent(overrideEvent, BlockPosition(), 0);
            var direction = Direction.Down;
            var projectile = projectileItem.AsProjectile(Pos, Item);
            projectile.Level = level;
            projectile.SetOwner(this);
            projectileItem.Shoot(projectile, direction.StepX, direction.StepY, direction.StepZ,
                config.Power, config.Uncertainty);
            level.AddEntity(projectile);
            spawned = projectile;
        }
        else
        {
            var itemEntity = new ItemEntity(EntityTypes.ITEM, Pos.X, Pos.Y, Pos.Z, Item);
            level.AddEntity(itemEntity);
            spawned = itemEntity;
        }
        level.LevelEvent(LevelEvent.ParticlesTrialSpawnerSpawnItem, BlockPosition(), 1);
        level.GameEvent(spawned, GameEvent.EntityPlace, Pos);
        Item = ItemStack.Empty;
    }

    //AddParticles emits a short ominous spawning trail, maps to vanilla addParticles
    public void AddParticles()
    {
        if (Level is not ServerLevel level) return;
        var count = level.Random.NextIntBetweenInclusive(1, 3);
        for (var i = 0; i < count; i++)
        {
            var flyFrom = new Vec3(
                Pos.X + 0.4 * (level.Random.NextGaussian() - level.Random.NextGaussian()),
                Pos.Y + 0.4 * (level.Random.NextGaussian() - level.Random.NextGaussian()),
                Pos.Z + 0.4 * (level.Random.NextGaussian() - level.Random.NextGaussian()));
            var direction = flyFrom.Subtract(Pos);
            level.SendParticles(ParticleTypes.OminousSpawning.Options, Pos, direction, 0.0f, 1);
        }
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        if (!_item.IsEmpty()) ItemStack.WriteNbt(tag, TagItem, _item);
        tag.PutLong(TagSpawnItemAfterTicks, _spawnItemAfterTicks);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        Item = ItemStack.ReadNbt(tag.GetCompound(TagItem));
        _spawnItemAfterTicks = tag.GetLongOr(TagSpawnItemAfterTicks, 0L);
    }
}
