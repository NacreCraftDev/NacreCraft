using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Animal.Bee;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level.Block.Entity;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using RegEntity = NacreCraft.Registry.Entity;

namespace NacreCraft.Game.World.Level.Block;

//BeehiveBlockEntity beehive block entity, maps to vanilla net.minecraft.world.level.block.entity.BeehiveBlockEntity
//Stores up to three bees as entity data payloads, ticks their stay duration and releases them with flowers and honey transitions
public sealed class BeehiveBlockEntity : BlockEntity
{
    public const int MaxOccupants = 3;
    public const int MinOccupationTicksNectar = 2400;
    public const int MinOccupationTicksNectarless = 600;
    private const int MinTicksBeforeReenteringHive = 400;

    private static readonly SoundEvent EnterSound = new(Identifier.WithDefaultNamespace("block.beehive.enter"));
    private static readonly SoundEvent ExitSound = new(Identifier.WithDefaultNamespace("block.beehive.exit"));
    private static readonly SoundEvent WorkSound = new(Identifier.WithDefaultNamespace("block.beehive.work"));

    private readonly List<BeeData> _stored = new();
    private BlockPos? _savedFlowerPos;

    public BeehiveBlockEntity(BlockPos pos) : base(BlockEntityTypes.BEEHIVE, pos) { }

    public bool IsFireNearby()
    {
        if (Level is not ServerLevel level) return false;
        for (var x = -1; x <= 1; x++)
        for (var y = -1; y <= 1; y++)
        for (var z = -1; z <= 1; z++)
        {
            var state = level.GetBlockState(new BlockPos(Pos.X + x, Pos.Y + y, Pos.Z + z));
            if (state is { Owner.Id.Path: "fire" or "soul_fire" }) return true;
        }
        return false;
    }

    public bool IsEmpty() => _stored.Count == 0;

    public bool IsFull() => _stored.Count >= MaxOccupants;

    public int GetOccupantCount() => _stored.Count;

    public bool IsSedated() => Level is ServerLevel level && Blocks.CampfireBlock.IsSmokeyPos(level, Pos);

    public void StoreBee(Occupant occupant) => _stored.Add(new BeeData(occupant));

    //AddOccupant captures one bee into hive data and consumes the entity, maps to vanilla addOccupant
    public void AddOccupant(Bee bee)
    {
        if (IsFull()) return;
        bee.StopRiding();
        bee.EjectPassengers();
        var tag = new CompoundTag();
        bee.SaveWithoutId(tag);
        var type = bee.Type ?? EntityTypes.BEE;
        var holder = BuiltInRegistries.ENTITY_TYPE.WrapAsHolder(type);
        var occupant = new Occupant(TypedEntityData<Holder<EntityType<object>>>.Of(holder, tag), 0,
            bee.HasNectar() ? MinOccupationTicksNectar : MinOccupationTicksNectarless);
        StoreBee(occupant);
        if (Level is ServerLevel level)
        {
            if (bee.HasSavedFlowerPos() && bee.GetSavedFlowerPos() is { } flower && level.Random.NextBoolean())
                _savedFlowerPos = flower;
            level.PlaySound(EnterSound, SoundSource.Blocks, Pos, 1.0f, 1.0f);
            level.GameEvent(bee, GameEvent.BlockChange, Pos);
        }
        bee.Discard();
        SetChanged();
    }

    public void EmptyAllLivingFromHive(Player? player, BlockState state, BeeReleaseStatus releaseStatus)
    {
        var released = ReleaseAllOccupants(state, releaseStatus);
        if (player is null) return;
        foreach (var entity in released)
        {
            if (entity is not Bee bee) continue;
            if (player.Pos.DistanceToSqr(bee.Pos) > 16.0) continue;
            if (IsSedated()) bee.SetStayOutOfHiveCountdown(MinTicksBeforeReenteringHive);
            else bee.SetTarget(player);
        }
    }

    public List<RegEntity> ReleaseAllOccupants(BlockState state, BeeReleaseStatus releaseStatus)
    {
        var released = new List<RegEntity>();
        if (Level is not ServerLevel level) return released;
        _stored.RemoveAll(data => ReleaseOccupant(level, Pos, state, data.ToOccupant(), released, releaseStatus,
            _savedFlowerPos));
        if (released.Count > 0) SetChanged();
        return released;
    }

    //ReleaseOccupant recreates one stored bee at the hive exit, maps to vanilla releaseOccupant
    public static bool ReleaseOccupant(ServerLevel level, BlockPos pos, BlockState state, Occupant occupant,
        List<RegEntity>? spawned, BeeReleaseStatus releaseStatus, BlockPos? savedFlowerPos)
    {
        var facing = state.GetValue(BlockStateProperties.HorizontalFacing).ToPrimitive();
        var facingPos = pos.Offset(facing);
        var frontState = level.GetBlockState(facingPos);
        var frontBlocked = frontState is { } front && front.Owner is BlockBehaviour behaviour && behaviour.HasCollision;
        if (frontBlocked && releaseStatus != BeeReleaseStatus.Emergency) return false;
        var entityType = occupant.EntityData.Type.Value;
        var entity = entityType.Create(level);
        if (entity is null) return false;
        entity.Level = level;
        entity.Load(occupant.EntityData.CopyTagWithoutId());
        if (entity is Bee bee)
        {
            bee.SetNoGravity(true);
            bee.SetHivePos(pos);
            var age = bee.GetAge();
            if (!bee.IsAgeLocked())
            {
                if (age < 0) bee.SetAge(Math.Min(0, age + occupant.TicksInHive));
                else if (age > 0) bee.SetAge(Math.Max(0, age - occupant.TicksInHive));
            }
            bee.SetInLoveTime(Math.Max(0, bee.GetInLoveTime() - occupant.TicksInHive));
            if (savedFlowerPos is { } flower && !bee.HasSavedFlowerPos() && level.Random.NextFloat() < 0.9f)
                bee.SetSavedFlowerPos(flower);
            if (releaseStatus == BeeReleaseStatus.HoneyDelivered)
            {
                bee.DropOffNectar();
                var honeyLevel = state.GetValue(BeehiveBlock.HoneyLevelProperty);
                if (honeyLevel < BeehiveBlock.MaxHoneyLevels)
                {
                    var increase = level.Random.NextInt(100) == 0 ? 2 : 1;
                    if (honeyLevel + increase > BeehiveBlock.MaxHoneyLevels) increase--;
                    level.SetBlock(pos, state.SetValue(BeehiveBlock.HoneyLevelProperty, honeyLevel + increase), 3);
                }
            }
            spawned?.Add(bee);
            var width = (float)bee.Width;
            var height = (float)bee.Height;
            var delta = frontBlocked ? 0.0 : 0.55 + width / 2.0;
            var spawnX = pos.X + 0.5 + delta * (facing == NacreCraft.Primitives.Direction.East ? 1.0
                : facing == NacreCraft.Primitives.Direction.West ? -1.0 : 0.0);
            var spawnZ = pos.Z + 0.5 + delta * (facing == NacreCraft.Primitives.Direction.South ? 1.0
                : facing == NacreCraft.Primitives.Direction.North ? -1.0 : 0.0);
            bee.SetPos(new Vec3(spawnX, pos.Y + 0.5 - height / 2.0, spawnZ));
        }
        level.PlaySound(ExitSound, SoundSource.Blocks, pos, 1.0f, 1.0f);
        level.GameEvent(entity, GameEvent.BlockChange, pos);
        return level.AddEntity(entity);
    }

    public override void Tick()
    {
        if (Level is not ServerLevel level) return;
        var state = level.GetBlockState(Pos);
        if (state is not { } blockState) return;
        var changed = false;
        for (var i = _stored.Count - 1; i >= 0; i--)
        {
            var data = _stored[i];
            if (!data.Tick()) continue;
            var status = data.HasNectar() ? BeeReleaseStatus.HoneyDelivered : BeeReleaseStatus.BeeReleased;
            if (!ReleaseOccupant(level, Pos, blockState, data.ToOccupant(), null, status, _savedFlowerPos)) continue;
            _stored.RemoveAt(i);
            changed = true;
        }
        if (changed) SetChanged();
        if (_stored.Count > 0 && level.Random.NextDouble() < 0.005)
            level.PlaySound(WorkSound, SoundSource.Blocks, Pos, 1.0f, 1.0f);
    }

    private void SetChanged()
    {
        if (IsFireNearby() && Level is ServerLevel level && level.GetBlockState(Pos) is { } state)
            EmptyAllLivingFromHive(null, state, BeeReleaseStatus.Emergency);
        Level?.BlockEntityChanged(Pos);
    }

    public List<Occupant> GetBees() => _stored.Select(data => data.ToOccupant()).ToList();

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        tag.Store("bees", Occupant.ListCodec, GetBees());
        if (_savedFlowerPos is { } flower)
        {
            var posTag = new CompoundTag();
            posTag.PutInt("X", flower.X);
            posTag.PutInt("Y", flower.Y);
            posTag.PutInt("Z", flower.Z);
            tag.Put("flower_pos", posTag);
        }
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        _stored.Clear();
        if (tag.Read("bees", Occupant.ListCodec) is { IsPresent: true } bees)
            foreach (var occupant in bees.Get()) StoreBee(occupant);
        _savedFlowerPos = null;
        if (tag.GetCompound("flower_pos") is { } flowerTag)
            _savedFlowerPos = new BlockPos(flowerTag.GetIntValue("X"), flowerTag.GetIntValue("Y"),
                flowerTag.GetIntValue("Z"));
    }

    protected override void ApplyImplicitComponents(DataComponentGetter components)
    {
        base.ApplyImplicitComponents(components);
        _stored.Clear();
        if (components.Get<object>(DataComponents.BEES) is Bees bees)
            foreach (var occupant in bees.Occupants) StoreBee(occupant);
    }

    protected override void CollectImplicitComponents(DataComponentMapBuilder components)
    {
        base.CollectImplicitComponents(components);
        components.Set(DataComponents.BEES, (object)new Bees(GetBees()));
    }

    public override void OnRemoved()
    {
        if (Level is not ServerLevel level) return;
        var state = level.GetBlockState(Pos);
        if (state is not { } current || current.Owner is not BeehiveBlock)
            state = Blocks.GetState("beehive");
        if (state is { } releaseState)
            EmptyAllLivingFromHive(null, releaseState, BeeReleaseStatus.Emergency);
    }

    public enum BeeReleaseStatus
    {
        HoneyDelivered,
        BeeReleased,
        Emergency,
    }

    private sealed class BeeData(Occupant occupant)
    {
        private int _ticksInHive = occupant.TicksInHive;

        public bool Tick() => _ticksInHive++ > occupant.MinTicksInHive;

        public Occupant ToOccupant() => new(occupant.EntityData, _ticksInHive, occupant.MinTicksInHive);

        public bool HasNectar()
        {
            var tag = occupant.EntityData.CopyTagWithoutId();
            return tag.GetBooleanOr("HasNectar", false);
        }
    }
}
