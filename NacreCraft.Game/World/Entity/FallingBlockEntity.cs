using NacreCraft.Game.Server;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Entity;

//FallingBlockEntity falling sand/gravel style block, maps to vanilla net.minecraft.world.entity.item.FallingBlockEntity
//Falls under gravity, places its block back on landing, damages entities when configured, supports waterlogging and block entity data
public sealed class FallingBlockEntity : NacreCraft.Registry.Entity
{
    public const int DefaultTime = 0;
    public const float DefaultFallDamagePerDistance = 0f;
    public const int DefaultMaxFallDamage = 40;
    public const bool DefaultDropItem = true;
    public const bool DefaultCancelDrop = false;

    //Gravity falling block gravity 0.04, maps to vanilla getDefaultGravity
    public const double Gravity = 0.04;

    private readonly EntityType<object> _type;
    private BlockState _blockState;
    private bool _dropItem = DefaultDropItem;
    private bool _cancelDrop = DefaultCancelDrop;
    private bool _hurtEntities;
    private int _fallDamageMax = DefaultMaxFallDamage;
    private float _fallDamagePerDistance = DefaultFallDamagePerDistance;
    private CompoundTag? _blockData;

    public FallingBlockEntity(EntityType<object> type)
        : this(type, 0, 0, 0, Blocks.GetState("sand"))
    {
    }

    public FallingBlockEntity(EntityType<object> type, double x, double y, double z, BlockState blockState)
    {
        _type = type;
        _blockState = blockState;
        SetPos(x, y, z);
        StartPos = BlockPosition();
    }

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    //BlocksBuilding the falling block occupies its cell like a full block, maps to vanilla blocksBuilding
    public override bool BlocksBuilding => true;

    public override double DefaultGravity => Gravity;

    //BlockState the state placed back on landing, maps to vanilla blockState
    public BlockState BlockState
    {
        get => _blockState;
        set => _blockState = value;
    }

    //Time ticks spent falling, maps to vanilla time
    public int Time { get; set; } = DefaultTime;

    //DropItem whether the block drops as an item when it cannot be placed, maps to vanilla dropItem
    public bool DropItem
    {
        get => _dropItem;
        set => _dropItem = value;
    }

    //CancelDrop suppresses the drop when landing fails, maps to vanilla cancelDrop
    public bool CancelDrop
    {
        get => _cancelDrop;
        set => _cancelDrop = value;
    }

    //HurtEntities whether landing damages entities, maps to vanilla hurtEntities
    public bool HurtEntities
    {
        get => _hurtEntities;
        private set => _hurtEntities = value;
    }

    public int FallDamageMax
    {
        get => _fallDamageMax;
        private set => _fallDamageMax = value;
    }

    public float FallDamagePerDistance
    {
        get => _fallDamagePerDistance;
        private set => _fallDamagePerDistance = value;
    }

    //BlockData block entity data merged into the landed block entity, maps to vanilla blockData
    public CompoundTag? BlockData
    {
        get => _blockData;
        set => _blockData = value;
    }

    //ForceTickAfterTeleportToDuplicate if set the entity keeps ticking one extra tick after an end portal duplicate, maps to vanilla field
    public bool ForceTickAfterTeleportToDuplicate { get; set; }

    //StartPos the block position the fall started from, maps to vanilla startPos
    public BlockPos StartPos { get; set; }

    //Fall spawns a falling block at a position, clears the source cell preserving its fluid and registers the entity
    //Maps to vanilla FallingBlockEntity.fall
    public static FallingBlockEntity Fall(ServerLevel level, BlockPos pos, BlockState state)
    {
        var fallingState = state.HasProperty(BlockStateProperties.Waterlogged)
            ? state.SetValue(BlockStateProperties.Waterlogged, false)
            : state;
        var entity = new FallingBlockEntity(EntityTypes.FALLING_BLOCK,
            pos.X + 0.5, pos.Y, pos.Z + 0.5, fallingState)
        {
            StartPos = pos,
        };
        var sourceReplacement = state.FluidState.IsEmpty
            ? Blocks.AIR.DefaultBlockState
            : state.FluidState.CreateLegacyBlock();
        level.SetBlock(pos, sourceReplacement, 3);
        level.AddEntity(entity);
        return entity;
    }

    public void SetStartPos(BlockPos pos) => StartPos = pos;

    public BlockPos GetStartPos() => StartPos;

    public void SetHurtsEntities(float damagePerDistance, int damageMax)
    {
        HurtEntities = true;
        FallDamagePerDistance = damagePerDistance;
        FallDamageMax = damageMax;
    }

    public void DisableDrop() => CancelDrop = true;

    //Tick falls under gravity, lands and places the block back, maps to vanilla tick
    public override void Tick()
    {
        if (_blockState.IsAir)
        {
            Discard();
            return;
        }
        TickBase();
        Time++;
        var previousPos = Pos;
        Velocity = new Vec3(Velocity.X, Velocity.Y - DefaultGravity, Velocity.Z);
        Move(Velocity);
        if (IsRemoved) return;
        if (Level is not ServerLevel level)
        {
            Velocity = Velocity.Multiply(AirDrag);
            return;
        }
        var block = _blockState.Owner;
        if (IsAlive() || ForceTickAfterTeleportToDuplicate)
        {
            var pos = BlockPosition();
            var isConcrete = block is ConcretePowderBlock;
            var waterPos = isConcrete ? FindWaterBetween(level, previousPos, Pos) : null;
            var isStuckInWater = isConcrete && level.GetFluidState(pos).IsWater;
            var moveVec = Velocity.LengthSqr();
            if (isConcrete && moveVec > 1.0 && waterPos is { } stuckWaterPos)
            {
                pos = stuckWaterPos;
                isStuckInWater = true;
            }
            if (OnGround || isStuckInWater)
            {
                var currentState = level.GetBlockState(pos) ?? Blocks.AIR.DefaultBlockState;
                Velocity = new Vec3(Velocity.X * 0.7, Velocity.Y * -0.5, Velocity.Z * 0.7);
                if (currentState.Owner.Id.Path != "moving_piston")
                {
                    if (!CancelDrop)
                    {
                        var mayReplace = currentState.Owner is BlockBehaviour currentBehaviour
                            && currentBehaviour.CanBeReplaced;
                        var belowState = level.GetBlockState(pos.Offset(Direction.Down)) ?? Blocks.AIR.DefaultBlockState;
                        var wouldContinueFalling = FallingBlock.IsFree(belowState)
                            && (!isConcrete || !isStuckInWater);
                        var canSurvive = _blockState.Owner is not BlockBehaviour blockBehaviour
                            || blockBehaviour.CanSurvive(level, pos, _blockState);
                        var wouldSurvive = canSurvive && !wouldContinueFalling;
                        if (mayReplace && wouldSurvive)
                        {
                            if (_blockState.HasProperty(BlockStateProperties.Waterlogged)
                                && level.GetFluidState(pos).IsWater)
                                _blockState = _blockState.SetValue(BlockStateProperties.Waterlogged, true);
                            if (level.SetBlock(pos, _blockState, 3))
                            {
                                Discard();
                                if (block is Fallable fallable)
                                    fallable.OnLand(level, pos, _blockState, currentState, this);
                                ApplyBlockData(level, pos);
                            }
                            else if (ShouldDropItem(level))
                            {
                                Discard();
                                CallOnBrokenAfterFall(level, pos);
                                SpawnBlockItem(level, pos);
                            }
                        }
                        else
                        {
                            Discard();
                            if (ShouldDropItem(level))
                            {
                                CallOnBrokenAfterFall(level, pos);
                                SpawnBlockItem(level, pos);
                            }
                        }
                    }
                    else
                    {
                        Discard();
                        CallOnBrokenAfterFall(level, pos);
                    }
                }
            }
            else if ((Time > 100 && (pos.Y <= level.MinBuildHeight || pos.Y >= level.MaxBuildHeight))
                     || Time > 600)
            {
                if (ShouldDropItem(level)) SpawnBlockItem(level, pos);
                Discard();
            }
        }
        Velocity = Velocity.Multiply(AirDrag);
    }

    //FindWaterBetween scans cells along the movement path for water, used by concrete powder fast-fall solidification
    //Maps to vanilla FallingBlockEntity clip(SOURCE_ONLY) check
    private static BlockPos? FindWaterBetween(ServerLevel level, Vec3 from, Vec3 to)
    {
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        var dz = to.Z - from.Z;
        var steps = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Abs(dx), Math.Max(Math.Abs(dy), Math.Abs(dz))) / 0.25));
        for (var i = 1; i <= steps; i++)
        {
            var t = i / (double)steps;
            var pos = new BlockPos(Mth.Floor(from.X + dx * t), Mth.Floor(from.Y + dy * t), Mth.Floor(from.Z + dz * t));
            if (level.GetFluidState(pos).IsWater) return pos;
        }
        return null;
    }

    private static bool EntityDropsAllowed(ServerLevel level)
        => level.GameRules?.GetBool(NacreCraft.Game.World.Level.GameRules.EntityDrops) ?? true;

    private bool ShouldDropItem(ServerLevel level) => DropItem && EntityDropsAllowed(level);

    private void CallOnBrokenAfterFall(ServerLevel level, BlockPos pos)
    {
        if (_blockState.Owner is Fallable fallable) fallable.OnBrokenAfterFall(level, pos, this);
    }

    private void SpawnBlockItem(ServerLevel level, BlockPos pos)
    {
        var item = NacreCraft.Game.World.Items.Items.ItemForBlock(_blockState.Owner);
        if (item is null || ReferenceEquals(item, NacreCraft.Game.World.Items.Items.AIR)) return;
        BlockBehaviour.PopResource(level, pos,
            new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty));
    }

    private void ApplyBlockData(ServerLevel level, BlockPos pos)
    {
        if (_blockData is null) return;
        if (level.GetBlockEntity<BlockEntity>(pos) is not { } blockEntity) return;
        blockEntity.LoadCustomOnly(_blockData);
    }

    //CauseFallDamage hurts entities under the falling block according to the configured fall distance
    //Maps to vanilla FallingBlockEntity.causeFallDamage
    public override bool CauseFallDamage(double fallDistance, float damageModifier)
    {
        if (!HurtEntities) return false;
        var fallDistanceInt = Mth.Ceil(fallDistance - 1.0);
        if (fallDistanceInt < 0) return false;
        var source = _blockState.Owner is Fallable fallable
            ? fallable.GetFallDamageSource(this)
            : null;
        source ??= new DamageSources(BuiltInRegistries.DAMAGE_TYPE).FallingBlock(this);
        var damage = Math.Min(Mth.Floor(fallDistanceInt * _fallDamagePerDistance), _fallDamageMax);
        if (Level is ServerLevel level)
        {
            foreach (var target in level.GetEntitiesOfClass<LivingEntity>(BoundingBox,
                         entity => entity.IsAlive() && !entity.IsSpectator()
                                   && !(entity is Player { GameMode: var gameMode }
                                        && gameMode == NacreCraft.Game.World.Level.GameType.Creative.Id)))
                target.HurtServer(level, source, damage);
        }
        if (_blockState.Owner is AnvilBlock && damage > 0f
            && Random.Shared.NextSingle() < 0.05f + fallDistanceInt * 0.05f)
        {
            var damaged = AnvilBlock.Damage(_blockState);
            if (damaged is null) CancelDrop = true;
            else _blockState = damaged.Value;
        }
        return false;
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        tag.Store("BlockState", BlockStateCodec.Instance, NbtOps.Instance, _blockState);
        tag.PutInt("Time", Time);
        tag.PutBoolean("DropItem", _dropItem);
        tag.PutBoolean("HurtEntities", _hurtEntities);
        tag.PutFloat("FallHurtAmount", _fallDamagePerDistance);
        tag.PutInt("FallHurtMax", _fallDamageMax);
        if (_blockData is not null) tag.Put("TileEntityData", _blockData);
        tag.PutBoolean("CancelDrop", _cancelDrop);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        var storedState = tag.Read("BlockState", BlockStateCodec.Instance, NbtOps.Instance);
        _blockState = storedState.IsPresent ? storedState.Get() : Blocks.GetState("sand");
        Time = tag.GetIntOr("Time", 0);
        _hurtEntities = tag.GetBooleanOr("HurtEntities", _blockState.Owner is AnvilBlock);
        _fallDamagePerDistance = tag.GetFloat("FallHurtAmount")?.Value ?? 0f;
        _fallDamageMax = tag.GetIntOr("FallHurtMax", DefaultMaxFallDamage);
        _dropItem = tag.GetBooleanOr("DropItem", DefaultDropItem);
        _blockData = tag.GetCompound("TileEntityData");
        _cancelDrop = tag.GetBooleanOr("CancelDrop", DefaultCancelDrop);
    }
}
