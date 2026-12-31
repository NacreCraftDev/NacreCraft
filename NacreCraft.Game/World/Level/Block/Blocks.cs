using System.Diagnostics;
using NacreCraft.Game.Core.Cauldron;
using NacreCraft.Logging;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Paletted;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.Block;

//Blocks built-in block constants, maps to vanilla net.minecraft.world.level.block.Blocks
//Registered into the BuiltInRegistries.BLOCK registry
//Real blocks are extended as needed, the rest use placeholder blocks to align with the vanilla registration order
//The network chunk palette uses global BlockState ids and the client expands them in vanilla order, so the state counts must match vanilla
public static partial class Blocks
{
    //AirBlock air block, invisible, non-colliding and does not attenuate light
    public sealed class AirBlock : BlockBehaviour
    {
        private readonly string _name;

        public AirBlock() : this("air") { }

        public AirBlock(string name) => _name = name;

        public override Identifier Id => Identifier.WithDefaultNamespace(_name);
        //Air does not occlude light, the occlusion shape is treated as empty
        public override bool CanOcclude => false;
        //Air has no shape, sky light passes straight through with 0 attenuation
        //The default implementation looks at the visual shape, but air's visual shape is not set separately here and would count as a full block, so this is explicitly corrected
        public override bool PropagatesSkylightDown(BlockState state) => true;
        //Air can be replaced by any placement
        public override bool CanBeReplaced => true;
        //Air satisfies isAir, the criterion surface rules use to detect empty columns
        public override bool IsAir => true;
        //Air does not take part in collisions
        public override bool HasCollision => false;
        public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
            => Shapes.Empty();
        public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
            CollisionContext context) => Shapes.Empty();
        public override VoxelShape GetOcclusionShape(BlockState state, BlockGetter level, BlockPos pos)
            => Shapes.Empty();
    }

    //StoneBlock stone block, a basic building material
    public sealed class StoneBlock : BlockBehaviour
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("stone");
        //Vanilla stone hardness 1.5 needs a pickaxe, 150 ticks bare-handed
        public override float DestroySpeed => 1.5f;
        public override bool RequiresCorrectToolForDrops => true;
        public override NacreCraft.Registry.MapColor MapColor => NacreCraft.Registry.MapColor.Stone;
    }

    //DirtBlock dirt block
    public sealed class DirtBlock : BlockBehaviour
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("dirt");
        //Vanilla dirt hardness 0.5, mineable bare-handed in 15 ticks
        public override float DestroySpeed => 0.5f;
        public override NacreCraft.Registry.MapColor MapColor => NacreCraft.Registry.MapColor.Dirt;
    }

    //GrassBlock grass block, spreads over dirt and supports bone meal, maps to vanilla GrassBlock
    public sealed class GrassBlock : SpreadingSnowyBlock, BonemealableBlock
    {
        public GrassBlock() : base("grass_block", "dirt")
        {
        }

        public override Identifier Id => Identifier.WithDefaultNamespace("grass_block");
        //Vanilla grass hardness 0.6, drops dirt
        public override float DestroySpeed => 0.6f;
        public override NacreCraft.Registry.MapColor MapColor => NacreCraft.Registry.MapColor.Grass;

        public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
            => level.GetBlockState(pos.Offset(Direction.Up)) is { IsAir: true }
                && pos.Y + 1 < level.MaxBuildHeight;

        public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

        public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        {
            var above = pos.Offset(Direction.Up);
            var grassState = Blocks.SHORT_GRASS.DefaultBlockState;
            for (var attempt = 0; attempt < 128; attempt++)
            {
                var testPos = above;
                var steps = 0;
                while (steps < attempt / 16)
                {
                    testPos = testPos.Offset(random.NextInt(3) - 1,
                        (random.NextInt(3) - 1) * random.NextInt(3) / 2,
                        random.NextInt(3) - 1);
                    var belowPos = testPos.Offset(Direction.Down);
                    var belowState = level.GetBlockState(belowPos);
                    var testState = level.GetBlockState(testPos);
                    var collisionGetter = level as BlockGetter ?? EmptyBlockGetter.Instance;
                    if (belowState is not { } belowBlock || belowBlock.Owner is not GrassBlock
                        || testState is not { } current
                        || current.Owner is not BlockBehaviour currentBehaviour
                        || currentBehaviour.IsCollisionShapeFullBlock(current, collisionGetter, testPos))
                        break;
                    steps++;
                }
                if (steps < attempt / 16) continue;
                if (level.GetBlockState(testPos) is not { } targetState) continue;
                if (targetState.IsAir && testPos.Y < level.MaxBuildHeight)
                {
                    if (grassState.Owner is BlockBehaviour behaviour && behaviour.CanSurvive(level, testPos, grassState))
                        level.SetBlock(testPos, grassState, 3);
                }
            }
        }

        public BonemealableBlock.Type GetType() => BonemealableBlock.Type.NeighborSpreader;
    }

    //WaterBlock water block, level 0-15, 16 states total, 0 is the source
    //The bidirectional mapping between level and fluid state is in LiquidBlock, only water's own block properties are here
    public sealed class WaterBlock : LiquidBlock
    {
        public WaterBlock() : base(Material.Fluids.Water) { }

        public override Identifier Id => Identifier.WithDefaultNamespace("water");
        public override NacreCraft.Registry.MapColor MapColor => NacreCraft.Registry.MapColor.Water;
        //Water does not occlude light and the occlusion shape is empty, but sky light still does not pass through, attenuation is 1 per block
        public override bool CanOcclude => false;
        //Water can be replaced by block placement, matching the vanilla fluid canBeReplaced semantics
        public override bool CanBeReplaced => true;
        //Fluids do not take part in collisions; walking into water slows you via fluid drag
        public override bool HasCollision => false;
    }

    //LavaBlock lava, level 0-15, 16 states total, 0 is the source
    public sealed class LavaBlock : LiquidBlock
    {
        public LavaBlock() : base(Material.Fluids.Lava) { }

        public override Identifier Id => Identifier.WithDefaultNamespace("lava");
        public override NacreCraft.Registry.MapColor MapColor => NacreCraft.Registry.MapColor.Fire;
        public override int LightEmission => 15;
        //Lava does not occlude light, attenuating 1 per block like water
        public override bool CanOcclude => false;
        //Fluids do not take part in collisions
        public override bool HasCollision => false;
    }

    //BedrockBlock bedrock hardness -1, unbreakable, maps to vanilla destroyTime(-1)
    public sealed class BedrockBlock : BlockBehaviour
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("bedrock");
        public override NacreCraft.Registry.MapColor MapColor => NacreCraft.Registry.MapColor.Stone;
        public override float DestroySpeed => -1f;
        public override bool RequiresCorrectToolForDrops => true;
    }

    //BlockSet wood and metal tiers shared by doors, trapdoors and fence gates, decides bare-handed opening and open/close sounds, maps to vanilla BlockSetType
    public enum BlockSet
    {
        Wood,
        Iron,
        Copper,
        Cherry,
        Bamboo,
        NetherWood,
    }

    //GenericBlock ordinary full cube block with no special behavior, maps to vanilla net.minecraft.world.level.block.Block
    //Carries only a registry name; properties, hardness hooks and instrument come from the embedded block table like every other block
    public sealed class GenericBlock : BlockBehaviour
    {
        private readonly string _name;

        public GenericBlock(string name) => _name = name;

        public override Identifier Id => Identifier.WithDefaultNamespace(_name);
    }

    //PlaceholderBlock generic full block definition kept for codec decoding and diagnostic fallbacks; registry slots use real classes or GenericBlock
    //Carries dummy properties to expand the same number of states as vanilla; until the real block is implemented it does not take part in world generation
    public sealed class PlaceholderBlock : BlockBehaviour
    {
        private readonly string _name;
        private readonly IDictionary<string, PropertyBase> _properties;

        public PlaceholderBlock(string name, params PropertyBase[] properties)
        {
            _name = name;
            _properties = properties.ToDictionary(p => p.Name);
        }

        public override Identifier Id => Identifier.WithDefaultNamespace(_name);
        public override IDictionary<string, PropertyBase> Properties => _properties;
    }

    public static readonly AirBlock AIR = new();
    public static readonly StoneBlock STONE = new();
    public static readonly DirtBlock DIRT = new();
    public static readonly GrassBlock GRASS_BLOCK = new();
    public static readonly WaterBlock WATER = new();
    public static readonly LavaBlock LAVA = new();
    public static readonly BedrockBlock BEDROCK = new();

    //Water's source fluid state, its block fallback is a water block with level=0
    //Must be deferred to first access; static field initialization would build the water block state before block registration and scramble the global state ids
    public static FluidState WaterFluidState => _waterFluidState ??= Material.Fluids.Water.DefaultFluidState;
    //Lava's source fluid state, its block fallback is a lava block with level=0
    public static FluidState LavaFluidState => _lavaFluidState ??= Material.Fluids.Lava.DefaultFluidState;

    private static FluidState? _waterFluidState;
    private static FluidState? _lavaFluidState;

    //CaveAir cave air, used for carver-excavated holes to distinguish it from surface air
    public static BlockBehaviour CaveAir => Lookup("cave_air");

    //Mycelium mycelium block; carving it out must recompute the top texture together with the dirt below
    public static BlockBehaviour Mycelium => Lookup("mycelium");

    //Cobweb cobweb block, placed by the weaving effect, maps to vanilla Blocks.COBWEB
    public static BlockBehaviour Cobweb => Lookup("cobweb");

    //Obsidian obsidian block, the nether portal frame material, maps to vanilla Blocks.OBSIDIAN
    public static BlockBehaviour Obsidian => Lookup("obsidian");

    //NetherPortal nether portal block, placed by the portal shape and forcer, maps to vanilla Blocks.NETHER_PORTAL
    public static BlockBehaviour NetherPortal => Lookup("nether_portal");

    //Cauldron empty cauldron block, maps to vanilla Blocks.CAULDRON
    public static BlockBehaviour Cauldron => Lookup("cauldron");

    //WaterCauldron water-filled layered cauldron, maps to vanilla Blocks.WATER_CAULDRON
    public static BlockBehaviour WaterCauldron => Lookup("water_cauldron");

    //LavaCauldron lava-filled cauldron, maps to vanilla Blocks.LAVA_CAULDRON
    public static BlockBehaviour LavaCauldron => Lookup("lava_cauldron");

    //PowderSnowCauldron powder snow layered cauldron, maps to vanilla Blocks.POWDER_SNOW_CAULDRON
    public static BlockBehaviour PowderSnowCauldron => Lookup("powder_snow_cauldron");

    //TRIAL_SPAWNER trial spawner block, maps to vanilla Blocks.TRIAL_SPAWNER
    public static TrialSpawnerBlock TRIAL_SPAWNER => (TrialSpawnerBlock)Lookup("trial_spawner");

    //VAULT vault block, maps to vanilla Blocks.VAULT
    public static VaultBlock VAULT => (VaultBlock)Lookup("vault");

    //Lookup returns a registered block by registry name, falls back to air before the block table has bootstrapped
    private static BlockBehaviour Lookup(string path)
        => BuiltInRegistries.BLOCK.GetValue(Identifier.WithDefaultNamespace(path)) as BlockBehaviour ?? AIR;

    //GetBlock public lookup by registry path for block behavior ports; returns air when absent
    public static BlockBehaviour GetBlock(string path) => Lookup(path);

    //GetState default state of the block with the given registry path; returns air state when absent
    public static BlockState GetState(string path) => Lookup(path).DefaultBlockState;

    //TryGetBlock returns whether a block with that registry path exists and is not air
    public static bool TryGetBlock(string path, out BlockBehaviour block)
    {
        var found = BuiltInRegistries.BLOCK.GetValue(Identifier.WithDefaultNamespace(path)) as BlockBehaviour;
        block = found ?? AIR;
        return found is not null && !found.IsAir;
    }

    //Bootstrap registers all blocks in vanilla order
    //Both the order and each block's state count align with vanilla 26.2, the client decodes the palette with the same global BlockState ids
    //The implemented ones use real classes, the rest become placeholder blocks from the embedded block table, see BlockTable
    private static bool _bootstrapped;

    public static void Bootstrap()
    {
        //Repeated calls are idempotent so callers such as Items.Bootstrap can ensure blocks exist regardless of startup order
        if (_bootstrapped) return;
        _bootstrapped = true;
        var real = new Dictionary<string, BlockBehaviour>(StringComparer.Ordinal)
        {
            ["air"] = AIR,
            ["stone"] = STONE,
            ["dirt"] = DIRT,
            ["grass_block"] = GRASS_BLOCK,
            ["water"] = WATER,
            ["lava"] = LAVA,
            ["bedrock"] = BEDROCK,
            ["powder_snow"] = new PowderSnowBlock("powder_snow"),
            ["cauldron"] = new CauldronBlock("cauldron"),
            ["water_cauldron"] = new LayeredCauldronBlock("water_cauldron", CauldronInteractions.WATER),
            ["lava_cauldron"] = new LavaCauldronBlock("lava_cauldron"),
            ["powder_snow_cauldron"] = new LayeredCauldronBlock("powder_snow_cauldron", CauldronInteractions.POWDER_SNOW)
        };
        //Redstone components are numerous and registered in a separate table, see Blocks.Redstone.cs
        RegisterRedstone(real);
        //Piston family, see Blocks.Piston.cs
        RegisterPiston(real);
        //Dispenser and dropper, see Blocks.Dispenser.cs
        RegisterDispenser(real);
        //Command blocks, see Blocks.CommandBlock.cs
        RegisterCommandBlocks(real);
        //Structure block and jigsaw, see Blocks.StructureBlock.cs and Blocks.Jigsaw.cs
        RegisterStructureBlock(real);
        RegisterJigsaw(real);
        //Test block, see TestBlock.cs
        RegisterTestBlock(real);
        //TNT, see Blocks.Tnt.cs
        RegisterTnt(real);
        //Sculk family, see Blocks.Sculk.cs
        RegisterSculk(real);
        //Tripwire hooks and tripwire, see Blocks.Tripwire.cs
        RegisterTripwire(real);
        //Note block, see Blocks.NoteBlock.cs
        RegisterNoteBlock(real);
        //The four rail types, see Blocks.Rail.cs
        RegisterRails(real);
        //Trapdoors, see Blocks.TrapDoor.cs
        RegisterTrapDoors(real);
        //Fence gates, see Blocks.FenceGate.cs
        RegisterFenceGates(real);
        //Doors, see Blocks.Door.cs
        RegisterDoors(real);
        //Vegetation blocks, see Blocks.Vegetation.cs
        RegisterVegetation(real);
        //Crop blocks, see Blocks.Crops.cs
        RegisterCrops(real);
        //Slab blocks, see Blocks.Slabs.cs
        RegisterSlabs(real);
        //Decoration and functional blocks, see Blocks.Decoration.cs
        RegisterDecoration(real);
        //Container blocks, see Blocks.Containers.cs
        RegisterContainers(real);
        //Crafting blocks, see Blocks.Crafting.cs
        RegisterCrafting(real);
        //Smelting blocks, see Blocks.Furnace.cs
        RegisterFurnaces(real);
        //First block-Types batch, see Blocks.TypesWave1.cs
        RegisterTypesWave1(real);
        //Priority 2 falling/landing, lightning, cauldron drip and copper families, see Blocks.Priority2.cs
        RegisterTypesPriority2(real);
        //Remaining real Types block classes and generic cubes, see Blocks.TypesWave2.cs
        RegisterTypesWave2(real);
        //EndGatewayBlock, see Blocks.EndGateway.cs
        RegisterEndGateway(real);
        //The extension sections of the table carry the default state overrides from vanilla registerDefaultState, the placement facing category and light occlusion
        //Real block classes are injected too, so placeholders and implementations do not end up with two different sets of default states
        //Block registration is the largest startup step; split its budget into table parsing, property application,
        //state building, registry writes and palette registration
        var watch = Stopwatch.StartNew();
        var all = BlockTable.Load().ToList();
        var tableMs = watch.ElapsedMilliseconds;
        long applyTicks = 0, stateTicks = 0, registryTicks = 0, factoryTicks = 0;
        foreach (var (id, properties, defaults, placement, canOcclude, pushReaction, conductor, explosionResistance)
            in all)
        {
            var applyStart = Stopwatch.GetTimestamp();
            var block = real.TryGetValue(id.Path, out var implemented)
                ? implemented
                : new GenericBlock(id.Path);
            block.ApplyTableProperties(properties);
            block.ApplyTableDefaults(defaults);
            block.ApplyTablePlacement(PlacementKindExtensions.ParsePlacementKind(placement));
            block.ApplyTableOcclusion(canOcclude);
            block.ApplyTablePushReaction(pushReaction ?? NacreCraft.Registry.Enums.PushReaction.normal);
            block.ApplyTableRedstoneConductor(conductor);
            block.ApplyTableExplosionResistance(explosionResistance);
            //Note block base instrument table, see BlockInstruments
            block.ApplyInstrument(BlockInstruments.Lookup(id.Path));
            applyTicks += Stopwatch.GetTimestamp() - applyStart;

            //Accessing DefaultBlockState triggers BlockStateDefinition building
            var stateStart = Stopwatch.GetTimestamp();
            _ = block.DefaultBlockState;
            var registryStart = Stopwatch.GetTimestamp();
            Registry<NacreCraft.Registry.Block>.Register(BuiltInRegistries.BLOCK, block.Id, block);
            var factoryStart = Stopwatch.GetTimestamp();
            //Synced into the container factory; the chunk save codec depends on the default block, saving a chunk would throw without registration
            PalettedContainerFactory.Default.RegisterBlock(block);
            var end = Stopwatch.GetTimestamp();
            stateTicks += registryStart - stateStart;
            registryTicks += factoryStart - registryStart;
            factoryTicks += end - factoryStart;
        }

        //Resolve the flammable block table now that every block is registered
        FireBlock.BootStrap();

        static double ToMs(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;
        Log.DebugInfo($"[blocks] table={tableMs}ms apply={(long)ToMs(applyTicks)}ms states={(long)ToMs(stateTicks)}ms "
                 + $"register={(long)ToMs(registryTicks)}ms factory={(long)ToMs(factoryTicks)}ms count={all.Count}");
    }
}
