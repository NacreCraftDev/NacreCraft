using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Particle;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//AbstractCandleBlock common behavior of candles and candle cakes, maps to vanilla net.minecraft.world.level.block.AbstractCandleBlock
//Carries the lit state, lighting on burning projectiles, extinguishing, particles, light emission and waterlogging for candles
public class AbstractCandleBlock : BlockBehaviour, SimpleWaterloggedBlock
{
    //LightPerCandle light emission per candle, maps to vanilla LIGHT_PER_CANDLE
    public const int LightPerCandle = 3;

    //Lit whether the candle is burning, maps to vanilla LIT
    public static readonly BooleanProperty Lit = BlockStateProperties.Lit;
    public static readonly BooleanProperty LitProperty = Lit;

    //CandlesProperty number of candles in a candle block, maps to vanilla CANDLES
    public static readonly IntegerProperty CandlesProperty = BlockStateProperties.Candles;

    //WaterloggedProperty whether a candle block carries a water source, maps to vanilla WATERLOGGED
    public static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;

    //CandlesTag/CandleCakesTag tags identifying candle blocks, maps to vanilla BlockTags.CANDLES / CANDLE_CAKES
    private static readonly TagKey<RegBlock> CandlesTag =
        TagKey<RegBlock>.Create(Registries.BLOCK, Identifier.WithDefaultNamespace("candles"));
    private static readonly TagKey<RegBlock> CandleCakesTag =
        TagKey<RegBlock>.Create(Registries.BLOCK, Identifier.WithDefaultNamespace("candle_cakes"));

    //Vanilla sound ids, maps to SoundEvents.CANDLE_AMBIENT and SoundEvents.CANDLE_EXTINGUISH
    private static readonly SoundEvent CandleAmbientSound = new(Identifier.WithDefaultNamespace("block.candle.ambient"));
    private static readonly SoundEvent CandleExtinguishSound =
        new(Identifier.WithDefaultNamespace("block.candle.extinguish"));

    //CandleShapes shapes for one to four candles, maps to vanilla CandleBlock.SHAPES
    private static readonly VoxelShape[] CandleShapes =
    {
        RegBlock.Column(2.0, 0.0, 6.0),
        RegBlock.Box(5.0, 0.0, 6.0, 11.0, 6.0, 9.0),
        RegBlock.Box(5.0, 0.0, 6.0, 10.0, 6.0, 11.0),
        RegBlock.Box(5.0, 0.0, 5.0, 11.0, 6.0, 10.0),
    };

    //CandleCakeShape candle cake shape, maps to vanilla CandleCakeBlock.SHAPE
    private static readonly VoxelShape CandleCakeShape = Shapes.Or(
        RegBlock.Column(2.0, 8.0, 14.0),
        RegBlock.Column(14.0, 0.0, 8.0));

    //Particle offsets for one to four candles, maps to vanilla CandleBlock.PARTICLE_OFFSETS
    private static readonly Dictionary<int, Vec3[]> CandleParticleOffsets = new()
    {
        [1] = new[] { new Vec3(8.0, 8.0, 8.0).Multiply(0.0625) },
        [2] = new[]
        {
            new Vec3(6.0, 7.0, 8.0).Multiply(0.0625),
            new Vec3(10.0, 8.0, 7.0).Multiply(0.0625),
        },
        [3] = new[]
        {
            new Vec3(8.0, 5.0, 10.0).Multiply(0.0625),
            new Vec3(6.0, 7.0, 8.0).Multiply(0.0625),
            new Vec3(9.0, 8.0, 7.0).Multiply(0.0625),
        },
        [4] = new[]
        {
            new Vec3(7.0, 5.0, 9.0).Multiply(0.0625),
            new Vec3(10.0, 7.0, 9.0).Multiply(0.0625),
            new Vec3(6.0, 7.0, 6.0).Multiply(0.0625),
            new Vec3(9.0, 8.0, 6.0).Multiply(0.0625),
        },
    };

    //CandleCake particle offset, maps to vanilla CandleCakeBlock.PARTICLE_OFFSETS
    private static readonly Vec3[] CandleCakeParticleOffsets =
    {
        new Vec3(8.0, 16.0, 8.0).Multiply(0.0625),
    };

    private readonly string _name;

    public AbstractCandleBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //IsCandleCakeName whether the registry name is a candle cake variant; candle cakes carry only the lit property
    private bool IsCandleCakeName
        => _name == "candle_cake" || _name.EndsWith("_candle_cake", StringComparison.Ordinal);

    //Properties states follow candles|lit|waterlogged for candles and lit for candle cakes, matching blocks.txt
    public override IDictionary<string, PropertyBase> Properties => IsCandleCakeName
        ? new Dictionary<string, PropertyBase>
        {
            ["lit"] = Lit,
        }
        : new Dictionary<string, PropertyBase>
        {
            ["candles"] = CandlesProperty,
            ["lit"] = Lit,
            ["waterlogged"] = WaterloggedProperty,
        };

    //Default state is unlit, one candle and dry, maps to vanilla constructors
    protected override BlockState CreateDefaultState()
    {
        var state = base.CreateDefaultState().SetValue(Lit, false);
        if (state.HasProperty(CandlesProperty)) state = state.SetValue(CandlesProperty, 1);
        if (state.HasProperty(WaterloggedProperty)) state = state.SetValue(WaterloggedProperty, false);
        return state;
    }

    //CanOcclude candles do not occlude light, candle cakes are solid, maps to vanilla candleProperties noOcclusion
    public override bool CanOcclude => !IsCandleCakeName;

    //DestroySpeed candle hardness 0.1, candle cake hardness 0.5, maps to vanilla strength
    public override float DestroySpeed => IsCandleCakeName ? 0.5f : 0.1f;

    //PushReaction pistons destroy candles and candle cakes, maps to vanilla pushReaction(DESTROY)
    public override NacreCraft.Registry.Enums.PushReaction PushReaction
        => NacreCraft.Registry.Enums.PushReaction.destroy;

    //GetLightEmission one to four candles emit three light levels each while lit, candle cakes emit three, maps to vanilla LIGHT_EMISSION
    public override int GetLightEmission(BlockState state)
    {
        if (!state.HasProperty(Lit) || !state.GetValue(Lit)) return 0;
        return state.HasProperty(CandlesProperty) ? state.GetValue(CandlesProperty) * LightPerCandle : LightPerCandle;
    }

    //GetShape candle shape follows the count, candle cake has its fixed cake shape, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
    {
        if (state.HasProperty(CandlesProperty))
        {
            var count = state.GetValue(CandlesProperty);
            return CandleShapes[Math.Clamp(count - 1, 0, CandleShapes.Length - 1)];
        }
        if (IsCandleCakeName) return CandleCakeShape;
        return base.GetShape(state, level, pos, context);
    }

    //CanSurvive candle needs a sturdy center face below, candle cake needs a solid block below, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var belowPos = pos.Offset(Direction.Down);
        var belowState = level.GetBlockState(belowPos);
        if (belowState is not { } below || below.Owner is not BlockBehaviour behaviour) return false;
        if (IsCandleCakeName)
            return behaviour.IsFaceSturdy(level, belowPos, below, Direction.Up);
        return behaviour.IsFaceSturdy(EmptyBlockGetter.Instance, belowPos, below, Direction.Up, SupportType.Center);
    }

    //UpdateShape reschedules the water tick, drops candle cakes when their support below is gone, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.HasProperty(WaterloggedProperty) && state.GetValue(WaterloggedProperty))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        if (IsCandleCakeName && directionToNeighbour == Direction.Down && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetFluidState waterlogged candles carry a water source, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state)
        => state.HasProperty(WaterloggedProperty) && state.GetValue(WaterloggedProperty)
            ? Fluids.Water.GetSourceState(false)
            : base.GetFluidState(state);

    //CanPlaceLiquid candles accept water when they carry the waterlogged property, maps to vanilla LiquidBlockContainer
    public bool CanPlaceLiquid(LivingEntity? user, ServerLevel level, BlockPos pos, BlockState state, Fluid type)
        => state.HasProperty(WaterloggedProperty) && ReferenceEquals(type, Fluids.Water);

    //PlaceLiquid waterlogs the candle and extinguishes it if lit, maps to vanilla CandleBlock.placeLiquid
    public bool PlaceLiquid(ServerLevel level, BlockPos pos, BlockState state, FluidState fluidState)
    {
        if (!state.HasProperty(WaterloggedProperty) || state.GetValue(WaterloggedProperty)
            || !fluidState.Is(Fluids.Water))
            return false;
        var newState = state.SetValue(WaterloggedProperty, true);
        if (state.HasProperty(Lit) && state.GetValue(Lit))
            Extinguish(null, newState, level, pos);
        else
            level.SetBlock(pos, newState, 3);
        var delay = fluidState.Type is FlowingFluid flowing ? flowing.GetTickDelay(level) : 5;
        level.ScheduleTick(pos, fluidState.Type, delay);
        return true;
    }

    //PickupBlock empties a waterlogged candle into a bucket, maps to vanilla SimpleWaterloggedBlock default method
    public ItemStack PickupBlock(LivingEntity? user, ServerLevel level, BlockPos pos, BlockState state)
    {
        if (!state.HasProperty(WaterloggedProperty) || !state.GetValue(WaterloggedProperty)) return ItemStack.Empty;
        var newState = state.SetValue(WaterloggedProperty, false);
        level.SetBlock(pos, newState, 3);
        if (newState.Owner is BlockBehaviour behaviour && !behaviour.CanSurvive(level, pos, newState))
            level.BlockUpdateSink?.DestroyBlock(pos, true, BlockUpdateFlags.UpdateLimitDefault);
        var bucket = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("water_bucket"));
        return bucket is null
            ? ItemStack.Empty
            : new ItemStack(bucket.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
    }

    //GetParticleOffsets particle positions relative to the block cell, overridden by concrete candle classes
    protected virtual IEnumerable<Vec3> GetParticleOffsets(BlockState state)
    {
        if (state.HasProperty(CandlesProperty)
            && CandleParticleOffsets.TryGetValue(state.GetValue(CandlesProperty), out var offsets))
            return offsets;
        if (IsCandleCakeName) return CandleCakeParticleOffsets;
        return Array.Empty<Vec3>();
    }

    //IsLit whether the state is a burning candle or candle cake, maps to vanilla isLit
    public static bool IsLit(BlockState state)
    {
        if (!state.HasProperty(Lit) || !state.GetValue(Lit)) return false;
        var path = state.Owner.Id.Path;
        return state.Is(CandlesTag) || state.Is(CandleCakesTag)
            || path == "candle" || path.EndsWith("_candle", StringComparison.Ordinal)
            || path == "candle_cake" || path.EndsWith("_candle_cake", StringComparison.Ordinal);
    }

    //CanBeLit whether the candle is currently unlit and dry, maps to vanilla CandleBlock.canBeLit / canLight
    protected virtual bool CanBeLit(BlockState state)
        => state.HasProperty(Lit) && !state.GetValue(Lit)
           && (!state.HasProperty(WaterloggedProperty) || !state.GetValue(WaterloggedProperty));

    //OnProjectileHit lights the candle when hit by a burning projectile, maps to vanilla onProjectileHit
    public override void OnProjectileHit(ServerLevel level, BlockState state, BlockHitResult hit, Projectile projectile)
    {
        if (projectile.IsOnFire && CanBeLit(state))
            SetLit(level, state, hit.BlockPos, true);
    }

    //AnimateTick emits smoke and flame particles from each lit candle, maps to vanilla animateTick
    public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!state.HasProperty(Lit) || !state.GetValue(Lit)) return;
        foreach (var particlePos in GetParticleOffsets(state))
            AddParticlesAndSound(level,
                new Vec3(pos.X + particlePos.X, pos.Y + particlePos.Y, pos.Z + particlePos.Z), random);
    }

    //AddParticlesAndSound emits smoke and flame particles and occasionally the ambient crackle, maps to vanilla addParticlesAndSound
    private static void AddParticlesAndSound(ServerLevel level, Vec3 pos, RandomSource random)
    {
        var chance = random.NextFloat();
        if (chance < 0.3f)
        {
            if (ParticleTypes.Smoke is { } smoke)
                level.SendParticles(smoke.Options, pos, 1);
            if (chance < 0.17f)
            {
                var soundPos = new BlockPos((int)Math.Floor(pos.X), (int)Math.Floor(pos.Y),
                    (int)Math.Floor(pos.Z));
                var volume = 1.0f + random.NextFloat();
                var pitch = random.NextFloat() * 0.7f + 0.3f;
                level.PlaySound(CandleAmbientSound, SoundSource.Blocks, soundPos, volume, pitch);
            }
        }
        if (ParticleTypes.Find(Identifier.WithDefaultNamespace("small_flame")) is SimpleParticleType smallFlame)
            level.SendParticles(smallFlame.Options, pos, 1);
    }

    //Extinguish puts out a candle, emits smoke particles, plays the extinguishing sound and posts a game event, maps to vanilla extinguish
    public static void Extinguish(Player? player, BlockState state, ServerLevel level, BlockPos pos)
    {
        SetLit(level, state, pos, false);
        if (state.Owner is AbstractCandleBlock candleBlock && ParticleTypes.Smoke is { } smoke)
        {
            foreach (var particlePos in candleBlock.GetParticleOffsets(state))
            {
                level.SendParticles(smoke.Options,
                    new Vec3(pos.X + particlePos.X, pos.Y + particlePos.Y, pos.Z + particlePos.Z),
                    new Vec3(0.0, 0.1, 0.0), 1.0f, 1);
            }
        }
        level.PlaySound(CandleExtinguishSound, SoundSource.Blocks, pos, 1.0f, 1.0f);
        level.GameEvent(player, GameEvent.BlockChange, pos);
    }

    //SetLit writes the lit state with client sync flags 11, maps to vanilla setLit
    private static void SetLit(ServerLevel level, BlockState state, BlockPos pos, bool lit)
    {
        if (!state.HasProperty(Lit)) return;
        level.SetBlock(pos, state.SetValue(Lit, lit), 11);
    }

    //OnExplosionHit extinguishes a lit candle when the blast can trigger blocks, maps to vanilla onExplosionHit
    public override void OnExplosionHit(BlockState state, ServerLevel level, BlockPos pos, Explosion explosion,
        Action<ItemStack, BlockPos> onHit)
    {
        if (explosion.CanTriggerBlocks && state.HasProperty(Lit) && state.GetValue(Lit))
            Extinguish(null, state, level, pos);
        base.OnExplosionHit(state, level, pos, explosion, onHit);
    }
}
