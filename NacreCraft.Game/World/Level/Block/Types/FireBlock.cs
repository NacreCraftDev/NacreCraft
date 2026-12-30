using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Game.World.Level.Portal;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Logging;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.Environment;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Axis = NacreCraft.Registry.Enums.Axis;
using GameDimensionType = NacreCraft.Game.World.Level.LevelGen.Dimension.DimensionType;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//FireBlock fire, maps to vanilla net.minecraft.world.level.block.FireBlock
//A thin flame block that spreads to flammable neighbours, ages up to 15, burns out and extinguishes in rain
//The flammable table is ported in full from vanilla FireBlock.bootStrap; blocks are resolved by registry path when the table is first needed
public class FireBlock : BlockBehaviour
{
    public static readonly IntegerProperty AgeProperty = new("age", 0, 15);

    private static readonly Direction[] ShapeDirections =
    {
        Direction.North, Direction.East, Direction.South, Direction.West, Direction.Up,
    };

    private static readonly BooleanProperty[] ShapeProperties =
    {
        BlockStateProperties.FaceNorth, BlockStateProperties.FaceEast, BlockStateProperties.FaceSouth,
        BlockStateProperties.FaceWest, BlockStateProperties.FaceUp,
    };

    private static readonly VoxelShape BaseShape = NacreCraft.Registry.Block.Column(16.0, 0.0, 1.0);
    private static readonly VoxelShape[] ShapesByMask = BuildShapes();

    private static readonly string[] DyeColors =
    {
        "white", "orange", "magenta", "light_blue", "yellow", "lime", "pink", "gray",
        "light_gray", "cyan", "purple", "blue", "brown", "green", "red", "black",
    };

    //Complete vanilla FireBlock.bootStrap table: registry path, ignite odds, burn odds
    private static readonly (string Path, int Ignite, int Burn)[] FlammableTable =
    {
        ("oak_planks", 5, 20),
        ("spruce_planks", 5, 20),
        ("birch_planks", 5, 20),
        ("jungle_planks", 5, 20),
        ("acacia_planks", 5, 20),
        ("cherry_planks", 5, 20),
        ("dark_oak_planks", 5, 20),
        ("pale_oak_planks", 5, 20),
        ("mangrove_planks", 5, 20),
        ("bamboo_planks", 5, 20),
        ("bamboo_mosaic", 5, 20),
        ("oak_slab", 5, 20),
        ("spruce_slab", 5, 20),
        ("birch_slab", 5, 20),
        ("jungle_slab", 5, 20),
        ("acacia_slab", 5, 20),
        ("cherry_slab", 5, 20),
        ("dark_oak_slab", 5, 20),
        ("pale_oak_slab", 5, 20),
        ("mangrove_slab", 5, 20),
        ("bamboo_slab", 5, 20),
        ("bamboo_mosaic_slab", 5, 20),
        ("oak_fence_gate", 5, 20),
        ("spruce_fence_gate", 5, 20),
        ("birch_fence_gate", 5, 20),
        ("jungle_fence_gate", 5, 20),
        ("acacia_fence_gate", 5, 20),
        ("cherry_fence_gate", 5, 20),
        ("dark_oak_fence_gate", 5, 20),
        ("pale_oak_fence_gate", 5, 20),
        ("mangrove_fence_gate", 5, 20),
        ("bamboo_fence_gate", 5, 20),
        ("oak_fence", 5, 20),
        ("spruce_fence", 5, 20),
        ("birch_fence", 5, 20),
        ("jungle_fence", 5, 20),
        ("acacia_fence", 5, 20),
        ("cherry_fence", 5, 20),
        ("dark_oak_fence", 5, 20),
        ("pale_oak_fence", 5, 20),
        ("mangrove_fence", 5, 20),
        ("bamboo_fence", 5, 20),
        ("oak_stairs", 5, 20),
        ("birch_stairs", 5, 20),
        ("spruce_stairs", 5, 20),
        ("jungle_stairs", 5, 20),
        ("acacia_stairs", 5, 20),
        ("cherry_stairs", 5, 20),
        ("dark_oak_stairs", 5, 20),
        ("pale_oak_stairs", 5, 20),
        ("mangrove_stairs", 5, 20),
        ("bamboo_stairs", 5, 20),
        ("bamboo_mosaic_stairs", 5, 20),
        ("oak_log", 5, 5),
        ("spruce_log", 5, 5),
        ("birch_log", 5, 5),
        ("jungle_log", 5, 5),
        ("acacia_log", 5, 5),
        ("cherry_log", 5, 5),
        ("pale_oak_log", 5, 5),
        ("dark_oak_log", 5, 5),
        ("mangrove_log", 5, 5),
        ("bamboo_block", 5, 5),
        ("stripped_oak_log", 5, 5),
        ("stripped_spruce_log", 5, 5),
        ("stripped_birch_log", 5, 5),
        ("stripped_jungle_log", 5, 5),
        ("stripped_acacia_log", 5, 5),
        ("stripped_cherry_log", 5, 5),
        ("stripped_dark_oak_log", 5, 5),
        ("stripped_pale_oak_log", 5, 5),
        ("stripped_mangrove_log", 5, 5),
        ("stripped_bamboo_block", 5, 5),
        ("stripped_oak_wood", 5, 5),
        ("stripped_spruce_wood", 5, 5),
        ("stripped_birch_wood", 5, 5),
        ("stripped_jungle_wood", 5, 5),
        ("stripped_acacia_wood", 5, 5),
        ("stripped_cherry_wood", 5, 5),
        ("stripped_dark_oak_wood", 5, 5),
        ("stripped_pale_oak_wood", 5, 5),
        ("stripped_mangrove_wood", 5, 5),
        ("oak_wood", 5, 5),
        ("spruce_wood", 5, 5),
        ("birch_wood", 5, 5),
        ("jungle_wood", 5, 5),
        ("acacia_wood", 5, 5),
        ("cherry_wood", 5, 5),
        ("pale_oak_wood", 5, 5),
        ("dark_oak_wood", 5, 5),
        ("mangrove_wood", 5, 5),
        ("mangrove_roots", 5, 20),
        ("oak_leaves", 30, 60),
        ("spruce_leaves", 30, 60),
        ("birch_leaves", 30, 60),
        ("jungle_leaves", 30, 60),
        ("acacia_leaves", 30, 60),
        ("cherry_leaves", 30, 60),
        ("dark_oak_leaves", 30, 60),
        ("pale_oak_leaves", 30, 60),
        ("mangrove_leaves", 30, 60),
        ("bookshelf", 30, 20),
        ("tnt", 15, 100),
        ("short_grass", 60, 100),
        ("fern", 60, 100),
        ("dead_bush", 60, 100),
        ("short_dry_grass", 60, 100),
        ("tall_dry_grass", 60, 100),
        ("sunflower", 60, 100),
        ("lilac", 60, 100),
        ("rose_bush", 60, 100),
        ("peony", 60, 100),
        ("tall_grass", 60, 100),
        ("large_fern", 60, 100),
        ("dandelion", 60, 100),
        ("golden_dandelion", 60, 100),
        ("poppy", 60, 100),
        ("open_eyeblossom", 60, 100),
        ("closed_eyeblossom", 60, 100),
        ("blue_orchid", 60, 100),
        ("allium", 60, 100),
        ("azure_bluet", 60, 100),
        ("red_tulip", 60, 100),
        ("orange_tulip", 60, 100),
        ("white_tulip", 60, 100),
        ("pink_tulip", 60, 100),
        ("oxeye_daisy", 60, 100),
        ("cornflower", 60, 100),
        ("lily_of_the_valley", 60, 100),
        ("torchflower", 60, 100),
        ("pitcher_plant", 60, 100),
        ("wither_rose", 60, 100),
        ("pink_petals", 60, 100),
        ("wildflowers", 60, 100),
        ("leaf_litter", 60, 100),
        ("cactus_flower", 60, 100),
        ("vine", 15, 100),
        ("coal_block", 5, 5),
        ("hay_block", 60, 20),
        ("target", 15, 20),
        ("pale_moss_block", 5, 100),
        ("pale_moss_carpet", 5, 100),
        ("pale_hanging_moss", 5, 100),
        ("dried_kelp_block", 30, 60),
        ("bamboo", 60, 60),
        ("scaffolding", 60, 60),
        ("lectern", 30, 20),
        ("composter", 5, 20),
        ("sweet_berry_bush", 60, 100),
        ("beehive", 5, 20),
        ("bee_nest", 30, 20),
        ("azalea_leaves", 30, 60),
        ("flowering_azalea_leaves", 30, 60),
        ("cave_vines", 15, 60),
        ("cave_vines_plant", 15, 60),
        ("spore_blossom", 60, 100),
        ("azalea", 30, 60),
        ("flowering_azalea", 30, 60),
        ("big_dripleaf", 60, 100),
        ("big_dripleaf_stem", 60, 100),
        ("small_dripleaf", 60, 100),
        ("hanging_roots", 30, 60),
        ("glow_lichen", 15, 100),
        ("firefly_bush", 60, 100),
        ("bush", 60, 100),
        ("acacia_shelf", 30, 20),
        ("bamboo_shelf", 30, 20),
        ("birch_shelf", 30, 20),
        ("cherry_shelf", 30, 20),
        ("dark_oak_shelf", 30, 20),
        ("jungle_shelf", 30, 20),
        ("mangrove_shelf", 30, 20),
        ("oak_shelf", 30, 20),
        ("pale_oak_shelf", 30, 20),
        ("spruce_shelf", 30, 20),
    };

    private static readonly object BootstrapLock = new();
    private static Dictionary<RegBlock, int> _igniteOdds = new();
    private static Dictionary<RegBlock, int> _burnOdds = new();
    private static bool _bootstrapped;
    private static string _lastUnresolvedSignature = "";

    private readonly string _name;

    public FireBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["age"] = AgeProperty,
        ["east"] = BlockStateProperties.FaceEast,
        ["north"] = BlockStateProperties.FaceNorth,
        ["south"] = BlockStateProperties.FaceSouth,
        ["up"] = BlockStateProperties.FaceUp,
        ["west"] = BlockStateProperties.FaceWest,
    };

    public override bool HasCollision => false;

    //CreateDefaultState age 0 and no side connections, maps to vanilla registerDefaultState
    protected override BlockState CreateDefaultState()
    {
        var state = base.CreateDefaultState();
        if (state.HasProperty(AgeProperty)) state = state.SetValue(AgeProperty, 0);
        foreach (var property in ShapeProperties)
            if (state.HasProperty(property)) state = state.SetValue(property, false);
        return state;
    }

    //GetShape combines the flame plates attached to each burning neighbour, falling back to the base plate, maps to vanilla makeShapes
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
    {
        var mask = 0;
        for (var i = 0; i < ShapeProperties.Length; i++)
            if (state.GetValueOrElse(ShapeProperties[i], false)) mask |= 1 << i;
        return ShapesByMask[mask];
    }

    private static VoxelShape[] BuildShapes()
    {
        var rotated = Shapes.RotateAll(NacreCraft.Registry.Block.BoxZ(16.0, 0.0, 1.0));
        var table = new VoxelShape[1 << ShapeDirections.Length];
        for (var mask = 0; mask < table.Length; mask++)
        {
            var shape = Shapes.Empty();
            for (var i = 0; i < ShapeDirections.Length; i++)
                if ((mask & (1 << i)) != 0) shape = Shapes.Or(shape, rotated[ShapeDirections[i]]);
            table[mask] = shape.IsEmpty ? BaseShape : shape;
        }
        return table;
    }

    //GetStateForPlacement picks soul fire when the block below supports it, otherwise the fire state with neighbor connections, maps to vanilla getState
    public static BlockState GetState(ServerLevel level, BlockPos pos)
    {
        var below = pos.Offset(Direction.Down);
        var belowState = level.GetBlockState(below);
        if (belowState is { } state && SoulFireBlock.CanSurviveOnBlock(state))
            return Blocks.GetState("soul_fire");
        return Blocks.GetBlock("fire") is FireBlock fire ? fire.GetStateForPlacement(level, pos) : Blocks.GetState("fire");
    }

    //CanBePlacedAt whether fire can be lit at the position: the cell must be empty and the fire must survive there
    //Maps to vanilla BaseFireBlock.canBePlacedAt
    public static bool CanBePlacedAt(ServerLevel level, BlockPos pos)
    {
        var current = level.GetBlockState(pos);
        if (current is not { } state || !state.Owner.IsAir) return false;
        var fireState = GetState(level, pos);
        return fireState.Owner is BlockBehaviour behaviour && behaviour.CanSurvive(level, pos, fireState);
    }

    //GetStateForPlacement computes the fire state from the support below and burning neighbours, maps to vanilla FireBlock.getStateForPlacement
    public BlockState GetStateForPlacement(ServerLevel level, BlockPos pos)
    {
        var below = pos.Offset(Direction.Down);
        var belowState = level.GetBlockState(below);
        var supported = belowState is { } belowValue
            && (CanBurn(belowValue)
                || belowValue.Owner is BlockBehaviour behaviour && behaviour.IsFaceSturdy(level, below, belowValue, Direction.Up));
        if (supported) return DefaultBlockState;
        var result = DefaultBlockState;
        foreach (var direction in Direction.Values)
        {
            if (DirectionProperty(direction) is not { } property) continue;
            if (!result.HasProperty(property)) continue;
            var neighbour = level.GetBlockState(pos.Offset(direction));
            result = result.SetValue(property, neighbour is { } neighbourState && CanBurn(neighbourState));
        }
        return result;
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetStateForPlacement(level, pos);

    public static BooleanProperty? DirectionProperty(Direction direction) => direction.Id3D switch
    {
        Direction.NorthId => BlockStateProperties.FaceNorth,
        Direction.EastId => BlockStateProperties.FaceEast,
        Direction.SouthId => BlockStateProperties.FaceSouth,
        Direction.WestId => BlockStateProperties.FaceWest,
        Direction.UpId => BlockStateProperties.FaceUp,
        _ => null,
    };

    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var below = pos.Offset(Direction.Down);
        var belowState = level.GetBlockState(below);
        var sturdy = belowState is { } belowValue && belowValue.Owner is BlockBehaviour behaviour
            && behaviour.IsFaceSturdy(level, below, belowValue, Direction.Up);
        return sturdy || IsValidFireLocation(level, pos);
    }

    //UpdateShape re-computes the age-tagged state while surviving, otherwise extinguishes, maps to vanilla FireBlock.updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (CanSurvive(level, pos, state))
            return GetStateWithAge(level, pos, state.GetValueOrElse(AgeProperty, 0));
        return Blocks.AIR.DefaultBlockState;
    }

    //OnPlace checks for a portal frame to fill, extinguishes when unsupported and schedules the first tick, maps to vanilla FireBlock.onPlace
    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
    {
        OnPlaceCommon(level, pos, state, oldState);
        level.ScheduleTick(pos, state.Owner, 30 + level.Random.NextInt(10));
    }

    //OnPlaceCommon shared by fire and soul fire, maps to vanilla BaseFireBlock.onPlace
    public static void OnPlaceCommon(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState)
    {
        if (ReferenceEquals(oldState.Owner, state.Owner)) return;
        if (InPortalDimension(level) && PortalShape.FindEmptyPortalShape(level, pos, Axis.x) is { } shape)
        {
            shape.CreatePortalBlocks(level);
            return;
        }
        if (state.Owner is BlockBehaviour behaviour && !behaviour.CanSurvive(level, pos, state))
            RemoveBlock(level, pos, false);
    }

    //InPortalDimension only overworld and nether form portals on ignition, maps to vanilla BaseFireBlock.inPortalDimension
    public static bool InPortalDimension(ServerLevel level)
        => level.Dimension == Identifier.WithDefaultNamespace("overworld")
           || level.Dimension == Identifier.WithDefaultNamespace("the_nether");

    //PlayerWillDestroy plays the fire extinguish sound event, maps to vanilla BaseFireBlock.playerWillDestroy
    public override void PlayerWillDestroy(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state)
        => PlayerWillDestroyCommon(level, pos);

    public static void PlayerWillDestroyCommon(ServerLevel level, BlockPos pos)
        => level.LevelEvent(1009, pos, 0);

    //OnEntityInside clears freeze, ignites the entity and applies fire damage, maps to vanilla BaseFireBlock.entityInside
    public override void OnEntityInside(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Entity? entity)
        => ApplyFireInside(level, entity, 1.0f);

    //ApplyFireInside shared fire entity callback with the block's fire damage value
    public static void ApplyFireInside(ServerLevel level, NacreCraft.Registry.Entity? entity, float fireDamage)
    {
        if (entity is null) return;
        entity.ClearFreeze();
        FireIgnite(entity);
        if (entity is NacreCraft.Game.World.Entity.LivingEntity living && !living.IsRemoved && !living.IsDeadOrDying)
            living.HurtServer(level, living.DamageSources().InFire(), fireDamage);
    }

    //FireIgnite sets the entity burning for eight seconds, maps to vanilla BaseFireBlock.fireIgnite
    public static void FireIgnite(NacreCraft.Registry.Entity entity)
    {
        if (entity is NacreCraft.Game.World.Entity.LivingEntity living)
            living.IgniteForSeconds(8.0f);
        else
            entity.IsOnFire = true;
    }

    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        EnsureBootstrapped();
        level.ScheduleTick(pos, state.Owner, 30 + level.Random.NextInt(10));
        if (!CanSpreadFireAround(level, pos)) return;
        if (!CanSurvive(level, pos, state)) RemoveBlock(level, pos, false);

        var belowState = level.GetBlockState(pos.Offset(Direction.Down)) ?? Blocks.AIR.DefaultBlockState;
        var infiniburn = IsInfiniburn(level, belowState);
        var age = state.GetValueOrElse(AgeProperty, 0);

        if (!infiniburn && level.IsRaining && IsNearRain(level, pos)
            && random.NextFloat() < 0.2f + age * 0.03f)
        {
            RemoveBlock(level, pos, false);
            return;
        }

        var newAge = Math.Min(15, age + random.NextInt(3) / 2);
        if (age != newAge)
        {
            if (state.HasProperty(AgeProperty)) state = state.SetValue(AgeProperty, newAge);
            level.SetBlock(pos, state, BlockUpdateFlags.None);
        }

        if (!infiniburn)
        {
            if (!IsValidFireLocation(level, pos))
            {
                var below = pos.Offset(Direction.Down);
                var belowNow = level.GetBlockState(below);
                var sturdy = belowNow is { } belowValue && belowValue.Owner is BlockBehaviour belowBehaviour
                    && belowBehaviour.IsFaceSturdy(level, below, belowValue, Direction.Up);
                if (!sturdy || age > 3) RemoveBlock(level, pos, false);
                return;
            }
            if (age == 15 && random.NextInt(4) == 0
                && !CanBurn(level.GetBlockState(pos.Offset(Direction.Down)) ?? Blocks.AIR.DefaultBlockState))
            {
                RemoveBlock(level, pos, false);
                return;
            }
        }

        var increasedBurnout = level.GetEnvironmentAttributes()
            .GetValue(EnvironmentAttributes.IncreasedFireBurnout, pos);
        var extra = increasedBurnout ? -50 : 0;
        CheckBurnOut(level, pos.Offset(Direction.East), 300 + extra, random, age);
        CheckBurnOut(level, pos.Offset(Direction.West), 300 + extra, random, age);
        CheckBurnOut(level, pos.Offset(Direction.Down), 250 + extra, random, age);
        CheckBurnOut(level, pos.Offset(Direction.Up), 250 + extra, random, age);
        CheckBurnOut(level, pos.Offset(Direction.North), 300 + extra, random, age);
        CheckBurnOut(level, pos.Offset(Direction.South), 300 + extra, random, age);

        var difficultyId = (Difficulty.ByName(level.DifficultyName) ?? Difficulty.Normal).Id;
        for (var xx = -1; xx <= 1; xx++)
        for (var zz = -1; zz <= 1; zz++)
        for (var yy = -1; yy <= 4; yy++)
        {
            if (xx == 0 && yy == 0 && zz == 0) continue;
            var rate = 100;
            if (yy > 1) rate += (yy - 1) * 100;
            var testPos = pos.Offset(xx, yy, zz);
            var igniteOdds = GetIgniteOdds(level, testPos);
            if (igniteOdds <= 0) continue;
            var odds = (igniteOdds + 40 + difficultyId * 7) / (age + 30);
            if (increasedBurnout) odds /= 2;
            if (odds <= 0 || random.NextInt(rate) > odds) continue;
            if (level.IsRaining && IsNearRain(level, testPos)) continue;
            var spreadAge = Math.Min(15, age + random.NextInt(5) / 4);
            level.SetBlock(testPos, GetStateWithAge(level, testPos, spreadAge), 3);
        }
    }

    //CanSpreadFireAround checks the fire_spread_radius_around_player game rule
    //The player list is not reachable from the level in NC, so positive radii are treated as always close enough
    public static bool CanSpreadFireAround(ServerLevel level, BlockPos pos)
    {
        var radius = level.GameRules?.GetInt(GameRules.FireSpreadRadiusAroundPlayer) ?? 128;
        if (radius == -1) return true;
        return true;
    }

    public static void RemoveBlock(ServerLevel level, BlockPos pos, bool movedByPiston)
    {
        var fluidState = level.GetFluidState(pos);
        var replacement = !fluidState.IsEmpty ? fluidState.CreateLegacyBlock() : Blocks.AIR.DefaultBlockState;
        level.SetBlock(pos, replacement,
            3 | (movedByPiston ? BlockUpdateFlags.MoveByPiston : 0));
    }

    public bool IsNearRain(ServerLevel level, BlockPos testPos)
        => IsRainingAt(level, testPos)
           || IsRainingAt(level, testPos.Offset(Direction.West))
           || IsRainingAt(level, testPos.Offset(Direction.East))
           || IsRainingAt(level, testPos.Offset(Direction.North))
           || IsRainingAt(level, testPos.Offset(Direction.South));

    //IsRainingAt whether rain falls at the position, maps to vanilla Level.isRainingAt / precipitationAt
    private static bool IsRainingAt(ServerLevel level, BlockPos pos)
    {
        if (!level.IsRaining) return false;
        if (!level.CanSeeSky(pos)) return false;
        if (level.GetHeight(Heightmap.Types.MotionBlocking, pos.X, pos.Z) > pos.Y) return false;
        var biome = level.GetBiome(pos)?.Value;
        if (biome is null || !biome.Climate.HasPrecipitation) return false;
        return BiomeTemperature.WarmEnoughToRain(biome, pos.X, pos.Y, pos.Z, 63);
    }

    private static bool IsInfiniburn(ServerLevel level, BlockState state)
    {
        if (BuiltInRegistries.DIMENSION_TYPE.GetValue(level.Dimension) is not GameDimensionType dimensionType
            || dimensionType.Infiniburn is not { } infiniburn)
            return false;
        var tag = TagKey<RegBlock>.Create(Registries.BLOCK, infiniburn);
        return state.Is(tag);
    }

    //GetBurnOdds the burn chance of a state, waterlogged blocks never burn, maps to vanilla getBurnOdds (state)
    public int GetBurnOdds(BlockState state)
    {
        EnsureBootstrapped();
        if (state.HasProperty(BlockStateProperties.Waterlogged)
            && state.GetValue(BlockStateProperties.Waterlogged))
            return 0;
        return _burnOdds.TryGetValue(state.Owner, out var odds) ? odds : 0;
    }

    //GetIgniteOdds the ignite chance of a state, waterlogged blocks never ignite, maps to vanilla getIgniteOdds (state)
    public int GetIgniteOdds(BlockState state)
    {
        EnsureBootstrapped();
        if (state.HasProperty(BlockStateProperties.Waterlogged)
            && state.GetValue(BlockStateProperties.Waterlogged))
            return 0;
        return _igniteOdds.TryGetValue(state.Owner, out var odds) ? odds : 0;
    }

    //CheckBurnOut consumes a neighbouring flammable block or ages it into fire, priming TNT, maps to vanilla checkBurnOut
    private void CheckBurnOut(ServerLevel level, BlockPos pos, int chance, RandomSource random, int age)
    {
        var currentState = level.GetBlockState(pos) ?? Blocks.AIR.DefaultBlockState;
        var odds = GetBurnOdds(currentState);
        if (random.NextInt(chance) >= odds) return;
        var oldState = level.GetBlockState(pos) ?? Blocks.AIR.DefaultBlockState;
        if (random.NextInt(age + 10) < 5 && !IsRainingAt(level, pos))
        {
            var newAge = Math.Min(age + random.NextInt(5) / 4, 15);
            level.SetBlock(pos, GetStateWithAge(level, pos, newAge), 3);
        }
        else
        {
            RemoveBlock(level, pos, false);
        }
        if (oldState.Owner is Blocks.TntBlock) Blocks.TntBlock.Prime(level, pos, null);
    }

    //GetStateWithAge places fire with the given age when the placement yields normal fire, maps to vanilla getStateWithAge
    private BlockState GetStateWithAge(ServerLevel level, BlockPos pos, int age)
    {
        var stateForPlacement = GetState(level, pos);
        if (stateForPlacement.Owner is FireBlock && stateForPlacement.HasProperty(AgeProperty))
            return stateForPlacement.SetValue(AgeProperty, age);
        return stateForPlacement;
    }

    //IsValidFireLocation whether at least one neighbour is flammable, maps to vanilla isValidFireLocation
    private bool IsValidFireLocation(IBlockReader level, BlockPos pos)
    {
        foreach (var direction in Direction.Values)
        {
            var neighbour = level.GetBlockState(pos.Offset(direction));
            if (neighbour is { } neighbourState && CanBurn(neighbourState)) return true;
        }
        return false;
    }

    //GetIgniteOdds at an empty position takes the max ignite odds of its six neighbours, maps to vanilla getIgniteOdds (LevelReader, BlockPos)
    private int GetIgniteOdds(ServerLevel level, BlockPos pos)
    {
        var state = level.GetBlockState(pos);
        if (state is not { } value || !IsEmptyBlock(value)) return 0;
        var odds = 0;
        foreach (var direction in Direction.Values)
        {
            var neighbour = level.GetBlockState(pos.Offset(direction));
            if (neighbour is { } neighbourState)
                odds = Math.Max(GetIgniteOdds(neighbourState), odds);
        }
        return odds;
    }

    private static bool IsEmptyBlock(BlockState state)
        => state.IsAir || state.Owner.Id.Path is "cave_air" or "void_air";

    public bool CanBurn(BlockState state) => GetIgniteOdds(state) > 0;

    //BootStrap resolves the complete vanilla flammable table against registered blocks
    //Called lazily when the odds are first queried; unresolved blocks are reported and retried next call
    public static void BootStrap()
    {
        lock (BootstrapLock)
        {
            var ignite = new Dictionary<RegBlock, int>();
            var burn = new Dictionary<RegBlock, int>();
            var unresolved = new List<string>();
            void SetFlammable(string path, int igniteOdds, int burnOdds)
            {
                var block = Blocks.GetBlock(path);
                if (block is null || block.IsAir)
                {
                    unresolved.Add(path);
                    return;
                }
                ignite[block] = igniteOdds;
                burn[block] = burnOdds;
            }

            foreach (var (path, igniteOdds, burnOdds) in FlammableTable)
                SetFlammable(path, igniteOdds, burnOdds);
            foreach (var color in DyeColors)
            {
                SetFlammable($"{color}_wool", 30, 60);
                SetFlammable($"{color}_carpet", 60, 20);
            }

            _igniteOdds = ignite;
            _burnOdds = burn;
            _bootstrapped = unresolved.Count == 0;
            var signature = string.Join(",", unresolved);
            if (unresolved.Count > 0)
            {
                if (signature != _lastUnresolvedSignature)
                    Log.Warning($"FireBlock bootStrap unresolved flammable blocks ({unresolved.Count}): {signature}");
                _lastUnresolvedSignature = signature;
            }
            else
            {
                _lastUnresolvedSignature = "";
            }
        }
    }

    public static void Bootstrap() => BootStrap();

    private static void EnsureBootstrapped()
    {
        if (_bootstrapped) return;
        BootStrap();
    }
}
