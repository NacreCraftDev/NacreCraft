using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Level.Block;

//BlockEntityTypes block entity type registration, maps to vanilla net.minecraft.world.level.block.entity.BlockEntityTypes
//Registered into the BuiltInRegistries.BLOCK_ENTITY_TYPE registry
//RawId taken from the static field declaration order of vanilla BlockEntityTypes (counting from furnace); the client dispatches by index so it cannot be renumbered
//Currently only the comparator has a block entity here, more are added as containers and other blocks land
public static class BlockEntityTypes
{
    //FurnaceType furnace type, index 0 for furnace in vanilla BlockEntityTypes
    public sealed class FurnaceType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("furnace");
        public override int RawId => 0;
        public override BlockEntity Create(BlockPos pos) => new FurnaceBlockEntity(pos);
    }

    //DispenserType dispenser type, index 5 for dispenser in vanilla BlockEntityTypes
    public sealed class DispenserType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("dispenser");
        public override int RawId => 5;
        public override BlockEntity Create(BlockPos pos) => new DispenserBlockEntity(pos);
    }

    //DropperType dropper type, index 6 for dropper in vanilla BlockEntityTypes
    public sealed class DropperType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("dropper");
        public override int RawId => 6;
        public override BlockEntity Create(BlockPos pos) => new DropperBlockEntity(pos);
    }

    //ComparatorType comparator type, index 19 for comparator in vanilla BlockEntityTypes
    public sealed class ComparatorType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("comparator");
        public override int RawId => 19;
        public override BlockEntity Create(BlockPos pos) => new ComparatorBlockEntity(pos);
    }

    //CommandBlockType command block type, index 23 in vanilla BlockEntityTypes declaration order
    public sealed class CommandBlockType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("command_block");
        public override int RawId => 23;
        public override BlockEntity Create(BlockPos pos) => new CommandBlockEntity(pos);
    }

    //StructureBlockType structure block type, index 21 in vanilla BlockEntityTypes declaration order
    public sealed class StructureBlockType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("structure_block");
        public override int RawId => 21;
        public override BlockEntity Create(BlockPos pos) => new StructureBlockEntity(pos, default);
    }

    //JigsawType jigsaw type, index 31 in vanilla BlockEntityTypes declaration order
    public sealed class JigsawType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("jigsaw");
        public override int RawId => 31;
        public override BlockEntity Create(BlockPos pos) => new JigsawBlockEntity(pos);
    }

    //PistonMovingType moving piston type, index 11 for piston in vanilla BlockEntityTypes
    public sealed class PistonMovingType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("piston");
        public override int RawId => 11;
        public override BlockEntity Create(BlockPos pos) => new Piston.PistonMovingBlockEntity(pos);
    }

    //ChestType chest type, index 1 for chest in vanilla BlockEntityTypes
    public sealed class ChestType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("chest");
        public override int RawId => 1;
        public override BlockEntity Create(BlockPos pos) => new ChestBlockEntity(pos);
    }

    //TrappedChestType trapped chest type, index 2 for trapped_chest in vanilla BlockEntityTypes
    public sealed class TrappedChestType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("trapped_chest");
        public override int RawId => 2;
        public override BlockEntity Create(BlockPos pos) => new TrappedChestBlockEntity(pos);
    }

    //EnderChestType ender chest type, index 3 for ender_chest in vanilla BlockEntityTypes
    public sealed class EnderChestType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("ender_chest");
        public override int RawId => 3;
        public override BlockEntity Create(BlockPos pos) => new EnderChestBlockEntity(pos);
    }

    //JukeboxType jukebox type, index 4 for jukebox in vanilla BlockEntityTypes
    public sealed class JukeboxType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("jukebox");
        public override int RawId => 4;
        public override BlockEntity Create(BlockPos pos) => new JukeboxBlockEntity(pos);
    }

    //SpawnerType mob spawner type, index 9 in vanilla BlockEntityTypes declaration order
    public sealed class SpawnerType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("mob_spawner");
        public override int RawId => 9;
        public override BlockEntity Create(BlockPos pos) => new SpawnerBlockEntity(pos);
    }

    //BrewingStandType brewing stand type, index 12 in vanilla BlockEntityTypes declaration order
    public sealed class BrewingStandType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("brewing_stand");
        public override int RawId => 12;
        public override BlockEntity Create(BlockPos pos) => new BrewingStandBlockEntity(pos);
    }

    //EnchantingTableType enchanting table type, index 13 in vanilla BlockEntityTypes declaration order
    public sealed class EnchantingTableType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("enchanting_table");
        public override int RawId => 13;
        public override BlockEntity Create(BlockPos pos) => new EnchantingTableBlockEntity(pos);
    }

    //DaylightDetectorType daylight detector type, index 17 in vanilla BlockEntityTypes declaration order
    public sealed class DaylightDetectorType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("daylight_detector");
        public override int RawId => 17;
        public override BlockEntity Create(BlockPos pos) => new DaylightDetectorBlockEntity(pos);
    }

    //ConduitType conduit type, index 25 in vanilla BlockEntityTypes declaration order
    public sealed class ConduitType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("conduit");
        public override int RawId => 25;
        public override BlockEntity Create(BlockPos pos) => new ConduitBlockEntity(pos);
    }

    //CalibratedSculkSensorType calibrated sculk sensor type, index 35 in vanilla BlockEntityTypes declaration order
    public sealed class CalibratedSculkSensorType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("calibrated_sculk_sensor");
        public override int RawId => 35;
        public override BlockEntity Create(BlockPos pos) => new CalibratedSculkSensorBlockEntity(pos);
    }

    //DecoratedPotType decorated pot type, index 41 in vanilla BlockEntityTypes declaration order
    public sealed class DecoratedPotType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("decorated_pot");
        public override int RawId => 41;
        public override BlockEntity Create(BlockPos pos) => new DecoratedPotBlockEntity(pos);
    }

    //BellType bell type, index 30 in vanilla BlockEntityTypes declaration order
    public sealed class BellType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("bell");
        public override int RawId => 30;
        public override BlockEntity Create(BlockPos pos) => new BellBlockEntity(pos);
    }

    //BeehiveType beehive type, index 33 in vanilla BlockEntityTypes declaration order
    public sealed class BeehiveType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("beehive");
        public override int RawId => 33;
        public override BlockEntity Create(BlockPos pos) => new BeehiveBlockEntity(pos);
    }

    //CreakingHeartType creaking heart type, index 10 in vanilla BlockEntityTypes declaration order
    public sealed class CreakingHeartType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("creaking_heart");
        public override int RawId => 10;
        public override BlockEntity Create(BlockPos pos) => new CreakingHeartBlockEntity(pos);
    }

    //BarrelType barrel type, index 26 for barrel in vanilla BlockEntityTypes
    public sealed class BarrelType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("barrel");
        public override int RawId => 26;
        public override BlockEntity Create(BlockPos pos) => new BarrelBlockEntity(pos);
    }

    //SmokerType smoker type, index 27 for smoker in vanilla BlockEntityTypes
    public sealed class SmokerType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("smoker");
        public override int RawId => 27;
        public override BlockEntity Create(BlockPos pos) => new SmokerBlockEntity(pos);
    }

    //BlastFurnaceType blast furnace type, index 28 for blast_furnace in vanilla BlockEntityTypes
    public sealed class BlastFurnaceType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("blast_furnace");
        public override int RawId => 28;
        public override BlockEntity Create(BlockPos pos) => new BlastFurnaceBlockEntity(pos);
    }

    //CampfireType campfire type, index 32 for campfire in vanilla BlockEntityTypes
    public sealed class CampfireType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("campfire");
        public override int RawId => 32;
        public override BlockEntity Create(BlockPos pos) => new CampfireBlockEntity(pos);
    }

    //HopperType hopper type, index 18 for hopper in vanilla BlockEntityTypes
    public sealed class HopperType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("hopper");
        public override int RawId => 18;
        public override BlockEntity Create(BlockPos pos) => new HopperBlockEntity(pos);
    }

    //ShulkerBoxType shulker box type, index 24 for shulker_box in vanilla BlockEntityTypes
    public sealed class ShulkerBoxType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("shulker_box");
        public override int RawId => 24;
        public override BlockEntity Create(BlockPos pos) => new ShulkerBoxBlockEntity(pos);
    }

    //LecternType lectern type, index 29 for lectern in vanilla BlockEntityTypes
    public sealed class LecternType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("lectern");
        public override int RawId => 29;
        public override BlockEntity Create(BlockPos pos) => new LecternBlockEntity(pos);
    }

    //ChiseledBookShelfType chiseled bookshelf type, index 38 in vanilla BlockEntityTypes declaration order
    public sealed class ChiseledBookShelfType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("chiseled_bookshelf");
        public override int RawId => 38;
        public override BlockEntity Create(BlockPos pos) => new ChiseledBookShelfBlockEntity(pos);
    }

    //ShelfType shelf type, index 39 in vanilla BlockEntityTypes declaration order
    public sealed class ShelfType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("shelf");
        public override int RawId => 39;
        public override BlockEntity Create(BlockPos pos) => new ShelfBlockEntity(pos);
    }

    public static readonly FurnaceType FURNACE = new();

    public static readonly ComparatorType COMPARATOR = new();

    public static readonly CommandBlockType COMMAND_BLOCK = new();

    public static readonly StructureBlockType STRUCTURE_BLOCK = new();

    public static readonly JigsawType JIGSAW = new();

    public static readonly ChestType CHEST = new();

    public static readonly TrappedChestType TRAPPED_CHEST = new();

    public static readonly EnderChestType ENDER_CHEST = new();

    public static readonly JukeboxType JUKEBOX = new();

    public static readonly BrewingStandType BREWING_STAND = new();

    public static readonly EnchantingTableType ENCHANTING_TABLE = new();

    public static readonly DaylightDetectorType DAYLIGHT_DETECTOR = new();

    public static readonly ConduitType CONDUIT = new();

    public static readonly CalibratedSculkSensorType CALIBRATED_SCULK_SENSOR = new();

    public static readonly DecoratedPotType DECORATED_POT = new();

    public static readonly SpawnerType SPAWNER = new();

    public static readonly CreakingHeartType CREAKING_HEART = new();

    public static readonly BellType BELL = new();

    public static readonly BeehiveType BEEHIVE = new();

    public static readonly BarrelType BARREL = new();

    public static readonly SmokerType SMOKER = new();

    public static readonly BlastFurnaceType BLAST_FURNACE = new();

    public static readonly CampfireType CAMPFIRE = new();

    public static readonly HopperType HOPPER = new();

    public static readonly ShulkerBoxType SHULKER_BOX = new();

    public static readonly LecternType LECTERN = new();

    public static readonly ChiseledBookShelfType CHISELED_BOOKSHELF = new();

    public static readonly ShelfType SHELF = new();

    public static readonly PistonMovingType PISTON = new();

    public static readonly DispenserType DISPENSER = new();

    public static readonly DropperType DROPPER = new();

    //EndPortalType end portal block entity type, index 14 in vanilla BlockEntityTypes declaration order
    public sealed class EndPortalType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("end_portal");
        public override int RawId => 14;
        public override BlockEntity Create(BlockPos pos) => new TheEndPortalBlockEntity(pos);
    }

    //EndGatewayType end gateway block entity type, index 22 in vanilla BlockEntityTypes declaration order
    public sealed class EndGatewayType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("end_gateway");
        public override int RawId => 22;
        public override BlockEntity Create(BlockPos pos) => new TheEndGatewayBlockEntity(pos);
    }

    public static readonly EndPortalType END_PORTAL = new();

    public static readonly EndGatewayType END_GATEWAY = new();

    //SculkSensorType sculk sensor block entity type, maps to vanilla BlockEntityTypes.SCULK_SENSOR
    public sealed class SculkSensorType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("sculk_sensor");
        public override int RawId => 34;
        public override BlockEntity Create(BlockPos pos) => new SculkSensorBlockEntity(pos);
    }

    public static readonly SculkSensorType SCULK_SENSOR = new();

    //SculkCatalystType sculk catalyst block entity type, maps to vanilla BlockEntityTypes.SCULK_CATALYST
    public sealed class SculkCatalystType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("sculk_catalyst");
        public override int RawId => 36;
        public override BlockEntity Create(BlockPos pos) => new SculkCatalystBlockEntity(pos);
    }

    //SculkShriekerType sculk shrieker block entity type, maps to vanilla BlockEntityTypes.SCULK_SHRIEKER
    public sealed class SculkShriekerType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("sculk_shrieker");
        public override int RawId => 37;
        public override BlockEntity Create(BlockPos pos) => new SculkShriekerBlockEntity(pos);
    }

    public static readonly SculkCatalystType SCULK_CATALYST = new();

    public static readonly SculkShriekerType SCULK_SHRIEKER = new();

    //BrushableType brushable suspicious block type, index 40 in vanilla BlockEntityTypes declaration order
    public sealed class BrushableType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("brushable_block");
        public override int RawId => 40;
        public override BlockEntity Create(BlockPos pos) => new BrushableBlockEntity(pos);
    }

    //CrafterType crafter block entity type, index 42 in vanilla BlockEntityTypes declaration order
    public static readonly CrafterBlockEntityType CRAFTER = new();
    public static readonly BrushableType BRUSHABLE_BLOCK = new();


    //BeaconType beacon block entity type, index 15 in vanilla BlockEntityTypes declaration order
    public sealed class BeaconType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("beacon");
        public override int RawId => 15;
        public override BlockEntity Create(BlockPos pos) => new BeaconBlockEntity(pos);
    }

    public static readonly BeaconType BEACON = new();

    //SignType / HangingSignType block entity types, indices 7 and 8 in vanilla declaration order
    public static readonly SignBlock.SignEntityType SIGN = SignBlock.SignEntityType.Instance;
    public static readonly SignBlock.HangingSignEntityType HANGING_SIGN = SignBlock.HangingSignEntityType.Instance;

    //Banner / Skull block entity types sharing the instances owned by their abstract block bases, indices 20 and 16
    public static readonly AbstractBannerBlock.BannerEntityType BANNER = AbstractBannerBlock.BannerEntityType.Instance;
    public static readonly AbstractSkullBlock.SkullEntityType SKULL = AbstractSkullBlock.SkullEntityType.Instance;

    //TrialSpawnerType trial spawner block entity type, index 43 in vanilla declaration order
    public sealed class TrialSpawnerType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("trial_spawner");
        public override int RawId => 43;
        public override BlockEntity Create(BlockPos pos) => new TrialSpawnerBlockEntity(pos);
    }

    //VaultType vault block entity type, index 44 in vanilla declaration order
    public sealed class VaultType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("vault");
        public override int RawId => 44;
        public override BlockEntity Create(BlockPos pos) => new VaultBlockEntity(pos);
    }

    public static readonly TrialSpawnerType TRIAL_SPAWNER = new();
    public static readonly VaultType VAULT = new();

    //TestBlockType test block entity type, index 45 in vanilla BlockEntityTypes declaration order
    public sealed class TestBlockType : BlockEntityType
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("test_block");
        public override int RawId => 45;
        public override BlockEntity Create(BlockPos pos) => new TestBlockEntity(pos, Blocks.TEST_BLOCK.DefaultBlockState);
    }

    public static readonly TestBlockType TEST_BLOCK = new();

    //ByRawId reverse map from network index, used by sync packet decoding and client dispatch
    private static readonly Dictionary<int, BlockEntityType> ByRawId = new();

    //KeyToType reverse map from registry key, used to restore the save id field
    private static readonly Dictionary<string, BlockEntityType> KeyToType = new();

    //Bootstrap registers all built-in block entity types, must be called before the registry is frozen
    public static void Bootstrap()
    {
        Register(FURNACE);
        Register(COMPARATOR);
        Register(COMMAND_BLOCK);
        Register(STRUCTURE_BLOCK);
        Register(JIGSAW);
        Register(CHEST);
        Register(TRAPPED_CHEST);
        Register(ENDER_CHEST);
        Register(JUKEBOX);
        Register(SPAWNER);
        Register(CREAKING_HEART);
        Register(BREWING_STAND);
        Register(ENCHANTING_TABLE);
        Register(DAYLIGHT_DETECTOR);
        Register(CONDUIT);
        Register(CALIBRATED_SCULK_SENSOR);
        Register(DECORATED_POT);
        Register(BELL);
        Register(BEEHIVE);
        Register(BARREL);
        Register(SMOKER);
        Register(BLAST_FURNACE);
        Register(CAMPFIRE);
        Register(HOPPER);
        Register(SHULKER_BOX);
        Register(LECTERN);
        Register(CHISELED_BOOKSHELF);
        Register(SHELF);
        Register(PISTON);
        Register(DISPENSER);
        Register(DROPPER);
        Register(END_PORTAL);
        Register(END_GATEWAY);
        Register(SCULK_SENSOR);
        Register(SCULK_CATALYST);
        Register(SCULK_SHRIEKER);
        Register(CRAFTER);
        Register(BRUSHABLE_BLOCK);
        Register(TRIAL_SPAWNER);
        Register(VAULT);
        Register(BEACON);
        Register(SIGN);
        Register(HANGING_SIGN);
        Register(BANNER);
        Register(SKULL);
        Register(TEST_BLOCK);
    }

    //ById returns a type by network index, null when unregistered
    public static BlockEntityType? ById(int rawId)
        => ByRawId.TryGetValue(rawId, out var type) ? type : null;

    //ByKey returns a type by registry key, null when unregistered
    public static BlockEntityType? ByKey(string key)
        => KeyToType.TryGetValue(key, out var type) ? type : null;

    //Load restores a block entity from a save tag
    //Returns null when the id is missing or unregistered, the caller decides whether to skip or error
    public static BlockEntity? Load(CompoundTag tag)
    {
        if (tag.GetString("id")?.Value is not { } key) return null;
        if (!KeyToType.TryGetValue(key, out var type)) return null;
        var pos = new BlockPos(tag.GetIntOr("x", 0), tag.GetIntOr("y", 0), tag.GetIntOr("z", 0));
        var entity = type.Create(pos);
        entity.LoadWithComponents(tag);
        return entity;
    }

    //Register writes the registry and records both reverse maps
    private static void Register(BlockEntityType type)
    {
        Registry<BlockEntityType<object>>.Register(BuiltInRegistries.BLOCK_ENTITY_TYPE, type.Id, type);
        ByRawId[type.RawId] = type;
        KeyToType[type.Id.ToString()] = type;
    }
}
