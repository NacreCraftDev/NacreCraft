using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items.Enchanting;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Particle;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.Enums;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using GameStats = NacreCraft.Game.Stats.Stats;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//V-8 decoration and functional blocks ported one by one from vanilla with their shapes; interactions and block entity behavior are left to a later batch
//Properties always come from the injected embedded block table, they are not repeated here
public static partial class Blocks
{
    public static readonly CactusBlock CACTUS = new("cactus");
    public static readonly CactusFlowerBlock CACTUS_FLOWER = new("cactus_flower");
    public static readonly FarmlandBlock FARMLAND = new("farmland");
    public static readonly DirtPathBlock DIRT_PATH = new("dirt_path");
    public static readonly EnchantingTableBlock ENCHANTING_TABLE = new("enchanting_table");
    public static readonly BrewingStandBlock BREWING_STAND = new("brewing_stand");
    public static readonly EndPortalBlock END_PORTAL = new("end_portal");
    public static readonly EndPortalFrameBlock END_PORTAL_FRAME = new("end_portal_frame");
    public static readonly DragonEggBlock DRAGON_EGG = new("dragon_egg");
    public static readonly EnderChestBlock ENDER_CHEST = new("ender_chest");
    public static readonly DaylightDetectorBlock DAYLIGHT_DETECTOR = new("daylight_detector");
    public static readonly StructureVoidBlock STRUCTURE_VOID = new("structure_void");
    public static readonly SnifferEggBlock SNIFFER_EGG = new("sniffer_egg");
    public static readonly DriedGhastBlock DRIED_GHAST = new("dried_ghast");
    public static readonly ConduitBlock CONDUIT = new("conduit");
    public static readonly StonecutterBlock STONECUTTER = new("stonecutter");
    public static readonly DecoratedPotBlock DECORATED_POT = new("decorated_pot");
    public static readonly HeavyCoreBlock HEAVY_CORE = new("heavy_core");
    public static readonly HoneyBlock HONEY_BLOCK = new("honey_block");
    public static readonly FrogspawnBlock FROGSPAWN = new("frogspawn");
    public static readonly TorchBlock TORCH = new("torch");
    public static readonly TorchBlock SOUL_TORCH = new("soul_torch");
    public static readonly LanternBlock LANTERN = new("lantern");
    public static readonly LanternBlock SOUL_LANTERN = new("soul_lantern");
    public static readonly CampfireBlock CAMPFIRE = new("campfire");
    public static readonly CampfireBlock SOUL_CAMPFIRE = new("soul_campfire");
    public static readonly FireBlock FIRE = new("fire");
    public static readonly SoulFireBlock SOUL_FIRE = new("soul_fire");
    public static readonly SnowLayerBlock SNOW = new("snow");
    public static readonly CakeBlock CAKE = new("cake");
    public static readonly ComposterBlock COMPOSTER = new("composter");
    public static readonly LightBlock LIGHT = new("light");
    public static readonly TurtleEggBlock TURTLE_EGG = new("turtle_egg");
    public static readonly BambooStalkBlock BAMBOO = new("bamboo");
    public static readonly ScaffoldingBlock SCAFFOLDING = new("scaffolding");
    public static readonly PistonHeadBlock PISTON_HEAD = new("piston_head");
    public static readonly SeaPickleBlock SEA_PICKLE = new("sea_pickle");

    //Sixteen dye colors; carpets, banners, candles and cakes share the same shape across sixteen registry names
    private static readonly string[] DyeColors =
    {
        "white", "orange", "magenta", "light_blue", "yellow", "lime", "pink", "gray",
        "light_gray", "cyan", "purple", "blue", "brown", "green", "red", "black",
    };

    //Five coral colors; dead coral and dead coral fans share a shape, live ones belong to the coral batch
    private static readonly string[] CoralColors = { "tube", "brain", "bubble", "fire", "horn" };

    //RegisterDecoration registers decoration and functional blocks into the real block table
    private static void RegisterDecoration(Dictionary<string, BlockBehaviour> real)
    {
        BlockBehaviour[] blocks =
        {
            CACTUS, CACTUS_FLOWER, FARMLAND, DIRT_PATH, ENCHANTING_TABLE, BREWING_STAND,
            END_PORTAL, END_PORTAL_FRAME, DRAGON_EGG, ENDER_CHEST, DAYLIGHT_DETECTOR,
            STRUCTURE_VOID, SNIFFER_EGG, DRIED_GHAST, CONDUIT, STONECUTTER,
            DECORATED_POT, HEAVY_CORE, HONEY_BLOCK, FROGSPAWN,
            TORCH, SOUL_TORCH, LANTERN, SOUL_LANTERN, CAMPFIRE, SOUL_CAMPFIRE, FIRE, SOUL_FIRE,
            SNOW, CAKE, COMPOSTER, LIGHT, TURTLE_EGG, BAMBOO, SCAFFOLDING, PISTON_HEAD, SEA_PICKLE,
        };
        foreach (var block in blocks) real[block.Id.Path] = block;

        foreach (var color in DyeColors)
        {
            real[$"{color}_carpet"] = new CarpetBlock($"{color}_carpet");
            real[$"{color}_banner"] = new BannerBlock($"{color}_banner");
            real[$"{color}_candle"] = new CandleBlock($"{color}_candle");
            real[$"{color}_candle_cake"] = new CandleCakeBlock($"{color}_candle_cake");
        }
        real["moss_carpet"] = new CarpetBlock("moss_carpet");

        foreach (var color in CoralColors)
        {
            real[$"dead_{color}_coral"] = new BaseCoralPlantBlock($"dead_{color}_coral");
            real[$"dead_{color}_coral_fan"] = new BaseCoralFanBlock($"dead_{color}_coral_fan");
        }
    }

    //CactusBlock cactus, the collision shape is one pixel shorter than the visual shape so walking alongside it does not hurt
    public sealed class CactusBlock : NamedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(14.0, 0.0, 16.0);
        private static readonly VoxelShape ShapeCollision = NacreCraft.Registry.Block.Column(14.0, 0.0, 15.0);
        private static readonly NacreCraft.Primitives.Direction[] Horizontals =
        {
            NacreCraft.Primitives.Direction.North, NacreCraft.Primitives.Direction.South,
            NacreCraft.Primitives.Direction.West, NacreCraft.Primitives.Direction.East,
        };

        public CactusBlock(string name) : base(name) { }

        //CanSurvive it dies when the sides touch a full block or lava; above must not be a fluid and below must be the same family or supports_cactus
        //Maps to vanilla canSurvive; vanilla uses legacySolid for the sides but this project's block table has no such column, so a full-block collision shape is used as an approximation
        public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
        {
            foreach (var direction in Horizontals)
            {
                var neighbourPos = pos.Offset(direction);
                if (level.GetBlockState(neighbourPos) is not { } neighbour) continue;
                if (neighbour.Owner is BlockBehaviour body
                    && body.IsCollisionShapeFullBlock(neighbour, EmptyBlockGetter.Instance, neighbourPos))
                    return false;
                if (IsLava(neighbour)) return false;
            }
            if (level.GetBlockState(pos.Offset(NacreCraft.Primitives.Direction.Up))?.FluidState.IsEmpty == false)
                return false;
            var belowPos = pos.Offset(NacreCraft.Primitives.Direction.Down);
            return level.GetBlockState(belowPos) is { } belowState
                && (belowState.Owner is CactusBlock
                    || (belowState.Owner is BlockBehaviour behaviour
                        && behaviour.IsInTag(BlockTags.SupportsCactus)));
        }

        //IsLava whether this cell is lava; this project has only water and lava, so any fluid that is not water is lava
        private static bool IsLava(BlockState state)
            => state.FluidState is { IsEmpty: false, IsWater: false };

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;

        public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
            CollisionContext context) => ShapeCollision;
    }

    //CactusFlowerBlock cactus flower, grows on top of a cactus
    public sealed class CactusFlowerBlock : VegetationBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(14.0, 0.0, 12.0);

        public CactusFlowerBlock(string name) : base(name) { }

        //MayPlaceOn the block below is accepted directly if it is support_override_cactus_flower, otherwise it checks the center of the upward face, maps to vanilla mayPlaceOn
        protected override bool MayPlaceOn(IBlockReader level, BlockPos belowPos, BlockState belowState)
            => belowState.Owner is BlockBehaviour behaviour
                && (behaviour.IsInTag(BlockTags.SupportOverrideCactusFlower)
                    || behaviour.IsFaceSturdy(EmptyBlockGetter.Instance, belowPos, belowState,
                        NacreCraft.Primitives.Direction.Up, SupportType.Center));

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;
    }

    //FarmlandBlock farmland, the top face is one pixel below a full block
    public sealed class FarmlandBlock : NamedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(16.0, 0.0, 15.0);

        public FarmlandBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;
    }

    //DirtPathBlock dirt path, same height as farmland
    public sealed class DirtPathBlock : NamedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(16.0, 0.0, 15.0);

        public DirtPathBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;
    }

    //CarpetBlock carpet and moss carpet, a one-pixel-thick sheet
    public sealed class CarpetBlock : NamedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(16.0, 0.0, 1.0);

        public CarpetBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;
    }

    //EnchantingTableBlock enchanting table, maps to vanilla net.minecraft.world.level.block.EnchantingTableBlock
    //Opens the enchantment menu and counts valid bookshelf arrangements around the table
    public sealed class EnchantingTableBlock : BaseEntityBlock
    {
        //BookShelfOffsets every offset within two blocks on the horizontal ring, maps to vanilla BOOKSHELF_OFFSETS
        public static readonly IReadOnlyList<BlockPos> BookShelfOffsets = BuildBookshelfOffsets();

        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(16.0, 0.0, 12.0);

        public EnchantingTableBlock(string name) : base(name) { }

        private static IReadOnlyList<BlockPos> BuildBookshelfOffsets()
        {
            var offsets = new List<BlockPos>();
            for (var x = -2; x <= 2; x++)
            for (var y = 0; y <= 1; y++)
            for (var z = -2; z <= 2; z++)
            {
                if (System.Math.Abs(x) != 2 && System.Math.Abs(z) != 2) continue;
                offsets.Add(new BlockPos(x, y, z));
            }
            return offsets;
        }

        //IsValidBookShelf whether the offset has a bookshelf and a transmitter between it and the table, maps to vanilla isValidBookShelf
        public static bool IsValidBookShelf(ServerLevel level, BlockPos pos, BlockPos offset)
        {
            var bookshelf = level.GetBlockState(new BlockPos(pos.X + offset.X, pos.Y + offset.Y, pos.Z + offset.Z));
            if (bookshelf is not { } provider || provider.Owner.Id.Path != "bookshelf") return false;
            var middleOffset = new BlockPos(offset.X / 2, offset.Y, offset.Z / 2);
            var middle = level.GetBlockState(new BlockPos(pos.X + middleOffset.X, pos.Y + middleOffset.Y, pos.Z + middleOffset.Z));
            return middle is { } transmitter && transmitter.Owner is BlockBehaviour behaviour && !behaviour.HasCollision;
        }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;

        public override bool UseShapeForLightOcclusion => true;

        //NewBlockEntity creates the enchanting table block entity, maps to vanilla newBlockEntity
        public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new EnchantingTableBlockEntity(pos);

        //UseOn opens the enchantment menu, maps to vanilla useWithoutItem
        public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
        {
            if (level.GetBlockEntity<EnchantingTableBlockEntity>(pos) is not { } table) return false;
            player.OpenMenu(table);
            return true;
        }

        //AnimateTick emits enchant particles above the table toward valid bookshelves, maps to vanilla animateTick
        public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
        {
            foreach (var offset in BookShelfOffsets)
            {
                if (random.NextInt(16) != 0 || !IsValidBookShelf(level, pos, offset)) continue;
                var position = new Vec3(pos.X + 0.5, pos.Y + 2.0, pos.Z + 0.5);
                var velocity = new Vec3(offset.X + random.NextFloat() - 0.5, offset.Y - random.NextFloat() - 1.0,
                    offset.Z + random.NextFloat() - 0.5);
                level.SendParticles(ParticleTypes.Enchant.Options, position, velocity, 0.0f, 1);
            }
        }

        public override bool IsPathfindable(BlockState state, PathComputationType type) => false;
    }

    //BrewingStandBlock brewing stand, maps to vanilla net.minecraft.world.level.block.BrewingStandBlock
    //Holds the brewing stand block entity, exposes bottle-filled state properties and opens the brewing menu
    public sealed class BrewingStandBlock : BaseEntityBlock
    {
        //HasBottle bottle presence state properties 0-2, maps to vanilla HAS_BOTTLE
        public static readonly BooleanProperty[] HasBottle =
        {
            new("has_bottle_0"), new("has_bottle_1"), new("has_bottle_2"),
        };

        private static readonly VoxelShape Shape = Shapes.Or(
            NacreCraft.Registry.Block.Column(2.0, 2.0, 14.0),
            NacreCraft.Registry.Block.Column(14.0, 0.0, 2.0));

        public BrewingStandBlock(string name) : base(name) { }

        //Properties states follow has_bottle_0 through has_bottle_2 in blocks.txt
        public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
        {
            ["has_bottle_0"] = HasBottle[0],
            ["has_bottle_1"] = HasBottle[1],
            ["has_bottle_2"] = HasBottle[2],
        };

        //Default state has all three bottle slots empty, maps to vanilla constructor
        protected override BlockState CreateDefaultState()
            => base.CreateDefaultState()
                .SetValue(HasBottle[0], false)
                .SetValue(HasBottle[1], false)
                .SetValue(HasBottle[2], false);

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;

        //NewBlockEntity creates the brewing stand block entity, maps to vanilla newBlockEntity
        public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new BrewingStandBlockEntity(pos);

        //UseOn opens the brewing menu and awards the interaction stat, maps to vanilla useWithoutItem
        public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
        {
            if (level.GetBlockEntity<BrewingStandBlockEntity>(pos) is { } stand)
            {
                player.OpenMenu(stand);
                player.AwardStat(GameStats.Custom.Get(GameStats.InteractWithBrewingStand));
            }
            return true;
        }

        //AnimateTick emits a smoke particle above the stand, maps to vanilla animateTick
        public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
        {
            var x = pos.X + 0.4 + random.NextFloat() * 0.2;
            var y = pos.Y + 0.7 + random.NextFloat() * 0.3;
            var z = pos.Z + 0.4 + random.NextFloat() * 0.2;
            level.SendParticles(ParticleTypes.Smoke.Options, new Vec3(x, y, z), 1);
        }

        //AffectNeighborsAfterRemoval notifies neighbours so comparators recompute, maps to vanilla affectNeighborsAfterRemoval
        public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
            bool movedByPiston)
            => Containers.UpdateNeighboursAfterDestroy(state, level, pos);

        public override bool HasAnalogOutputSignal => true;

        //GetAnalogOutputSignal comparator output based on the container fullness, maps to vanilla getAnalogOutputSignal
        public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
            => AbstractContainerMenu.GetRedstoneSignalFromBlockEntity(level.GetBlockEntity<BlockEntity>(pos));

        public override bool IsPathfindable(BlockState state, PathComputationType type) => false;
    }

    //EndPortalBlock end portal, floats in the middle of the cell and does not take part in collisions
    public sealed class EndPortalBlock : NamedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(16.0, 6.0, 12.0);

        public EndPortalBlock(string name) : base(name) { }

        public override bool HasCollision => false;

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;
    }

    //EndPortalFrameBlock end portal frame, an extra top piece appears once an eye is inserted
    public sealed class EndPortalFrameBlock : NamedBlock
    {
        private static readonly VoxelShape ShapeEmpty = NacreCraft.Registry.Block.Column(16.0, 0.0, 13.0);
        private static readonly VoxelShape ShapeFull = Shapes.Or(
            ShapeEmpty, NacreCraft.Registry.Block.Column(8.0, 13.0, 16.0));

        public EndPortalFrameBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => state.GetValue(BlockStateProperties.Eye) ? ShapeFull : ShapeEmpty;
    }

    //DragonEggBlock dragon egg
    public sealed class DragonEggBlock : NamedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(14.0, 0.0, 16.0);

        public DragonEggBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;
    }

    //EnderChestBlock ender chest, maps to vanilla net.minecraft.world.level.block.EnderChestBlock
    //Directional waterloggable chest that opens the player's shared ender inventory; a solid block above blocks opening
    public sealed class EnderChestBlock : AbstractChestBlock, SimpleWaterloggedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(14.0, 0.0, 14.0);

        private static readonly EnumProperty<NacreCraft.Registry.Enums.Direction> FacingProperty =
            BlockStateProperties.HorizontalFacing;
        private static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;

        public EnderChestBlock(string name) : base(name, BlockEntityTypes.ENDER_CHEST) { }

        //Properties states follow facing|waterlogged in blocks.txt
        public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
        {
            ["facing"] = FacingProperty,
            ["waterlogged"] = WaterloggedProperty,
        };

        //Default state faces north and is not waterlogged
        protected override BlockState CreateDefaultState()
            => base.CreateDefaultState()
                .SetValue(FacingProperty, NacreCraft.Registry.Enums.Direction.north)
                .SetValue(WaterloggedProperty, false);

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;

        //NewBlockEntity creates the ender chest block entity, maps to vanilla newBlockEntity
        public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new EnderChestBlockEntity(pos);

        //Combine ender chests never pair into double chests, maps to vanilla combine returning acceptNone
        public override DoubleBlockCombiner.NeighborCombineResult<ChestBlockEntity> Combine(BlockState state,
            ServerLevel level, BlockPos pos, bool blocked)
            => new DoubleBlockCombiner.NoneResult<ChestBlockEntity>();

        //GetStateForPlacement faces opposite the player and picks up waterlogging from the fluid at the position, maps to vanilla getStateForPlacement
        public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
            Direction horizontalFacing)
            => GetPlacementState(level, pos, horizontalFacing);

        public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
            Direction horizontalFacing, Direction lookingDirection)
            => GetPlacementState(level, pos, horizontalFacing);

        private BlockState GetPlacementState(ServerLevel level, BlockPos pos, Direction horizontalFacing)
            => DefaultBlockState
                .SetValue(FacingProperty, horizontalFacing.Opposite.ToState())
                .SetValue(WaterloggedProperty, level.GetFluidState(pos).Is(Fluids.Water));

        //UpdateShape schedules the water tick while waterlogged, maps to vanilla updateShape
        public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
            Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
        {
            if (state.GetValue(WaterloggedProperty))
                level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
            return state;
        }

        //GetFluidState a waterlogged ender chest holds a water source, maps to vanilla getFluidState
        public override FluidState GetFluidState(BlockState state)
            => state.GetValue(WaterloggedProperty) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

        //Rotate turns the facing with the structure rotation, maps to vanilla rotate
        public BlockState Rotate(BlockState state, StructureRotation rotation)
            => state.SetValue(FacingProperty,
                StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

        //Mirror mirrors the facing, maps to vanilla mirror
        public BlockState Mirror(BlockState state, StructureMirror mirror)
            => Rotate(state, StructureTransforms.GetRotation(mirror,
                state.GetValue(FacingProperty).ToPrimitive()));

        //IsPathfindable ender chests are never passable, maps to vanilla isPathfindable
        public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

        //UseOn opens the player's ender chest menu, maps to vanilla useWithoutItem
        //A solid block directly above suppresses opening but still consumes the interaction
        public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
        {
            if (level.GetBlockEntity<EnderChestBlockEntity>(pos) is not { } chest) return true;
            if (IsRedstoneConductor(level, pos.Offset(Direction.Up))) return true;
            player.OpenMenu(new EnderChestMenuProvider(chest));
            player.AwardStat(GameStats.Custom.Get(GameStats.OpenEnderChest));
            return true;
        }

        private static bool IsRedstoneConductor(ServerLevel level, BlockPos pos)
        {
            if (level.GetBlockState(pos) is not { } state) return false;
            return state.Owner is BlockBehaviour behaviour && behaviour.IsRedstoneConductor(level, pos, state);
        }

        //Tick scheduled by the opener counter to drop viewers that walked away, maps to vanilla EnderChestBlock.tick
        public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
        {
            if (level.GetBlockEntity<EnderChestBlockEntity>(pos) is { } chest) chest.RecheckOpen();
        }

        //AnimateTick emits portal particles at the chest corners unless a solid block sits above, maps to vanilla animateTick
        public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
        {
            if (IsRedstoneConductor(level, pos.Offset(Direction.Up))) return;
            for (var i = 0; i < 3; i++)
            {
                var flipX = random.NextInt(2) * 2 - 1;
                var flipZ = random.NextInt(2) * 2 - 1;
                var x = pos.X + 0.5 + 0.25 * flipX;
                var y = (float)pos.Y + random.NextFloat();
                var z = pos.Z + 0.5 + 0.25 * flipZ;
                var vx = random.NextFloat() * flipX;
                var vy = (random.NextFloat() - 0.5) * 0.125;
                var vz = random.NextFloat() * flipZ;
                level.SendParticles(ParticleTypes.Portal.Options, new Vec3(x, y, z), new Vec3(vx, vy, vz), 0.0f, 1);
            }
        }

        //EnderChestMenuProvider opens a three-row chest menu whose container is the player's ender inventory
        //The active chest is set during menu creation so a previous menu's close cannot clear it first
        private sealed class EnderChestMenuProvider(EnderChestBlockEntity chest) : MenuProvider
        {
            public Component DisplayName => Component.Translatable("container.enderchest");

            public AbstractContainerMenu CreateMenu(int containerId, PlayerInventory inventory, ServerPlayer player)
            {
                player.EnderChestInventory.SetActiveChest(chest);
                return ChestMenu.ThreeRows(containerId, inventory, player.EnderChestInventory);
            }
        }
    }

    //DaylightDetectorBlock daylight detector, outputs 0-15 from sky light and sun angle, inverted takes the complement
    //The block entity ticker refreshes the signal every 20 ticks, matching the vanilla ticker
    public sealed class DaylightDetectorBlock : BaseEntityBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(16.0, 0.0, 6.0);

        //RefreshPeriod refresh interval, maps to gameTime % 20 in the vanilla tickEntity
        private const int RefreshPeriod = 20;

        //TicksPerDay ticks in a day, the vanilla timeline period
        private const int TicksPerDay = 24000;

        //SunNoonTick start of the sun angle track, noon
        private const int SunNoonTick = 6000;

        //SkyFirstTick first keyframe of the sky light multiplier track, earlier moments belong to the previous cycle
        private const int SkyFirstTick = 133;

        //SkyLightBase sky light strength baseline, maps to the default of vanilla sky_light_level
        private const float SkyLightBase = 15f;

        //SkyMultiplierKeys sky light multiplier keyframes, an equivalent point across the cycle is appended for linear interpolation
        //Maps to vanilla 133:1.0 11867:1.0 13670:0.2667 22330:0.2667 then back to 133
        private static readonly (int Tick, float Value)[] SkyMultiplierKeys =
        {
            (133, 1.0f),
            (11867, 1.0f),
            (13670, 0.26666668f),
            (22330, 0.26666668f),
            (24133, 1.0f),
        };

        //SunXCurve and SunYCurve are the two component curves of the sun angle easing, expanded from symmetric Bezier control points
        private static readonly (float A, float B, float C) SunXCurve = BezierCurve(0.362f, 0.638f);
        private static readonly (float A, float B, float C) SunYCurve = BezierCurve(0.241f, 0.759f);

        public DaylightDetectorBlock(string name) : base(name) { }

        //Properties states must be declared here; the property instances generated in the table are not the same as the BlockStateProperties singletons
        //Without the override GetValue(BlockStateProperties.Power) cannot find a value
        //The order follows inverted|power in blocks.txt; changing it shifts the global state ids
        public override IDictionary<string, PropertyBase> Properties
            => new Dictionary<string, PropertyBase>
            {
                ["inverted"] = BlockStateProperties.Inverted,
                ["power"] = BlockStateProperties.Power,
            };

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;

        //The vanilla detector occludes light by shape and is not full, taking full sky light directly would darken the space below one level early
        public override bool UseShapeForLightOcclusion => true;

        public override bool IsSignalSource => true;

        public override int OwnSignal(ServerLevel level, BlockPos pos, BlockState state)
            => state.GetValue(BlockStateProperties.Power);

        //NewBlockEntity creates the daylight detector block entity, maps to vanilla newBlockEntity
        public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new DaylightDetectorBlockEntity(pos);

        //OnPlace computes once on placement; subsequent refreshes run from the block entity ticker
        public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
            bool movedByPiston)
        {
            if (ReferenceEquals(oldState.Owner, state.Owner)) return;
            UpdateSignalStrength(level, pos, state);
        }

        //Tick still handles a stale scheduled tick from an older save without rescheduling; the block entity ticker owns the refresh cycle
        public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
            => UpdateSignalStrength(level, pos, state);

        //UseOn bare-hand right click toggles inverted, maps to vanilla useWithoutItem
        //Adventure and spectator modes cannot change it, same as vanilla player.mayBuild
        public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
            NacreCraft.Primitives.Direction face)
        {
            if (player.GameType.IsBlockPlacingRestricted) return false;
            var newState = state.Cycle(BlockStateProperties.Inverted);
            level.SetBlock(pos, newState, BlockUpdateFlags.Clients);
            UpdateSignalStrength(level, pos, newState);
            return true;
        }

        //UpdateSignalStrength recomputes the output strength from sky light and sun angle, maps to the vanilla method of the same name
        //Inverted takes 15 minus sky light directly; normal multiplies by the cosine of the sun height and drops to 0 at night
        public static void UpdateSignalStrength(ServerLevel level, BlockPos pos, BlockState state)
        {
            var target = EffectiveSkyBrightness(level, pos);
            var sunAngle = SunAngle(level) * (float)(Math.PI / 180.0);
            if (state.GetValue(BlockStateProperties.Inverted))
            {
                target = 15 - target;
            }
            else if (target > 0)
            {
                var offset = sunAngle < Math.PI ? 0f : (float)(Math.PI * 2);
                sunAngle += (offset - sunAngle) * 0.2f;
                target = (int)Math.Round(target * Math.Cos(sunAngle));
            }
            target = Math.Clamp(target, 0, 15);
            if (state.GetValue(BlockStateProperties.Power) == target) return;
            level.SetBlock(pos, state.SetValue(BlockStateProperties.Power, target),
                BlockUpdateFlags.Neighbours | BlockUpdateFlags.Clients);
        }

        //EffectiveSkyBrightness sky light level minus the night darkening, maps to vanilla getEffectiveSkyBrightness
        //Vanilla sets no lower bound and leaves negatives to the later clamp; in inverted mode negatives are clamped back to 15
        private static int EffectiveSkyBrightness(ServerLevel level, BlockPos pos)
            => level.GetLightValue(LightLayer.Sky, pos) - SkyDarken(level.GameTime);

        //SunAngle sun angle in degrees, noon 0 and midnight 180, maps to the vanilla sun_angle track
        //The track has a single cycle starting at noon, covering exactly 360 degrees in a day, eased with a symmetric cubic Bezier
        private static float SunAngle(ServerLevel level)
            => 360f * EaseSunAngle(TickInDay(level.GameTime - SunNoonTick) / (float)TicksPerDay);

        //SkyDarken night darkening 0-11, maps to vanilla updateSkyBrightness
        //Vanilla takes 15 minus the sky_light_level property, which is modulated by the multiplier track in the timeline
        private static int SkyDarken(long gameTime)
            => (int)(SkyLightBase - SkyLightBase * SkyMultiplier(TickInDay(gameTime)));

        //SkyMultiplier sky light multiplier linearly interpolated between keyframes, copied from the multiplier track of vanilla sky_light_level
        //1.0 by day and 0.2667 (4/15) at night; dusk darkens from tick 11867 reaching full at 13670, dawn restores the same way
        private static float SkyMultiplier(int tick)
        {
            //Moments before the first keyframe belong to the previous cycle and fold onto the cross-cycle segment
            var t = tick < SkyFirstTick ? tick + TicksPerDay : tick;
            for (var i = 0; i < SkyMultiplierKeys.Length - 1; i++)
            {
                var (fromTick, fromValue) = SkyMultiplierKeys[i];
                var (toTick, toValue) = SkyMultiplierKeys[i + 1];
                if (t >= toTick) continue;
                var alpha = (t - fromTick) / (float)(toTick - fromTick);
                return fromValue + (toValue - fromValue) * alpha;
            }
            return SkyMultiplierKeys[^1].Value;
        }

        //TickInDay folds any moment into 0..23999 within a day
        private static int TickInDay(long gameTime)
            => (int)(((gameTime % TicksPerDay) + TicksPerDay) % TicksPerDay);

        //EaseSunAngle sun angle easing, the same Newton iteration with bisection fallback as EasingType.CubicBezier.apply
        //Control points expanded from symmetricCubicBezier(0.362, 0.241) into (0.362,0.241)(0.638,0.759)
        private static float EaseSunAngle(float x)
        {
            var t = x;
            for (var i = 0; i < 4; i++)
            {
                var error = SampleCurve(SunXCurve, t) - x;
                if (Math.Abs(error) < 1e-5f) return SampleCurve(SunYCurve, t);
                var gradient = SampleGradient(SunXCurve, t);
                if (gradient < 1e-5f) break;
                t -= Math.Clamp(error / gradient, -0.25f, 0.25f);
            }
            var lo = 0f;
            var hi = 1f;
            while (lo < hi)
            {
                var error = SampleCurve(SunXCurve, t) - x;
                if (Math.Abs(error) < 1e-5f) break;
                if (error < 0f) lo = t;
                else hi = t;
                t = (hi + lo) / 2f;
            }
            return SampleCurve(SunYCurve, t);
        }

        //BezierCurve expands cubic Bezier component control points into polynomial coefficients, maps to vanilla curveFromControls
        private static (float A, float B, float C) BezierCurve(float v1, float v2)
            => (3f * v1 - 3f * v2 + 1f, -6f * v1 + 3f * v2, 3f * v1);

        //SampleCurve samples a component curve, maps to vanilla CubicCurve.sample
        private static float SampleCurve((float A, float B, float C) curve, float t)
            => ((curve.A * t + curve.B) * t + curve.C) * t;

        //SampleGradient derivative of a component curve, maps to vanilla CubicCurve.sampleGradient
        private static float SampleGradient((float A, float B, float C) curve, float t)
            => (3f * curve.A * t + 2f * curve.B) * t + curve.C;
    }

    //StructureVoidBlock structure void, visible but does not block
    public sealed class StructureVoidBlock : NamedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Cube(6.0);

        public StructureVoidBlock(string name) : base(name) { }

        public override bool HasCollision => false;

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;
    }

    //SnifferEggBlock sniffer egg, the size differs on the two horizontal axes
    public sealed class SnifferEggBlock : NamedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(14.0, 12.0, 0.0, 16.0);

        public SnifferEggBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;
    }

    //DriedGhastBlock dried ghast
    public sealed class DriedGhastBlock : NamedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(10.0, 10.0, 0.0, 10.0);

        public DriedGhastBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;
    }

    //ConduitBlock conduit, maps to vanilla net.minecraft.world.level.block.ConduitBlock
    //Waterloggable block entity block whose conduit searches for a prismarine frame and powers the conduit entity every 40 ticks
    public sealed class ConduitBlock : BaseEntityBlock, SimpleWaterloggedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Cube(6.0);

        private static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;

        public ConduitBlock(string name) : base(name) { }

        //Properties states follow waterlogged in blocks.txt
        public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
        {
            ["waterlogged"] = WaterloggedProperty,
        };

        //Vanilla conduit defaults to waterlogged
        protected override BlockState CreateDefaultState()
            => StateDefinition.PossibleStates[0].SetValue(WaterloggedProperty, true);

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;

        //NewBlockEntity creates the conduit block entity, maps to vanilla newBlockEntity
        public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new ConduitBlockEntity(pos);

        //GetFluidState a waterlogged conduit holds a water source, maps to vanilla getFluidState
        public override FluidState GetFluidState(BlockState state)
            => state.GetValue(WaterloggedProperty) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

        //UpdateShape schedules the water tick while waterlogged, maps to vanilla updateShape
        public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
            Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
        {
            if (state.GetValue(WaterloggedProperty))
                level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
            return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
        }

        //GetStateForPlacement waterlogs only when the replaced fluid is a full water column, maps to vanilla getStateForPlacement
        public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
            Direction horizontalFacing)
        {
            var fluidState = level.GetFluidState(pos);
            return DefaultBlockState.SetValue(WaterloggedProperty, fluidState.IsWater && fluidState.IsFull);
        }

        public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
            Direction horizontalFacing, Direction lookingDirection)
            => GetStateForPlacement(level, pos, face, horizontalFacing);

        public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

        //AnimateTick emits the conduit nautilus particles from the block entity's active frame, maps to the client ticker animation
        public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
        {
            if (level.GetBlockEntity<ConduitBlockEntity>(pos) is { } conduit)
                ConduitBlockEntity.AnimationTick(level, pos, conduit, random);
        }
    }

    //StonecutterBlock stonecutter
    public sealed class StonecutterBlock : NamedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(16.0, 0.0, 9.0);

        public StonecutterBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;

        //UseOn right click opens the stonecutter screen, maps to vanilla StonecutterBlock.useWithoutItem
        //The Direction in the property enum clashes with this type's name, the signature is fully qualified
        public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
            NacreCraft.Primitives.Direction face)
        {
            player.OpenMenu(new StonecutterMenuProvider());
            return true;
        }

        //StonecutterMenuProvider stonecutter menu, the title uses the vanilla container.stonecutter
        private sealed class StonecutterMenuProvider : MenuProvider
        {
            public Component DisplayName => Component.Translatable("container.stonecutter");

            public AbstractContainerMenu CreateMenu(int containerId, PlayerInventory inventory, ServerPlayer player)
                => new StonecutterMenu(containerId, inventory);
        }
    }

    //DecoratedPotBlock decorated pot, maps to vanilla net.minecraft.world.level.block.DecoratedPotBlock
    //Waterloggable single-item container whose facing selects the display direction and whose cracked state drops its sherds
    public sealed class DecoratedPotBlock : BaseEntityBlock, SimpleWaterloggedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(14.0, 0.0, 16.0);

        private static readonly EnumProperty<NacreCraft.Registry.Enums.Direction> FacingProperty =
            BlockStateProperties.HorizontalFacing;
        private static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;
        private static readonly BooleanProperty CrackedProperty = BlockStateProperties.Cracked;

        public DecoratedPotBlock(string name) : base(name) { }

        //Properties states follow facing|waterlogged|cracked in blocks.txt
        public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
        {
            ["facing"] = FacingProperty,
            ["waterlogged"] = WaterloggedProperty,
            ["cracked"] = CrackedProperty,
        };

        //Vanilla decorated pot starts facing north, dry and uncracked
        protected override BlockState CreateDefaultState()
            => StateDefinition.PossibleStates[0]
                .SetValue(FacingProperty, NacreCraft.Registry.Enums.Direction.north)
                .SetValue(WaterloggedProperty, false)
                .SetValue(CrackedProperty, false);

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;

        //NewBlockEntity creates the decorated pot block entity, maps to vanilla newBlockEntity
        public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new DecoratedPotBlockEntity(pos);

        //GetFluidState a waterlogged pot holds a water source, maps to vanilla getFluidState
        public override FluidState GetFluidState(BlockState state)
            => state.GetValue(WaterloggedProperty) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

        //UpdateShape schedules the water tick while waterlogged, maps to vanilla updateShape
        public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
            Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
        {
            if (state.GetValue(WaterloggedProperty))
                level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
            return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
        }

        //GetStateForPlacement faces the player's horizontal direction and picks up waterlogging from the cell, maps to vanilla getStateForPlacement
        public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
            Direction horizontalFacing)
            => DefaultBlockState
                .SetValue(FacingProperty, horizontalFacing.ToState())
                .SetValue(WaterloggedProperty, level.GetFluidState(pos).Is(Fluids.Water))
                .SetValue(CrackedProperty, false);

        public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
            Direction horizontalFacing, Direction lookingDirection)
            => GetStateForPlacement(level, pos, face, horizontalFacing);

        //UseOn item interaction inserts one matching item or wobbles negatively, maps to vanilla useItemOn and try-with-empty-hand fallback
        public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
            Direction face, InteractionHand hand)
        {
            var held = player.GetItemInHand(hand);
            if (held.IsEmpty()) return UseOn(level, player, pos, state, face);
            if (level.GetBlockEntity<DecoratedPotBlockEntity>(pos) is not { } pot) return false;
            var potItem = pot.GetTheItem();
            if (!potItem.IsEmpty()
                && (!potItem.IsSameItemAndComponentsAs(held) || potItem.GetCount() >= potItem.GetMaxStackSize()))
                return UseOn(level, player, pos, state, face);
            pot.Wobble(DecoratedPotBlockEntity.WobbleStyle.Positive);
            player.AwardStat(GameStats.ItemUsed.Get(held.GetItem()));
            var awarded = held.CopyWithCount(1);
            if (!player.HasInfiniteMaterials()) held.Shrink(1);
            float pitchBend;
            if (pot.IsEmpty())
            {
                pot.SetTheItem(awarded);
                pitchBend = (float)awarded.GetCount() / awarded.GetMaxStackSize();
            }
            else
            {
                potItem.Grow(1);
                pot.SetTheItem(potItem);
                pitchBend = (float)potItem.GetCount() / potItem.GetMaxStackSize();
            }
            level.PlaySound(SoundEvents.DecoratedPotInsert, SoundSource.Blocks, pos, 1.0f,
                0.7f + 0.5f * pitchBend);
            level.SendParticles(ParticleTypes.DustPlume.Options,
                new Vec3(pos.X + 0.5, pos.Y + 1.2, pos.Z + 0.5), Vec3.Zero, 0.0f, 7);
            level.GameEvent(player, GameEvent.BlockChange, pos);
            return true;
        }

        //UseOn bare-hand interaction plays the insert-fail wobble, maps to vanilla useWithoutItem
        public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
            Direction face)
        {
            if (level.GetBlockEntity<DecoratedPotBlockEntity>(pos) is not { } pot) return false;
            level.PlaySound(SoundEvents.DecoratedPotInsertFail, SoundSource.Blocks, pos, 1.0f, 1.0f);
            pot.Wobble(DecoratedPotBlockEntity.WobbleStyle.Negative);
            level.GameEvent(player, GameEvent.BlockChange, pos);
            return true;
        }

        //PlayerWillDestroy cracks the pot instead of shattering it when the tool belongs to breaks_decorated_pots and lacks the shattering-preventing enchantment
        public override void PlayerWillDestroy(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state)
        {
            var tool = player.GetItemInHand(InteractionHand.MainHand);
            if (IsPotBreakingTool(tool)
                && !EnchantmentHelper.HasTag(tool, EnchantmentTags.PREVENTS_DECORATED_POT_SHATTERING))
                level.SetBlock(pos, state.SetValue(CrackedProperty, true), BlockUpdateFlags.None);
            base.PlayerWillDestroy(level, player, pos, state);
        }

        //IsPotBreakingTool whether the tool shatters decorated pots
        //Falls back to the vanilla tag contents when the item tag data is not bound
        private static bool IsPotBreakingTool(ItemStack tool)
        {
            if (tool.Is(ItemTags.BreaksDecoratedPots)) return true;
            if (BuiltInRegistries.ITEM.Get(ItemTags.BreaksDecoratedPots) is not null) return false;
            var path = tool.GetItem().Id.Path;
            return path.EndsWith("_sword", StringComparison.Ordinal)
                   || path.EndsWith("_axe", StringComparison.Ordinal)
                   || path.EndsWith("_pickaxe", StringComparison.Ordinal)
                   || path.EndsWith("_shovel", StringComparison.Ordinal)
                   || path.EndsWith("_hoe", StringComparison.Ordinal)
                   || path is "trident" or "mace";
        }

        //OnProjectileHit a breaking projectile cracks the pot and destroys it with drops, maps to vanilla onProjectileHit
        public override void OnProjectileHit(ServerLevel level, BlockState state, BlockHitResult hit,
            NacreCraft.Game.World.Entity.Projectile projectile)
        {
            var pos = hit.BlockPos;
            if (projectile.MayInteract(level, pos) && projectile.MayBreak(level))
            {
                level.SetBlock(pos, state.SetValue(CrackedProperty, true), BlockUpdateFlags.None);
                level.BlockUpdateSink?.DestroyBlock(pos, true, BlockUpdateFlags.UpdateLimitDefault);
            }
        }

        //GetDrops a cracked pot drops its four ordered decorations while an intact pot drops itself with its decorations component
        //PlayerWillDestroy already wrote the cracked state into the level, so the effective state at the position takes precedence over the caller's snapshot
        public override IEnumerable<ItemStack> GetDrops(ServerLevel level, NacreCraft.Registry.Entity? breaker,
            BlockPos pos, BlockState state, BlockEntity? blockEntity, ItemStack tool,
            float? explosionRadius = null)
        {
            var effectiveState = level.GetBlockState(pos) is { } current && ReferenceEquals(current.Owner, this)
                ? current
                : state;
            if (effectiveState.GetValue(CrackedProperty))
            {
                if (blockEntity is not DecoratedPotBlockEntity crackedPot) return Array.Empty<ItemStack>();
                return crackedPot.GetDecorations().Ordered()
                    .Select(item => new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty))
                    .ToList();
            }
            if (blockEntity is DecoratedPotBlockEntity pot)
                return new[] { DecoratedPotBlockEntity.CreateDecoratedPotInstance(pot.GetDecorations()) };
            return base.GetDrops(level, breaker, pos, effectiveState, blockEntity, tool, explosionRadius);
        }

        //GetCloneItemStack copies the pot block item with its current decorations, maps to vanilla getCloneItemStack
        public override ItemStack GetCloneItemStack(ServerLevel level, BlockPos pos, BlockState state)
            => level.GetBlockEntity<DecoratedPotBlockEntity>(pos) is { } pot
                ? DecoratedPotBlockEntity.CreateDecoratedPotInstance(pot.GetDecorations())
                : base.GetCloneItemStack(level, pos, state);

        //AffectNeighborsAfterRemoval notifies neighbours so comparators recompute, maps to vanilla affectNeighborsAfterRemoval
        public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
            bool movedByPiston)
            => Containers.UpdateNeighboursAfterDestroy(state, level, pos);

        public override bool HasAnalogOutputSignal => true;

        //GetAnalogOutputSignal comparator output from the single-slot container fullness, maps to vanilla getAnalogOutputSignal
        public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state,
            Direction direction)
            => AbstractContainerMenu.GetRedstoneSignalFromBlockEntity(level.GetBlockEntity<BlockEntity>(pos));

        //Rotate turns the facing with the structure rotation, maps to vanilla rotate
        public BlockState Rotate(BlockState state, StructureRotation rotation)
            => state.SetValue(FacingProperty,
                StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

        //Mirror mirrors the facing, maps to vanilla mirror
        public BlockState Mirror(BlockState state, StructureMirror mirror)
            => Rotate(state, StructureTransforms.GetRotation(mirror,
                state.GetValue(FacingProperty).ToPrimitive()));

        public override bool IsPathfindable(BlockState state, PathComputationType type) => false;
    }

    //HeavyCoreBlock heavy core
    public sealed class HeavyCoreBlock : NamedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(8.0, 0.0, 8.0);

        public HeavyCoreBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;
    }

    //HoneyBlock honey block, only the collision shape is lowered, the visual shape is still a full block
    public sealed class HoneyBlock : NamedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(14.0, 0.0, 15.0);

        public HoneyBlock(string name) : base(name) { }

        public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
            CollisionContext context) => Shape;
    }

    //FrogspawnBlock frogspawn, a thin sheet floating on water
    public sealed class FrogspawnBlock : NamedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(16.0, 0.0, 1.5);

        public FrogspawnBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;
    }

    //BannerBlock banner, maps to vanilla net.minecraft.world.level.block.BannerBlock
    //Extends AbstractBannerBlock for the banner block entity, item cloning and base color; only the standing shape is added here
    public sealed class BannerBlock : AbstractBannerBlock
    {
        //CODEC block definition codec, maps to vanilla BannerBlock.CODEC
        //Fields follow vanilla order: color then properties
        public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
            RecordCodecBuilder.Of2<BannerBlock, DyeColor, BlockPropertiesUnit>(
                BlockCodecs.DyeColorCodec.FieldOf("color")
                    .ForGetter<BannerBlock, DyeColor>(block => block.GetColor()),
                BlockCodecs.PropertiesField<BannerBlock>(),
                (color, _) => new BannerBlock(color.Name + "_banner", color)));

        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(8.0, 0.0, 16.0);

        public BannerBlock(string name) : base(name) { }

        public BannerBlock(string name, DyeColor color) : base(name, color) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;
    }

    //BaseTorchBlock torch and soul torch, a thin column standing in the cell
    public sealed class BaseTorchBlock : NamedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(4.0, 0.0, 10.0);

        public BaseTorchBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;
    }

    //LanternBlock lantern, raised one pixel overall when hanging
    public sealed class LanternBlock : NamedBlock
    {
        private static readonly VoxelShape ShapeStanding = Shapes.Or(
            NacreCraft.Registry.Block.Column(4.0, 7.0, 9.0),
            NacreCraft.Registry.Block.Column(6.0, 0.0, 7.0));
        private static readonly VoxelShape ShapeHanging = ShapeStanding.Move(0.0, 0.0625, 0.0).Optimize();

        public LanternBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => state.GetValue(BlockStateProperties.Hanging) ? ShapeHanging : ShapeStanding;
    }

    //CandleBlock candle, the shape grows with the number of candles
    public sealed class CandleBlock : NamedBlock
    {
        private static readonly VoxelShape[] Shapes =
        {
            NacreCraft.Registry.Block.Column(2.0, 0.0, 6.0),
            NacreCraft.Registry.Block.Box(5.0, 0.0, 6.0, 11.0, 6.0, 9.0),
            NacreCraft.Registry.Block.Box(5.0, 0.0, 6.0, 10.0, 6.0, 11.0),
            NacreCraft.Registry.Block.Box(5.0, 0.0, 5.0, 11.0, 6.0, 10.0),
        };

        public CandleBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shapes[state.GetValue(BlockStateProperties.Candles) - 1];
    }

    //CandleCakeBlock cake with candles, a thin candle plus a slightly lower cake body
    public sealed class CandleCakeBlock : NamedBlock
    {
        //CODEC block definition codec, maps to vanilla CandleCakeBlock.CODEC
        //Fields follow vanilla order: candle then properties
        public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
            RecordCodecBuilder.Of2<CandleCakeBlock, NacreCraft.Registry.Block, BlockPropertiesUnit>(
                CandleBlockCodec.Instance.FieldOf("candle")
                    .ForGetter<CandleCakeBlock, NacreCraft.Registry.Block>(block => block.GetCandleBlock()),
                BlockCodecs.PropertiesField<CandleCakeBlock>(),
                (candle, _) => new CandleCakeBlock(candle.Id.Path + "_cake", candle)));

        private static readonly VoxelShape Shape = Shapes.Or(
            NacreCraft.Registry.Block.Column(2.0, 8.0, 14.0),
            NacreCraft.Registry.Block.Column(14.0, 0.0, 8.0));

        private NacreCraft.Registry.Block? _candleBlock;
        private readonly string? _candlePath;

        public CandleCakeBlock(string name) : base(name) => _candlePath = CandlePathForName(name);

        public CandleCakeBlock(string name, NacreCraft.Registry.Block candleBlock) : base(name)
        {
            _candleBlock = candleBlock;
            _candlePath = candleBlock.Id.Path;
        }

        //GetCandleBlock the candle block represented by this cake, maps to vanilla CandleCakeBlock.candleBlock
        public NacreCraft.Registry.Block GetCandleBlock()
        {
            if (_candleBlock is not null) return _candleBlock;
            var path = _candlePath ?? CandlePathForName(Id.Path);
            var registered = BuiltInRegistries.BLOCK.GetValue(Identifier.WithDefaultNamespace(path));
            return _candleBlock = registered is CandleBlock ? registered : new CandleBlock(path);
        }

        //CandlePathForName strips the _cake suffix from the registry path to find the candle block name
        private static string CandlePathForName(string name)
            => name.EndsWith("_cake", StringComparison.Ordinal) ? name[..^5] : name;

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;

        //CandleBlockCodec block reference codec by registry name, maps to vanilla BuiltInRegistries.BLOCK.byNameCodec
        private sealed class CandleBlockCodec : ScalarCodec<NacreCraft.Registry.Block>
        {
            public static readonly CandleBlockCodec Instance = new();

            public override DataResult<NacreCraft.Registry.Block> Parse<U>(DynamicOps<U> ops, U input)
            {
                var text = ops.GetStringValue(input);
                if (!text.Result().IsPresent)
                    return DataResult<NacreCraft.Registry.Block>.Error(() => "candle must be a block identifier");
                var id = Identifier.TryParse(text.GetOrThrow());
                if (id is null)
                    return DataResult<NacreCraft.Registry.Block>.Error(
                        () => $"Invalid block identifier: {text.GetOrThrow()}");
                if (!BuiltInRegistries.BLOCK.ContainsKey(id.Value))
                    return DataResult<NacreCraft.Registry.Block>.Error(() => $"Unknown block: {id}");
                var block = BuiltInRegistries.BLOCK.GetValue(id.Value);
                return block is null
                    ? DataResult<NacreCraft.Registry.Block>.Error(() => $"Unknown block: {id}")
                    : DataResult<NacreCraft.Registry.Block>.Success(block);
            }

            public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, NacreCraft.Registry.Block value)
                => DataResult<U>.Success(ops.CreateString(value.Id.ToString()));
        }
    }

    //CampfireBlock campfire and soul campfire, a seven-pixel-high pile of wood
    public sealed class CampfireBlock : NamedBlock
    {
        //CODEC block definition codec, maps to vanilla CampfireBlock.CODEC
        //Fields follow vanilla order: spawn_particles, fire_damage then properties
        public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
            RecordCodecBuilder.Of3<CampfireBlock, bool, int, BlockPropertiesUnit>(
                Codecs.Bool.FieldOf("spawn_particles")
                    .ForGetter<CampfireBlock, bool>(block => block.SpawnParticles),
                BlockCodecs.IntRange(0, 1000).FieldOf("fire_damage")
                    .ForGetter<CampfireBlock, int>(block => block.FireDamage),
                BlockCodecs.PropertiesField<CampfireBlock>(),
                (spawnParticles, fireDamage, _) =>
                    new CampfireBlock(CanonicalName(spawnParticles), spawnParticles, fireDamage)));

        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(16.0, 0.0, 7.0);

        private readonly bool _spawnParticles;
        private readonly int _fireDamage;

        public CampfireBlock(string name)
            : this(name, DefaultSpawnParticles(name), DefaultFireDamage(name)) { }

        public CampfireBlock(string name, bool spawnParticles, int fireDamage) : base(name)
        {
            _spawnParticles = spawnParticles;
            _fireDamage = fireDamage;
        }

        //SpawnParticles whether the campfire emits smoke particles, maps to vanilla spawnParticles
        public bool SpawnParticles => _spawnParticles;

        //FireDamage damage dealt to entities standing on the campfire, maps to vanilla fireDamage
        public int FireDamage => _fireDamage;

        //DefaultSpawnParticles campfire emits particles while soul campfire does not
        private static bool DefaultSpawnParticles(string name)
            => !name.Contains("soul", StringComparison.Ordinal);

        //DefaultFireDamage campfire deals 1 damage and soul campfire deals 2
        private static int DefaultFireDamage(string name)
            => name.Contains("soul", StringComparison.Ordinal) ? 2 : 1;

        //CanonicalName recovers the vanilla registry path implied by spawn_particles for decode
        private static string CanonicalName(bool spawnParticles)
            => spawnParticles ? "campfire" : "soul_campfire";

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;

        //CreateBlockEntity the items cooking on the campfire and their progress are stored in the block entity
        public override BlockEntity? CreateBlockEntity(BlockPos pos, BlockState state) => new CampfireBlockEntity(pos);

        //HasBlockEntity the campfire has a block entity and cannot be pushed by a piston
        public override bool HasBlockEntity => true;

        //UseOn puts the held food on the campfire, maps to the place-food branch of vanilla CampfireBlock.useItemOn
        //An extinguished campfire takes no food; the Direction in the property enum clashes with this type's name, the signature is fully qualified
        public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
            NacreCraft.Primitives.Direction face)
        {
            if (!state.GetValue(BlockStateProperties.Lit)) return false;
            if (level.GetBlockEntity<CampfireBlockEntity>(pos) is not { } campfire) return false;
            var held = player.Inventory.GetSelectedItem();
            if (held.IsEmpty() || !campfire.PlaceFood(held)) return false;
            if (player.GameType != NacreCraft.Game.World.Level.GameType.Creative) held.Shrink(1);
            return true;
        }

        //IsSmokeyPos whether the position is in a campfire smoke column, looking one to five blocks down for a lit campfire, maps to vanilla isSmokeyPos
        //Vanilla also has a branch where a solid block blocking the smoke makes it look only one further down; only the main semantics are kept here
        public static bool IsSmokeyPos(ILevelReader level, BlockPos pos)
        {
            for (var i = 1; i <= 5; i++)
            {
                var state = level.GetBlockState(pos.Offset(0, -i, 0));
                if (state is null) return false;
                if (IsLitCampfire(state.Value)) return true;
            }
            return false;
        }

        //IsLitCampfire whether it is a lit campfire, maps to vanilla isLitCampfire
        //Vanilla checks the CAMPFIRES tag; this project only has the two built-in campfires
        public static bool IsLitCampfire(BlockState state)
            => (ReferenceEquals(state.Owner, CAMPFIRE) || ReferenceEquals(state.Owner, SOUL_CAMPFIRE))
                && state.HasProperty(BlockStateProperties.Lit)
                && state.GetValue(BlockStateProperties.Lit);

        //CanLight whether flint and steel can light it, maps to vanilla canLight
        public static bool CanLight(BlockState state)
            => (ReferenceEquals(state.Owner, CAMPFIRE) || ReferenceEquals(state.Owner, SOUL_CAMPFIRE))
                && state.HasProperty(BlockStateProperties.Lit)
                && !state.GetValue(BlockStateProperties.Lit);
    }

    //BaseFireBlock fire and soul fire, a one-pixel-thick flame layer that does not take part in collisions
    public sealed class BaseFireBlock : NamedBlock
    {
        private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(16.0, 0.0, 1.0);

        public BaseFireBlock(string name) : base(name) { }

        public override bool HasCollision => false;

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shape;

        //CanSurvive fire must stand on a block whose top face is sturdy enough, maps to vanilla BaseFireBlock.canSurvive
        //Direction fully qualified: this file imports both the Primitives and Registry.Enums Direction
        public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
        {
            var belowPos = pos.Offset(NacreCraft.Primitives.Direction.Down);
            return level.GetBlockState(belowPos) is { } support
                && support.Owner is BlockBehaviour behaviour
                && behaviour.IsFaceSturdy(level, belowPos, support, NacreCraft.Primitives.Direction.Up);
        }

        //GetState placement state of the fire, maps to vanilla getState
        //Vanilla splits normal and soul fire by whether soul soil is below; nc does not register soul soil or soul sand, so normal fire is always placed
        public static BlockState GetState(ServerLevel level, BlockPos pos) => Blocks.FIRE.DefaultBlockState;

        //CanBePlacedAt whether fire can be lit here, the position must be empty and the fire must stand, maps to vanilla canBePlacedAt
        //Flint and steel on air goes through it; the vanilla portal branch is not wired up since nc has no portal block
        public static bool CanBePlacedAt(ServerLevel level, BlockPos pos)
        {
            if (level.GetBlockState(pos) is not { } state || !state.Owner.IsAir) return false;
            var fire = GetState(level, pos);
            return fire.Owner is BlockBehaviour behaviour && behaviour.CanSurvive(level, pos, fire);
        }
    }

    //SnowLayerBlock snow layer, the visual shape thickens with each layer and collision only counts the layers below
    public sealed class SnowLayerBlock : NamedBlock
    {
        private static readonly VoxelShape[] ShapeTable =
            NacreCraft.Registry.Block.Boxes(8, layer => NacreCraft.Registry.Block.Column(16.0, 0.0, layer * 2));

        public SnowLayerBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => ShapeTable[state.GetValue(BlockStateProperties.Layers)];

        //Vanilla uses the thickness one layer lower when standing on snow, so standing on thin snow does not push you up
        public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
            CollisionContext context) => ShapeTable[state.GetValue(BlockStateProperties.Layers) - 1];
    }

    //CakeBlock cake, each bite removes two pixels from the left
    public sealed class CakeBlock : NamedBlock
    {
        private static readonly VoxelShape[] ShapeTable = NacreCraft.Registry.Block.Boxes(6,
            bite => NacreCraft.Registry.Block.Box(1 + (bite * 2), 0.0, 1.0, 15.0, 8.0, 15.0));

        public CakeBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => ShapeTable[state.GetValue(BlockStateProperties.Bites)];
    }

    //ComposterBlock composter, a pit in the middle that gets shallower with the fill level
    //Ports the fill/extract server behavior used by farmer work; the client particle fill effect remains until ParticleTypes carries composter
    public sealed class ComposterBlock : NamedBlock
    {
        public const int Ready = 8;
        public const int MinLevel = 0;
        public const int MaxLevel = 7;

        private static readonly Dictionary<string, float> Compostables = BuildCompostables();
        private static readonly VoxelShape[] ShapeTable = BuildShapeTable();

        public ComposterBlock(string name) : base(name) { }

        private static Dictionary<string, float> BuildCompostables()
        {
            var map = new Dictionary<string, float>(StringComparer.Ordinal);
            void Add(float chance, params string[] names)
            {
                foreach (var name in names) map[name] = chance;
            }
            Add(0.3f, "jungle_leaves", "oak_leaves", "spruce_leaves", "dark_oak_leaves", "pale_oak_leaves",
                "acacia_leaves", "cherry_leaves", "birch_leaves", "azalea_leaves", "mangrove_leaves",
                "oak_sapling", "spruce_sapling", "birch_sapling", "jungle_sapling", "acacia_sapling",
                "cherry_sapling", "dark_oak_sapling", "pale_oak_sapling", "mangrove_propagule",
                "beetroot_seeds", "dried_kelp", "short_grass", "kelp", "melon_seeds", "pumpkin_seeds",
                "seagrass", "sweet_berries", "glow_berries", "wheat_seeds", "moss_carpet",
                "pale_moss_carpet", "pale_hanging_moss", "pink_petals", "wildflowers", "leaf_litter",
                "small_dripleaf", "hanging_roots", "mangrove_roots", "torchflower_seeds", "pitcher_pod",
                "firefly_bush", "bush", "cactus_flower", "dry_short_grass", "dry_tall_grass");
            Add(0.5f, "dried_kelp_block", "tall_grass", "flowering_azalea_leaves", "cactus", "sugar_cane",
                "vine", "nether_sprouts", "weeping_vines", "twisting_vines", "melon_slice", "glow_lichen");
            Add(0.65f, "sea_pickle", "lily_pad", "pumpkin", "carved_pumpkin", "melon", "apple", "beetroot",
                "carrot", "cocoa_beans", "potato", "wheat", "brown_mushroom", "red_mushroom",
                "mushroom_stem", "crimson_fungus", "warped_fungus", "nether_wart", "crimson_roots",
                "warped_roots", "shroomlight", "dandelion", "poppy", "blue_orchid", "allium", "azure_bluet",
                "red_tulip", "orange_tulip", "white_tulip", "pink_tulip", "oxeye_daisy", "cornflower",
                "lily_of_the_valley", "wither_rose", "open_eyeblossom", "closed_eyeblossom", "fern",
                "sunflower", "lilac", "rose_bush", "peony", "large_fern", "spore_blossom", "azalea",
                "moss_block", "pale_moss_block", "big_dripleaf");
            Add(0.85f, "hay_block", "brown_mushroom_block", "red_mushroom_block", "nether_wart_block",
                "warped_wart_block", "flowering_azalea", "bread", "baked_potato", "cookie", "torchflower",
                "pitcher_plant");
            Add(1.0f, "cake", "pumpkin_pie");
            return map;
        }

        //CompostChance returns the compost chance of an item, -1 when it is not compostable, maps to vanilla COMPOSTABLES.getFloat
        public static float CompostChance(NacreCraft.Registry.Item item)
            => Compostables.TryGetValue(item.Id.Path, out var chance) ? chance : -1f;

        public static bool IsCompostable(NacreCraft.Registry.Item item)
            => Compostables.ContainsKey(item.Id.Path);

        //InsertItem inserts one item into the composter, returning the possibly advanced state
        //Maps to vanilla ComposterBlock.insertItem
        public static BlockState InsertItem(NacreCraft.Registry.Entity? sourceEntity, BlockState state,
            ServerLevel level, ItemStack itemStack, BlockPos pos)
        {
            var fillLevel = state.GetValue(BlockStateProperties.LevelComposter);
            if (fillLevel < MaxLevel && !itemStack.IsEmpty() && IsCompostable(itemStack.GetItem()))
            {
                var newState = AddItem(sourceEntity, state, level, pos, itemStack);
                itemStack.Shrink(1);
                return newState;
            }
            return state;
        }

        //ExtractProduce empties a ready composter and drops bone meal, maps to vanilla ComposterBlock.extractProduce
        public static BlockState ExtractProduce(NacreCraft.Registry.Entity? sourceEntity, BlockState state,
            ServerLevel level, BlockPos pos)
        {
            var random = level.Random;
            var itemPos = new Vec3(
                pos.X + 0.5 + (random.NextDouble() - 0.5) * 0.7,
                pos.Y + 1.01,
                pos.Z + 0.5 + (random.NextDouble() - 0.5) * 0.7);
            var boneMeal = NacreCraft.Registry.BuiltInRegistries.ITEM.GetValue(
                Identifier.WithDefaultNamespace("bone_meal"));
            if (boneMeal is not null)
            {
                var entity = new ItemEntity(EntityTypes.ITEM, itemPos.X, itemPos.Y, itemPos.Z,
                    new NacreCraft.Game.World.Items.ItemStack(boneMeal.BuiltInRegistryHolder, 1,
                        NacreCraft.Game.World.Items.Component.DataComponentPatch.Empty));
                entity.SetDefaultPickUpDelay();
                level.AddEntity(entity);
            }
            var emptyState = Empty(sourceEntity, state, level, pos);
            level.PlaySound(SoundEvents.ComposterEmpty, SoundSource.Blocks, pos, 1.0f, 1.0f);
            return emptyState;
        }

        private static BlockState Empty(NacreCraft.Registry.Entity? sourceEntity, BlockState state,
            ServerLevel level, BlockPos pos)
        {
            var newState = state.SetValue(BlockStateProperties.LevelComposter, 0);
            level.SetBlock(pos, newState, 3);
            level.GameEvent(sourceEntity, GameEvent.BlockChange, pos);
            return newState;
        }

        private static BlockState AddItem(NacreCraft.Registry.Entity? sourceEntity, BlockState state,
            ServerLevel level, BlockPos pos, ItemStack itemStack)
        {
            var fillLevel = state.GetValue(BlockStateProperties.LevelComposter);
            var chance = CompostChance(itemStack.GetItem());
            if ((fillLevel == 0 && chance > 0f) || level.Random.NextDouble() < chance)
            {
                var newLevel = fillLevel + 1;
                var newState = state.SetValue(BlockStateProperties.LevelComposter, newLevel);
                level.SetBlock(pos, newState, 3);
                level.GameEvent(sourceEntity, GameEvent.BlockChange, pos);
                if (newLevel == MaxLevel)
                    level.ScheduleTick(pos, state.Owner, 20);
                return newState;
            }
            return state;
        }

        //UseOn handles players inserting compostables or extracting bone meal from a full composter
        public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
            NacreCraft.Primitives.Direction face, InteractionHand hand)
        {
            var itemStack = player.GetItemInHand(hand);
            var fillLevel = state.GetValue(BlockStateProperties.LevelComposter);
            if (fillLevel < Ready && !itemStack.IsEmpty() && IsCompostable(itemStack.GetItem()))
            {
                if (fillLevel < MaxLevel)
                {
                    var newState = AddItem(player, state, level, pos, itemStack);
                    level.LevelEvent(LevelEvent.ComposterFill, pos, state != newState ? 1 : 0);
                    itemStack.Shrink(1);
                }
                return true;
            }
            if (itemStack.IsEmpty() && fillLevel == Ready)
            {
                ExtractProduce(player, state, level, pos);
                return true;
            }
            return false;
        }

        //OnPlace schedules maturation when a level seven composter appears, maps to vanilla onPlace
        public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
            bool movedByPiston)
        {
            if (state.GetValue(BlockStateProperties.LevelComposter) == MaxLevel)
                level.ScheduleTick(pos, state.Owner, 20);
        }

        //Tick matures a level seven composter into ready level eight, maps to vanilla tick
        public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
        {
            if (state.GetValue(BlockStateProperties.LevelComposter) != MaxLevel) return;
            level.SetBlock(pos, state.Cycle(BlockStateProperties.LevelComposter), 3);
            level.PlaySound(SoundEvents.ComposterReady, SoundSource.Blocks, pos, 1.0f, 1.0f);
        }

        //GetAnalogOutputSignal exposes the fill level as comparator output, maps to vanilla getAnalogOutputSignal
        public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state,
            NacreCraft.Primitives.Direction direction)
            => state.GetValue(BlockStateProperties.LevelComposter);

        //BuildShapeTable digs the middle pit out of a full block, the pit floor rises with the level, the eighth level is full and reuses the seventh
        private static VoxelShape[] BuildShapeTable()
        {
            var table = NacreCraft.Registry.Block.Boxes(8, level => Shapes.Join(Shapes.Block(),
                NacreCraft.Registry.Block.Column(12.0, Math.Clamp(1.0 + (level * 2), 2.0, 16.0), 16.0),
                BooleanOps.OnlyFirst));
            table[8] = table[7];
            return table;
        }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => ShapeTable[state.GetValue(BlockStateProperties.LevelComposter)];

        //Vanilla always uses the empty composter collision so a filled one does not push out entities standing beside it
        public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
            CollisionContext context) => ShapeTable[0];
    }

    //LightBlock light block, emits light without blocking
    public sealed class LightBlock : NamedBlock
    {
        public LightBlock(string name) : base(name) { }

        //Vanilla gives a full block when the light item is held to ease placement; the item is not ported so the default invisible shape is used
        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shapes.Empty();
    }

    //TurtleEggBlock turtle egg, a single egg is a small lump and multiple eggs spread into a ring
    public sealed class TurtleEggBlock : NamedBlock
    {
        private static readonly VoxelShape ShapeSingle = NacreCraft.Registry.Block.Box(3.0, 0.0, 3.0, 12.0, 7.0, 12.0);
        private static readonly VoxelShape ShapeMultiple = NacreCraft.Registry.Block.Column(14.0, 0.0, 7.0);

        public TurtleEggBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => state.GetValue(BlockStateProperties.Eggs) == 1 ? ShapeSingle : ShapeMultiple;
    }

    //BambooStalkBlock bamboo stalk, thicker with more leaves, collision only counts the central stalk
    public sealed class BambooStalkBlock : NamedBlock
    {
        private static readonly VoxelShape ShapeSmall = NacreCraft.Registry.Block.Column(6.0, 0.0, 16.0);
        private static readonly VoxelShape ShapeLarge = NacreCraft.Registry.Block.Column(10.0, 0.0, 16.0);
        private static readonly VoxelShape ShapeCollision = NacreCraft.Registry.Block.Column(3.0, 0.0, 16.0);

        public BambooStalkBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => state.GetValue(BlockStateProperties.BambooLeavesProperty) == BambooLeaves.large ? ShapeLarge : ShapeSmall;

        public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
            CollisionContext context) => ShapeCollision;
    }

    //ScaffoldingBlock scaffolding, a top board plus four corner posts, with an extra ground-level ring of bars when supported from below
    public sealed class ScaffoldingBlock : NamedBlock
    {
        private static readonly VoxelShape ShapeStable = BuildStableShape();
        private static readonly VoxelShape ShapeUnstableBottom = NacreCraft.Registry.Block.Column(16.0, 0.0, 2.0);
        private static readonly VoxelShape ShapeUnstable = Shapes.Or(ShapeStable, ShapeUnstableBottom, BuildRingShape());
        private static readonly VoxelShape ShapeBelowBlock = Shapes.Block().Move(0.0, -1.0, 0.0).Optimize();

        public ScaffoldingBlock(string name) : base(name) { }

        //BuildStableShape top board plus four corner posts; vanilla rotates one corner post into the four horizontal directions and merges them
        private static VoxelShape BuildStableShape() => Shapes.Or(
            NacreCraft.Registry.Block.Column(16.0, 14.0, 16.0),
            Shapes.RotateHorizontal(NacreCraft.Registry.Block.Box(0.0, 0.0, 0.0, 2.0, 16.0, 2.0))
                .Values.Aggregate(Shapes.Empty(), (acc, shape) => Shapes.Or(acc, shape)));

        //BuildRingShape the ground-level ring of bars, also assembled by rotation
        private static VoxelShape BuildRingShape() => Shapes.RotateHorizontal(
                NacreCraft.Registry.Block.BoxZ(16.0, 0.0, 2.0, 0.0, 2.0))
            .Values.Aggregate(Shapes.Empty(), (acc, shape) => Shapes.Or(acc, shape));

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => state.GetValue(BlockStateProperties.Bottom) ? ShapeUnstable : ShapeStable;

        public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
            CollisionContext context)
        {
            //The placement preview does not take part in collisions, otherwise the scaffolding in the crosshair would push the player away
            if (context.IsPlacement) return Shapes.Empty();
            if (!context.IsAbove(Shapes.Block(), pos, true) || context.IsDescending())
            {
                //The ring of bars only collides when floating but reachable from below, otherwise everything passes through
                if (state.GetValue(BlockStateProperties.StabilityDistance) != 0
                    && state.GetValue(BlockStateProperties.Bottom)
                    && context.IsAbove(ShapeBelowBlock, pos, true))
                    return ShapeUnstableBottom;
                return Shapes.Empty();
            }
            return ShapeStable;
        }
    }

    //PistonHeadBlock piston head, the short arm is four pixels less than the long arm
    //It must touch an extended base or the moving segment, and disappears when the base is gone
    public sealed class PistonHeadBlock : NamedBlock
    {
        private static readonly VoxelShape ShapePlatform = NacreCraft.Registry.Block.BoxZ(16.0, 0.0, 4.0);
        private static readonly Dictionary<NacreCraft.Primitives.Direction, VoxelShape> ShapesShort = Shapes.RotateAll(
            Shapes.Or(ShapePlatform, NacreCraft.Registry.Block.BoxZ(4.0, 4.0, 16.0)));
        private static readonly Dictionary<NacreCraft.Primitives.Direction, VoxelShape> ShapesNormal = Shapes.RotateAll(
            Shapes.Or(ShapePlatform, NacreCraft.Registry.Block.BoxZ(4.0, 4.0, 20.0)));

        public PistonHeadBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => (state.GetValue(BlockStateProperties.Short) ? ShapesShort : ShapesNormal)
                [state.GetValue(BlockStateProperties.FacingProperty).ToPrimitive()];

        //CanSurvive what is behind must be an extended base or the moving segment, maps to vanilla canSurvive
        public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
        {
            var basePos = pos.Offset(state.GetValue(BlockStateProperties.FacingProperty).ToPrimitive().Opposite);
            if (level.GetBlockState(basePos) is not { } baseState) return false;
            if (IsFittingBase(state, baseState)) return true;
            return baseState.Owner.Id.Path == "moving_piston"
                && baseState.GetValue(BlockStateProperties.FacingProperty)
                    == state.GetValue(BlockStateProperties.FacingProperty);
        }

        //UpdateShape disappears when the base is replaced, maps to vanilla updateShape
        public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
            NacreCraft.Primitives.Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
        {
            if (directionToNeighbour
                    == state.GetValue(BlockStateProperties.FacingProperty).ToPrimitive().Opposite
                && !CanSurvive(level, pos, state))
                return Blocks.AIR.DefaultBlockState;
            return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
        }

        //NeighborChanged forwards the update to the base when it is fine itself, maps to vanilla neighborChanged
        public override void NeighborChanged(ServerLevel level, BlockPos pos, BlockState state,
            NacreCraft.Registry.Block changedBlock, bool movedByPiston)
        {
            if (!CanSurvive(level, pos, state)) return;
            level.NeighborChanged(
                pos.Offset(state.GetValue(BlockStateProperties.FacingProperty).ToPrimitive().Opposite),
                changedBlock);
        }

        //PlayerWillDestroy removes the base without drops when breaking the piston head in creative, maps to vanilla playerWillDestroy
        //Without it the following removal hook would drop a piston from the base, and creative should drop nothing
        public override void PlayerWillDestroy(ServerLevel level, ServerPlayer player, BlockPos pos,
            BlockState state)
        {
            if (player.GameType != NacreCraft.Game.World.Level.GameType.Creative) return;
            var basePos = pos.Offset(state.GetValue(BlockStateProperties.FacingProperty).ToPrimitive().Opposite);
            if (IsFittingBase(state, level.GetBlockState(basePos)))
                level.BlockUpdateSink?.DestroyBlock(basePos, false, BlockUpdateFlags.UpdateLimitDefault);
        }

        //AffectNeighborsAfterRemoval the base must also drop when the piston head is broken, maps to vanilla affectNeighborsAfterRemoval
        public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
            bool movedByPiston)
        {
            var basePos = pos.Offset(state.GetValue(BlockStateProperties.FacingProperty).ToPrimitive().Opposite);
            if (IsFittingBase(state, level.GetBlockState(basePos)))
                level.BlockUpdateSink?.DestroyBlock(basePos, true, BlockUpdateFlags.UpdateLimitDefault);
        }

        //IsFittingBase the base is a matching piston, is extended and faces the right way, maps to vanilla isFittingBase
        private static bool IsFittingBase(BlockState armState, BlockState? potentialBase)
        {
            if (potentialBase is not { } baseState) return false;
            var expected = armState.GetValue(BlockStateProperties.PistonTypeProperty) == PistonType.normal
                ? "piston"
                : "sticky_piston";
            return baseState.Owner.Id.Path == expected
                && baseState.GetValue(BlockStateProperties.Extended)
                && baseState.GetValue(BlockStateProperties.FacingProperty)
                    == armState.GetValue(BlockStateProperties.FacingProperty);
        }
    }

    //SeaPickleBlock sea pickle, more pickles in a cell spread wider, four also sit one pixel higher
    public sealed class SeaPickleBlock : NamedBlock
    {
        private static readonly VoxelShape ShapeOne = NacreCraft.Registry.Block.Column(4.0, 0.0, 6.0);
        private static readonly VoxelShape ShapeTwo = NacreCraft.Registry.Block.Column(10.0, 0.0, 6.0);
        private static readonly VoxelShape ShapeThree = NacreCraft.Registry.Block.Column(12.0, 0.0, 6.0);
        private static readonly VoxelShape ShapeFour = NacreCraft.Registry.Block.Column(12.0, 0.0, 7.0);

        public SeaPickleBlock(string name) : base(name) { }

        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => state.GetValue(BlockStateProperties.Pickles) switch
            {
                2 => ShapeTwo,
                3 => ShapeThree,
                4 => ShapeFour,
                _ => ShapeOne,
            };
    }
}
