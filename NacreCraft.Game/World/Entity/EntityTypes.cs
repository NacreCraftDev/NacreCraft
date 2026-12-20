using NacreCraft.Game.World.Entity.Animal.Chicken;
using NacreCraft.Game.World.Entity.Animal.Cow;
using NacreCraft.Game.World.Entity.Animal.Equine;
using NacreCraft.Game.World.Entity.Animal.Pig;
using NacreCraft.Game.World.Entity.Animal.PolarBear;
using NacreCraft.Game.World.Entity.Animal.Sheep;
using NacreCraft.Game.World.Entity.Animal.Squid;
using NacreCraft.Game.World.Entity.Monster;
using NacreCraft.Game.World.Entity.Monster.Illager;
using NacreCraft.Game.World.Entity.Monster.Skeleton;
using NacreCraft.Game.World.Entity.Monster.Spider;
using NacreCraft.Game.World.Entity.Monster.Zombie;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Entity;

//EntityTypes built-in entity type constants, maps to vanilla net.minecraft.world.entity.EntityTypes
//Registered into the BuiltInRegistries.ENTITY_TYPE registry
//A simplified version with only a few sample entities (pig/cow/chicken/zombie/player) to validate the registration framework; vanilla has 158 types and NC extends as needed
//RawId taken from the registration order in vanilla EntityTypes.java; the client resolves AddEntity packets by this index so it cannot be renumbered
//Note BuiltInRegistries.ENTITY_TYPE is a weakly typed EntityType<object> registry
//The object type parameter carries different concrete Entity subclasses, matching vanilla's type erasure
public static class EntityTypes
{
    //MonsterEntityType reusable type descriptor for the remaining monster package entries
    public sealed class MonsterEntityType : EntityType<object>
    {
        private readonly Identifier _id;
        private readonly int _rawId;
        private readonly float _width;
        private readonly float _height;
        private readonly int _trackingRange;

        public MonsterEntityType(string id, int rawId, float width, float height, int trackingRange = 10)
        {
            _id = Identifier.WithDefaultNamespace(id);
            _rawId = rawId;
            _width = width;
            _height = height;
            _trackingRange = trackingRange;
        }

        public override Identifier Id => _id;
        public override int RawId => _rawId;
        public override float Width => _width;
        public override float Height => _height;
        public override int TrackingRangeChunks => _trackingRange;
        public override MobCategory MobCategory => MobCategory.Monster;
    }

    //BatType bat type, maps to vanilla EntityTypes.BAT
    public sealed class BatType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("bat");
        public override int RawId => 10;
        //Bat is tracked at five chunks, maps to vanilla clientTrackingRange(5)
        public override int TrackingRangeChunks => 5;
        //Vanilla bat box 0.5 x 0.9 with eye height 0.45
        public override float Width => 0.5f;
        public override float Height => 0.9f;
        public override MobCategory MobCategory => MobCategory.Ambient;
    }

    //PigType pig type
    public sealed class PigType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("pig");
        public override int RawId => 100;
        //Vanilla pig box 0.9 square
        public override float Width => 0.9f;
        public override float Height => 0.9f;
        public override MobCategory MobCategory => MobCategory.Creature;
    }

    //CowType cow type
    public sealed class CowType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("cow");
        public override int RawId => 30;
        //Vanilla cow box 0.9 x 1.4
        public override float Width => 0.9f;
        public override float Height => 1.4f;
        public override MobCategory MobCategory => MobCategory.Creature;
    }

    //MooshroomType mooshroom type, maps to vanilla EntityTypes.MOOSHROOM
    public sealed class MooshroomType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("mooshroom");
        public override int RawId => 86;
        public override float Width => 0.9f;
        public override float Height => 1.4f;
        public override MobCategory MobCategory => MobCategory.Creature;
    }

    //ChickenType chicken type
    public sealed class ChickenType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("chicken");
        public override int RawId => 26;
        //Vanilla chicken box 0.4 x 0.7
        public override float Width => 0.4f;
        public override float Height => 0.7f;
        public override MobCategory MobCategory => MobCategory.Creature;
    }

    //SheepType sheep type, maps to vanilla EntityTypes.SHEEP
    public sealed class SheepType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("sheep");
        public override int RawId => 111;
        //Vanilla sheep box 0.9 x 1.3
        public override float Width => 0.9f;
        public override float Height => 1.3f;
        public override MobCategory MobCategory => MobCategory.Creature;
    }

    //SquidType squid type, maps to vanilla EntityTypes.SQUID
    public sealed class SquidType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("squid");
        public override int RawId => 127;
        public override int TrackingRangeChunks => 8;
        public override float Width => 0.8f;
        public override float Height => 0.8f;
        public override MobCategory MobCategory => MobCategory.WaterCreature;
    }

    //GlowSquidType glow squid type, maps to vanilla EntityTypes.GLOW_SQUID
    public sealed class GlowSquidType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("glow_squid");
        public override int RawId => 61;
        public override float Width => 0.8f;
        public override float Height => 0.8f;
        public override MobCategory MobCategory => MobCategory.UndergroundWaterCreature;
    }

    //PolarBearType polar bear type, maps to vanilla EntityTypes.POLAR_BEAR
    public sealed class PolarBearType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("polar_bear");
        public override int RawId => 104;
        public override float Width => 1.4f;
        public override float Height => 1.4f;
        public override MobCategory MobCategory => MobCategory.Creature;
    }

    //SpiderType spider type, maps to vanilla EntityTypes.SPIDER
    public sealed class SpiderType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("spider");
        public override int RawId => 124;
        public override int TrackingRangeChunks => 8;
        public override float Width => 1.4f;
        public override float Height => 0.9f;
        public override MobCategory MobCategory => MobCategory.Monster;
    }

    //CaveSpiderType cave spider type, maps to vanilla EntityTypes.CAVE_SPIDER
    public sealed class CaveSpiderType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("cave_spider");
        public override int RawId => 22;
        public override int TrackingRangeChunks => 8;
        public override float Width => 0.7f;
        public override float Height => 0.5f;
        public override MobCategory MobCategory => MobCategory.Monster;
    }

    //EndermiteType endermite type, maps to vanilla EntityTypes.ENDERMITE
    public sealed class EndermiteType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("endermite");
        public override int RawId => 42;
        public override int TrackingRangeChunks => 8;
        public override float Width => 0.4f;
        public override float Height => 0.3f;
        public override MobCategory MobCategory => MobCategory.Monster;
    }

    //ZombieType zombie type
    public sealed class ZombieType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("zombie");
        public override int RawId => 151;
        public override int TrackingRangeChunks => 8;
        public override float Width => 0.6f;
        public override float Height => 1.95f;
        public override MobCategory MobCategory => MobCategory.Monster;
    }

    //HuskType husk type, maps to vanilla EntityTypes.HUSK
    public sealed class HuskType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("husk");
        public override int RawId => 67;
        public override int TrackingRangeChunks => 8;
        public override float Width => 0.6f;
        public override float Height => 1.95f;
        public override MobCategory MobCategory => MobCategory.Monster;
    }

    //DrownedType drowned type, maps to vanilla EntityTypes.DROWNED
    public sealed class DrownedType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("drowned");
        public override int RawId => 38;
        public override int TrackingRangeChunks => 8;
        public override float Width => 0.6f;
        public override float Height => 1.95f;
        public override MobCategory MobCategory => MobCategory.Monster;
    }

    //VillagerEntityType villager type, maps to vanilla EntityTypes.VILLAGER
    public sealed class VillagerEntityType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("villager");
        public override int RawId => 140;
        public override float Width => 0.6f;
        public override float Height => 1.95f;
        public override MobCategory MobCategory => MobCategory.Misc;
    }

    //WanderingTraderEntityType wandering trader type, maps to vanilla EntityTypes.WANDERING_TRADER
    public sealed class WanderingTraderEntityType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("wandering_trader");
        public override int RawId => 142;
        public override float Width => 0.6f;
        public override float Height => 1.95f;
        public override MobCategory MobCategory => MobCategory.Creature;
    }

    //TraderLlamaType trader llama type, maps to vanilla EntityTypes.TRADER_LLAMA
    public sealed class TraderLlamaType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("trader_llama");
        public override int RawId => 143;
        public override int TrackingRangeChunks => 10;
        public override float Width => 0.9f;
        public override float Height => 1.87f;
        public override MobCategory MobCategory => MobCategory.Creature;
    }

    //ZombieVillagerType zombie villager type, maps to vanilla EntityTypes.ZOMBIE_VILLAGER
    public sealed class ZombieVillagerType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("zombie_villager");
        public override int RawId => 154;
        public override int TrackingRangeChunks => 8;
        public override float Width => 0.6f;
        public override float Height => 1.95f;
        public override MobCategory MobCategory => MobCategory.Monster;
    }

    //ZombifiedPiglinType zombified piglin type, maps to vanilla EntityTypes.ZOMBIFIED_PIGLIN
    public sealed class ZombifiedPiglinType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("zombified_piglin");
        public override int RawId => 155;
        public override int TrackingRangeChunks => 8;
        public override float Width => 0.6f;
        public override float Height => 1.95f;
        public override MobCategory MobCategory => MobCategory.Monster;
    }

    //CreeperType creeper type, maps to vanilla EntityTypes.CREEPER
    public sealed class CreeperType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("creeper");
        public override int RawId => 32;
        public override int TrackingRangeChunks => 8;
        public override float Width => 0.6f;
        public override float Height => 1.7f;
        public override MobCategory MobCategory => MobCategory.Monster;
    }

    //SkeletonType skeleton type, maps to vanilla EntityTypes.SKELETON
    public sealed class SkeletonType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("skeleton");
        public override int RawId => 115;
        public override int TrackingRangeChunks => 8;
        public override float Width => 0.6f;
        public override float Height => 1.99f;
        public override MobCategory MobCategory => MobCategory.Monster;
    }

    //StrayType stray type, maps to vanilla EntityTypes.STRAY
    public sealed class StrayType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("stray");
        public override int RawId => 128;
        public override int TrackingRangeChunks => 8;
        public override float Width => 0.6f;
        public override float Height => 1.99f;
        public override MobCategory MobCategory => MobCategory.Monster;
    }

    //BoggedType bogged type, maps to vanilla EntityTypes.BOGGED
    public sealed class BoggedType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("bogged");
        public override int RawId => 16;
        public override int TrackingRangeChunks => 8;
        public override float Width => 0.6f;
        public override float Height => 1.99f;
        public override MobCategory MobCategory => MobCategory.Monster;
    }

    //ParchedType parched type, maps to vanilla EntityTypes.PARCHED
    public sealed class ParchedType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("parched");
        public override int RawId => 97;
        public override int TrackingRangeChunks => 8;
        public override float Width => 0.6f;
        public override float Height => 1.99f;
        public override MobCategory MobCategory => MobCategory.Monster;
    }

    //WitherSkeletonType wither skeleton type, maps to vanilla EntityTypes.WITHER_SKELETON
    public sealed class WitherSkeletonType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("wither_skeleton");
        public override int RawId => 147;
        public override int TrackingRangeChunks => 8;
        public override float Width => 0.7f;
        public override float Height => 2.4f;
        public override MobCategory MobCategory => MobCategory.Monster;
    }

    //LightningBoltType lightning bolt type, maps to vanilla EntityTypes.LIGHTNING_BOLT
    //A zero sized entity with the largest update interval, it only carries the channeling strike
    public sealed class LightningBoltType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("lightning_bolt");
        public override int RawId => 77;
        public override int TrackingRangeChunks => 16;
        public override float Width => 0f;
        public override float Height => 0f;
    }

    //FallingBlockType falling block entity type, maps to vanilla EntityTypes.FALLING_BLOCK
    public sealed class FallingBlockType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("falling_block");
        public override int RawId => 51;
        public override int TrackingRangeChunks => 10;
        public override float Width => 0.98f;
        public override float Height => 0.98f;
    }

    //TridentType thrown trident type, maps to vanilla EntityTypes.TRIDENT
    public sealed class TridentType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("trident");
        public override int RawId => 136;
        public override int TrackingRangeChunks => 4;
        public override float Width => 0.5f;
        public override float Height => 0.5f;
    }

    //EvokerFangsType evoker fangs type, maps to vanilla EntityTypes.EVOKER_FANGS
    public sealed class EvokerFangsType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("evoker_fangs");
        public override int RawId => 47;
        public override int TrackingRangeChunks => 6;
        public override float Width => 0.5f;
        public override float Height => 0.8f;
    }

    //EyeOfEnderType eye of ender type, maps to vanilla EntityTypes.EYE_OF_ENDER
    public sealed class EyeOfEnderType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("eye_of_ender");
        public override int RawId => 50;
        public override int TrackingRangeChunks => 4;
        public override float Width => 0.25f;
        public override float Height => 0.25f;
    }

    //FireworkRocketType firework rocket type, maps to vanilla EntityTypes.FIREWORK_ROCKET
    public sealed class FireworkRocketType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("firework_rocket");
        public override int RawId => 53;
        public override int TrackingRangeChunks => 4;
        public override float Width => 0.25f;
        public override float Height => 0.25f;
    }

    //LlamaSpitType llama spit type, maps to vanilla EntityTypes.LLAMA_SPIT
    public sealed class LlamaSpitType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("llama_spit");
        public override int RawId => 79;
        public override int TrackingRangeChunks => 4;
        public override float Width => 0.25f;
        public override float Height => 0.25f;
    }

    //ShulkerBulletType shulker bullet type, maps to vanilla EntityTypes.SHULKER_BULLET
    public sealed class ShulkerBulletType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("shulker_bullet");
        public override int RawId => 113;
        public override int TrackingRangeChunks => 8;
        public override float Width => 0.3125f;
        public override float Height => 0.3125f;
    }

    //FishingBobberType fishing bobber type, maps to vanilla EntityTypes.FISHING_BOBBER
    public sealed class FishingBobberType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("fishing_bobber");
        public override int RawId => 157;
        public override int TrackingRangeChunks => 4;
        public override float Width => 0.25f;
        public override float Height => 0.25f;
    }

    //SpectralArrowType spectral arrow type, maps to vanilla EntityTypes.SPECTRAL_ARROW
    public sealed class SpectralArrowType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("spectral_arrow");
        public override int RawId => 123;
        public override int TrackingRangeChunks => 4;
        public override float Width => 0.5f;
        public override float Height => 0.5f;
    }

    //FireballType large fireball type, maps to vanilla EntityTypes.FIREBALL
    public sealed class FireballType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("fireball");
        public override int RawId => 52;
        public override int TrackingRangeChunks => 4;
        public override float Width => 1f;
        public override float Height => 1f;
    }

    //DragonFireballType dragon fireball type, maps to vanilla EntityTypes.DRAGON_FIREBALL
    public sealed class DragonFireballType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("dragon_fireball");
        public override int RawId => 37;
        public override int TrackingRangeChunks => 4;
        public override float Width => 1f;
        public override float Height => 1f;
    }

    //WitherSkullType wither skull type, maps to vanilla EntityTypes.WITHER_SKULL
    public sealed class WitherSkullType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("wither_skull");
        public override int RawId => 148;
        public override int TrackingRangeChunks => 4;
        public override float Width => 0.3125f;
        public override float Height => 0.3125f;
    }

    //ExperienceBottleType experience bottle type, maps to vanilla EntityTypes.EXPERIENCE_BOTTLE
    public sealed class ExperienceBottleType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("experience_bottle");
        public override int RawId => 48;
        public override int TrackingRangeChunks => 4;
        public override float Width => 0.25f;
        public override float Height => 0.25f;
    }

    //SplashPotionType splash potion type, maps to vanilla EntityTypes.SPLASH_POTION
    public sealed class SplashPotionType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("splash_potion");
        public override int RawId => 105;
        public override int TrackingRangeChunks => 4;
        public override float Width => 0.25f;
        public override float Height => 0.25f;
    }

    //LingeringPotionType lingering potion type, maps to vanilla EntityTypes.LINGERING_POTION
    public sealed class LingeringPotionType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("lingering_potion");
        public override int RawId => 106;
        public override int TrackingRangeChunks => 4;
        public override float Width => 0.25f;
        public override float Height => 0.25f;
    }

    //ArmorStandType armor stand type, maps to vanilla EntityTypes.ARMOR_STAND
    public sealed class ArmorStandType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("armor_stand");
        public override int RawId => 5;
        public override int TrackingRangeChunks => 10;
        public override float Width => 0.5f;
        public override float Height => 1.975f;
    }

    //ItemFrameType item frame type, maps to vanilla EntityTypes.ITEM_FRAME
    public sealed class ItemFrameType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("item_frame");
        public override int RawId => 73;
        public override int TrackingRangeChunks => 10;
        public override float Width => 0.5f;
        public override float Height => 0.5f;
    }

    //GlowItemFrameType glow item frame type, maps to vanilla EntityTypes.GLOW_ITEM_FRAME
    public sealed class GlowItemFrameType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("glow_item_frame");
        public override int RawId => 60;
        public override int TrackingRangeChunks => 10;
        public override float Width => 0.5f;
        public override float Height => 0.5f;
    }

    //PaintingType painting type, maps to vanilla EntityTypes.PAINTING
    public sealed class PaintingType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("painting");
        public override int RawId => 93;
        public override int TrackingRangeChunks => 10;
        public override float Width => 0.5f;
        public override float Height => 0.5f;
    }

    //LeashKnotType leash knot type, maps to vanilla EntityTypes.LEASH_KNOT
    public sealed class LeashKnotType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("leash_knot");
        public override int RawId => 76;
        public override int TrackingRangeChunks => 10;
        public override float Width => 0.375f;
        public override float Height => 0.5f;
    }

    //MannequinType mannequin type, maps to vanilla EntityTypes.MANNEQUIN
    public sealed class MannequinType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("mannequin");
        public override int RawId => 83;
        public override int TrackingRangeChunks => 10;
        public override float Width => 0.6f;
        public override float Height => 1.8f;
    }

    //MinecartType minecart type, maps to vanilla EntityTypes.MINECART
    public sealed class MinecartType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("minecart");
        public override int RawId => 85;
        public override int TrackingRangeChunks => 10;
        public override float Width => 0.98f;
        public override float Height => 0.7f;
    }

    //ChestMinecartType chest minecart, maps to vanilla EntityTypes.CHEST_MINECART
    public sealed class ChestMinecartType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("chest_minecart");
        public override int RawId => 25;
        public override int TrackingRangeChunks => 10;
        public override float Width => 0.98f;
        public override float Height => 0.7f;
    }

    //FurnaceMinecartType furnace minecart, maps to vanilla EntityTypes.FURNACE_MINECART
    public sealed class FurnaceMinecartType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("furnace_minecart");
        public override int RawId => 56;
        public override int TrackingRangeChunks => 10;
        public override float Width => 0.98f;
        public override float Height => 0.7f;
    }

    //HopperMinecartType hopper minecart, maps to vanilla EntityTypes.HOPPER_MINECART
    public sealed class HopperMinecartType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("hopper_minecart");
        public override int RawId => 65;
        public override int TrackingRangeChunks => 10;
        public override float Width => 0.98f;
        public override float Height => 0.7f;
    }

    //TntMinecartType TNT minecart, maps to vanilla EntityTypes.TNT_MINECART
    public sealed class TntMinecartType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("tnt_minecart");
        public override int RawId => 134;
        public override int TrackingRangeChunks => 10;
        public override float Width => 0.98f;
        public override float Height => 0.7f;
    }

    //SpawnerMinecartType spawner minecart, maps to vanilla EntityTypes.SPAWNER_MINECART
    public sealed class SpawnerMinecartType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("spawner_minecart");
        public override int RawId => 122;
        public override int TrackingRangeChunks => 10;
        public override float Width => 0.98f;
        public override float Height => 0.7f;
    }

    //CommandBlockMinecartType command block minecart, maps to vanilla EntityTypes.COMMAND_BLOCK_MINECART
    public sealed class CommandBlockMinecartType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("command_block_minecart");
        public override int RawId => 29;
        public override int TrackingRangeChunks => 10;
        public override float Width => 0.98f;
        public override float Height => 0.7f;
    }

    //PlayerType player type, used for player tracking and AddEntity broadcast
    public sealed class PlayerType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("player");
        public override int RawId => 156;
        //Players have the largest tracking range, maps to vanilla clientTrackingRange(32)
        public override int TrackingRangeChunks => 32;
    }

    //ItemType item entity type, maps to the clientTrackingRange(6) of vanilla EntityTypes.ITEM
    public sealed class ItemType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("item");
        public override int RawId => 71;
        //Item entities are tracked at a shorter range than mobs, maps to vanilla clientTrackingRange(6)
        public override int TrackingRangeChunks => 6;
        //Item entity collision box 0.25 square, maps to vanilla sized(0.25f, 0.25f)
        public override float Width => 0.25f;
        public override float Height => 0.25f;
    }

    //ArrowType arrow type, maps to vanilla EntityTypes.ARROW
    public sealed class ArrowType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("arrow");
        public override int RawId => 6;
        public override int TrackingRangeChunks => 4;
        public override float Width => 0.5f;
        public override float Height => 0.5f;
    }

    //EggType egg type, maps to vanilla EntityTypes.EGG
    public sealed class EggType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("egg");
        public override int RawId => 39;
        public override int TrackingRangeChunks => 4;
        public override float Width => 0.25f;
        public override float Height => 0.25f;
    }

    //EnderPearlType ender pearl type, maps to vanilla EntityTypes.ENDER_PEARL
    public sealed class EnderPearlType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("ender_pearl");
        public override int RawId => 44;
        public override int TrackingRangeChunks => 4;
        public override float Width => 0.25f;
        public override float Height => 0.25f;
    }

    //SmallFireballType small fireball type, a thrown fire charge becomes this, maps to vanilla EntityTypes.SMALL_FIREBALL
    public sealed class SmallFireballType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("small_fireball");
        public override int RawId => 118;
        public override int TrackingRangeChunks => 4;
        public override float Width => 0.3125f;
        public override float Height => 0.3125f;
    }

    //SnowballType snowball type, maps to vanilla EntityTypes.SNOWBALL
    public sealed class SnowballType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("snowball");
        public override int RawId => 120;
        public override int TrackingRangeChunks => 4;
        public override float Width => 0.25f;
        public override float Height => 0.25f;
    }

    //SilverfishType silverfish, maps to vanilla EntityTypes.SILVERFISH
    //The silverfish mob class is not ported, so the type carries no factory and spawning degrades to a null return
    public sealed class SilverfishType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("silverfish");
        public override int RawId => 114;
        //Silverfish are tracked at eight chunks, maps to vanilla clientTrackingRange(8)
        public override int TrackingRangeChunks => 8;
        //Silverfish collision box 0.4 x 0.3, maps to vanilla sized(0.4f, 0.3f)
        public override float Width => 0.4f;
        public override float Height => 0.3f;
        public override MobCategory MobCategory => MobCategory.Monster;
    }

    //SlimeType slime, maps to vanilla EntityTypes.SLIME
    //The slime mob class is not ported, so the type carries no factory and spawning degrades to a null return
    public sealed class SlimeType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("slime");
        public override int RawId => 117;
        //Slimes are tracked at ten chunks, maps to vanilla clientTrackingRange(10)
        public override int TrackingRangeChunks => 10;
        //Small slime box 0.52 square, maps to vanilla sized(0.52f, 0.52f)
        public override float Width => 0.52f;
        public override float Height => 0.52f;
        public override MobCategory MobCategory => MobCategory.Monster;
    }

    //TntType primed TNT, maps to vanilla EntityTypes.TNT
    public sealed class TntType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("tnt");
        public override int RawId => 133;
        //TNT is tracked at ten chunks, maps to vanilla clientTrackingRange(10)
        public override int TrackingRangeChunks => 10;
        //TNT collision box 0.98 square, maps to vanilla sized(0.98f, 0.98f)
        public override float Width => 0.98f;
        public override float Height => 0.98f;
    }

    public static readonly BatType BAT = new() { Factory = (type, level) => new NacreCraft.Game.World.Entity.Ambient.Bat(type) };
    public static readonly PigType PIG = new() { Factory = (type, level) => new Pig(type) };
    public static readonly CowType COW = new() { Factory = (type, level) => new Cow(type) };
    public static readonly MooshroomType MOOSHROOM = new() { Factory = (type, level) => new MushroomCow(type) };
    public static readonly ChickenType CHICKEN = new() { Factory = (type, level) => new Chicken(type) };
    public static readonly SheepType SHEEP = new() { Factory = (type, level) => new Sheep(type) };
    public static readonly SquidType SQUID = new() { Factory = (type, level) => new Squid(type) };
    public static readonly GlowSquidType GLOW_SQUID = new() { Factory = (type, level) => new GlowSquid(type) };
    public static readonly PolarBearType POLAR_BEAR = new() { Factory = (type, level) => new PolarBear(type) };
    public static readonly SpiderType SPIDER = new() { Factory = (type, level) => new Spider(type) };
    public static readonly CaveSpiderType CAVE_SPIDER = new() { Factory = (type, level) => new CaveSpider(type) };
    public static readonly EndermiteType ENDERMITE = new() { Factory = (type, level) => new Endermite(type) };
    public static readonly SilverfishType SILVERFISH = new() { Factory = (type, level) => new Silverfish(type) };
    public static readonly ZombieType ZOMBIE = new() { Factory = (type, level) => new Zombie(type) };
    public static readonly HuskType HUSK = new() { Factory = (type, level) => new Husk(type) };
    public static readonly DrownedType DROWNED = new() { Factory = (type, level) => new Drowned(type) };
    public static readonly VillagerEntityType VILLAGER = new()
    {
        Factory = (type, level) => new Npc.Villager.Villager(type),
    };
    public static readonly WanderingTraderEntityType WANDERING_TRADER = new()
    {
        Factory = (type, level) => new Npc.WanderingTrader.WanderingTrader(type),
    };
    public static readonly TraderLlamaType TRADER_LLAMA = new()
    {
        Factory = (type, level) => new TraderLlama(type),
    };
    public static readonly ZombieVillagerType ZOMBIE_VILLAGER = new()
    {
        Factory = (type, level) => new ZombieVillager(type),
    };
    public static readonly ZombifiedPiglinType ZOMBIFIED_PIGLIN = new()
    {
        Factory = (type, level) => new ZombifiedPiglin(type),
    };
    public static readonly CreeperType CREEPER = new() { Factory = (type, level) => new Creeper(type) };
    //Monster package entries beyond the early creeper/skeleton/zombie slices
    public static readonly MonsterEntityType BLAZE = new("blaze", 14, 0.6f, 1.8f, 8)
    {
        Factory = (type, level) => new Blaze(type),
    };
    public static readonly MonsterEntityType EVOKER = new("evoker", 46, 0.6f, 1.95f, 8)
    {
        Factory = (type, level) => new Evoker(type),
    };
    public static readonly MonsterEntityType ILLUSIONER = new("illusioner", 68, 0.6f, 1.95f, 8)
    {
        Factory = (type, level) => new Illusioner(type),
    };
    public static readonly MonsterEntityType PILLAGER = new("pillager", 103, 0.6f, 1.95f, 8)
    {
        Factory = (type, level) => new Pillager(type),
    };
    public static readonly MonsterEntityType VINDICATOR = new("vindicator", 141, 0.6f, 1.95f, 8)
    {
        Factory = (type, level) => new Vindicator(type),
    };
    public static readonly MonsterEntityType ELDER_GUARDIAN = new("elder_guardian", 40, 1.9975f, 1.9975f, 10)
    {
        Factory = (type, level) => new ElderGuardian(type),
    };
    public static readonly MonsterEntityType ENDERMAN = new("enderman", 41, 0.6f, 2.9f, 8)
    {
        Factory = (type, level) => new EnderMan(type),
    };
    public static readonly MonsterEntityType GHAST = new("ghast", 57, 4.0f, 4.0f, 10)
    {
        Factory = (type, level) => new Ghast(type),
    };
    public static readonly MonsterEntityType GIANT = new("giant", 59, 3.6f, 12.0f, 10)
    {
        Factory = (type, level) => new Giant(type),
    };
    public static readonly MonsterEntityType GUARDIAN = new("guardian", 63, 0.85f, 0.85f, 8)
    {
        Factory = (type, level) => new Guardian(type),
    };
    public static readonly MonsterEntityType PHANTOM = new("phantom", 99, 0.9f, 0.5f, 8)
    {
        Factory = (type, level) => new Phantom(type),
    };
    public static readonly MonsterEntityType RAVAGER = new("ravager", 109, 1.95f, 2.2f, 10)
    {
        Factory = (type, level) => new Ravager(type),
    };
    public static readonly MonsterEntityType SHULKER = new("shulker", 112, 1.0f, 1.0f, 10)
    {
        Factory = (type, level) => new Shulker(type),
    };
    public static readonly MonsterEntityType STRIDER = new("strider", 129, 0.9f, 1.7f, 10)
    {
        Factory = (type, level) => new Strider(type),
    };
    public static readonly MonsterEntityType VEX = new("vex", 139, 0.4f, 0.8f, 8)
    {
        Factory = (type, level) => new Vex(type),
    };
    public static readonly MonsterEntityType WITCH = new("witch", 145, 0.6f, 1.95f, 8)
    {
        Factory = (type, level) => new Witch(type),
    };
    public static readonly MonsterEntityType ZOGLIN = new("zoglin", 150, 1.3964844f, 1.4f, 8)
    {
        Factory = (type, level) => new Zoglin(type),
    };
    public static readonly SkeletonType SKELETON = new() { Factory = (type, level) => new Skeleton(type) };
    public static readonly StrayType STRAY = new() { Factory = (type, level) => new Stray(type) };
    public static readonly BoggedType BOGGED = new() { Factory = (type, level) => new Bogged(type) };
    public static readonly ParchedType PARCHED = new() { Factory = (type, level) => new Parched(type) };
    public static readonly WitherSkeletonType WITHER_SKELETON = new()
    {
        Factory = (type, level) => new WitherSkeleton(type),
    };
    public static readonly ItemType ITEM = new() { Factory = (type, level) => new ItemEntity(type) };

    //The five projectile types differ only in their launch position function, behavior is decided by each entity class
    public static readonly ArrowType ARROW = new() { Factory = (type, level) => new Arrow(type) };
    public static readonly EggType EGG = new() { Factory = (type, level) => new ThrownEgg(type) };
    public static readonly EnderPearlType ENDER_PEARL = new() { Factory = (type, level) => new ThrownEnderpearl(type) };
    public static readonly SnowballType SNOWBALL = new() { Factory = (type, level) => new Snowball(type) };
    public static readonly SmallFireballType SMALL_FIREBALL = new() { Factory = (type, level) => new SmallFireball(type) };
    public static readonly FallingBlockType FALLING_BLOCK = new()
    {
        Factory = (type, level) => new FallingBlockEntity(type),
    };

    //TNT primed TNT, spawned by igniting a TNT block
    public static readonly TntType TNT = new() { Factory = (type, level) => new PrimedTnt(type) };

    //Player entities go through playerdata and are not stored as entities, so no factory is given and they are skipped when restoring from entity saves
    public static readonly PlayerType PLAYER = new();

    //LIGHTNING_BOLT lightning bolt type, spawned by the channeling enchantment
    public static readonly LightningBoltType LIGHTNING_BOLT = new();

    //TRIDENT thrown trident type, the channeling entity predicate checks for it
    public static readonly TridentType TRIDENT = new();

    //SLIME slime type, spawned by the oozing effect; the mob class is not ported, so no factory is given
    public static readonly SlimeType SLIME = new();

    //Projectile entity types ported with the projectile batch
    public static readonly EvokerFangsType EVOKER_FANGS = new() { Factory = (type, level) => new EvokerFangs(type) };
    public static readonly EyeOfEnderType EYE_OF_ENDER = new() { Factory = (type, level) => new EyeOfEnder(type) };
    public static readonly FireworkRocketType FIREWORK_ROCKET = new() { Factory = (type, level) => new FireworkRocketEntity(type) };
    public static readonly LlamaSpitType LLAMA_SPIT = new() { Factory = (type, level) => new LlamaSpit(type) };
    public static readonly ShulkerBulletType SHULKER_BULLET = new() { Factory = (type, level) => new ShulkerBullet(type) };
    public static readonly FishingBobberType FISHING_BOBBER = new() { Factory = (type, level) => new FishingHook(type) };

    //Decoration entity types
    public static readonly ArmorStandType ARMOR_STAND = new() { Factory = (type, level) => new Decoration.ArmorStand(type) };
    public static readonly ItemFrameType ITEM_FRAME = new() { Factory = (type, level) => new Decoration.ItemFrame(type, NacreCraft.Primitives.BlockPos.Zero, NacreCraft.Primitives.Direction.South) };
    public static readonly GlowItemFrameType GLOW_ITEM_FRAME = new() { Factory = (type, level) => new Decoration.GlowItemFrame(type, NacreCraft.Primitives.BlockPos.Zero, NacreCraft.Primitives.Direction.South) };
    public static readonly PaintingType PAINTING = new();
    public static readonly LeashKnotType LEASH_KNOT = new() { Factory = (type, level) => new Decoration.LeashFenceKnotEntity(type, NacreCraft.Primitives.BlockPos.Zero) };
    public static readonly MannequinType MANNEQUIN = new();

    //Minecart entity types
    public static readonly MinecartType MINECART = new() { Factory = (type, level) => new Vehicle.Minecart.Minecart(type, MinecartDrop("minecart")) };
    public static readonly ChestMinecartType CHEST_MINECART = new() { Factory = (type, level) => new Vehicle.Minecart.MinecartChest(type, MinecartDrop("chest_minecart")) };
    public static readonly FurnaceMinecartType FURNACE_MINECART = new() { Factory = (type, level) => new Vehicle.Minecart.MinecartFurnace(type, MinecartDrop("furnace_minecart")) };
    public static readonly HopperMinecartType HOPPER_MINECART = new() { Factory = (type, level) => new Vehicle.Minecart.MinecartHopper(type, MinecartDrop("hopper_minecart")) };
    public static readonly TntMinecartType TNT_MINECART = new() { Factory = (type, level) => new Vehicle.Minecart.MinecartTNT(type, MinecartDrop("tnt_minecart")) };
    public static readonly SpawnerMinecartType SPAWNER_MINECART = new() { Factory = (type, level) => new Vehicle.Minecart.MinecartSpawner(type, MinecartDrop("spawner_minecart")) };
    public static readonly CommandBlockMinecartType COMMAND_BLOCK_MINECART = new() { Factory = (type, level) => new Vehicle.Minecart.MinecartCommandBlock(type, MinecartDrop("command_block_minecart")) };

    private static Func<Item> MinecartDrop(string id)
        => () => BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace(id))!;

    //Projectile subpackage types: spectral arrow, fireballs, wither skull and potion throwables
    public static readonly SpectralArrowType SPECTRAL_ARROW = new() { Factory = (type, level) => new SpectralArrow(type) };
    public static readonly FireballType FIREBALL = new() { Factory = (type, level) => new LargeFireball(type) };
    public static readonly DragonFireballType DRAGON_FIREBALL = new() { Factory = (type, level) => new DragonFireball(type) };
    public static readonly WitherSkullType WITHER_SKULL = new() { Factory = (type, level) => new WitherSkull(type) };
    public static readonly ExperienceBottleType EXPERIENCE_BOTTLE = new() { Factory = (type, level) => new ThrownExperienceBottle(type) };
    public static readonly SplashPotionType SPLASH_POTION = new() { Factory = (type, level) => new ThrownSplashPotion(type) };
    public static readonly LingeringPotionType LINGERING_POTION = new() { Factory = (type, level) => new ThrownLingeringPotion(type) };

    //_byRawId reverse map from network index to type, used by AddEntity decoding to resolve the entity type
    private static readonly Dictionary<int, EntityType<object>> ByRawId = new();

    //Bootstrap registers all built-in entity types into BuiltInRegistries.ENTITY_TYPE
    //Called by the Game layer Bootstrap after BuiltInRegistries.BootStrap
    public static void Bootstrap()
    {
        Register(BAT);
        Register(PIG);
        Register(COW);
        Register(MOOSHROOM);
        Register(CHICKEN);
        Register(SHEEP);
        Register(SQUID);
        Register(GLOW_SQUID);
        Register(POLAR_BEAR);
        Register(SPIDER);
        Register(CAVE_SPIDER);
        Register(ENDERMITE);
        Register(SILVERFISH);
        Register(ZOMBIE);
        Register(HUSK);
        Register(DROWNED);
        Register(VILLAGER);
        Register(WANDERING_TRADER);
        Register(TRADER_LLAMA);
        Register(ZOMBIE_VILLAGER);
        Register(ZOMBIFIED_PIGLIN);
        Register(CREEPER);
        Register(SKELETON);
        Register(STRAY);
        Register(BOGGED);
        Register(PARCHED);
        Register(WITHER_SKELETON);
        Register(ITEM);
        Register(ARROW);
        Register(EGG);
        Register(ENDER_PEARL);
        Register(SNOWBALL);
        Register(SMALL_FIREBALL);
        Register(FALLING_BLOCK);
        Register(TNT);
        Register(PLAYER);
        Register(LIGHTNING_BOLT);
        Register(TRIDENT);
        Register(SLIME);
        Register(EVOKER_FANGS);
        Register(EYE_OF_ENDER);
        Register(FIREWORK_ROCKET);
        Register(LLAMA_SPIT);
        Register(SHULKER_BULLET);
        Register(FISHING_BOBBER);
        Register(ARMOR_STAND);
        Register(ITEM_FRAME);
        Register(GLOW_ITEM_FRAME);
        Register(PAINTING);
        Register(LEASH_KNOT);
        Register(MANNEQUIN);
        Register(MINECART);
        Register(CHEST_MINECART);
        Register(FURNACE_MINECART);
        Register(HOPPER_MINECART);
        Register(TNT_MINECART);
        Register(SPAWNER_MINECART);
        Register(COMMAND_BLOCK_MINECART);
        Register(SPECTRAL_ARROW);
        Register(FIREBALL);
        Register(DRAGON_FIREBALL);
        Register(WITHER_SKULL);
        Register(EXPERIENCE_BOTTLE);
        Register(SPLASH_POTION);
        Register(LINGERING_POTION);
        Register(BLAZE);
        Register(EVOKER);
        Register(ILLUSIONER);
        Register(PILLAGER);
        Register(VINDICATOR);
        Register(ELDER_GUARDIAN);
        Register(ENDERMAN);
        Register(GHAST);
        Register(GIANT);
        Register(GUARDIAN);
        Register(PHANTOM);
        Register(RAVAGER);
        Register(SHULKER);
        Register(STRIDER);
        Register(VEX);
        Register(WITCH);
        Register(ZOGLIN);
    }

    //ById resolves an entity type by network index, null when unregistered
    public static EntityType<object>? ById(int rawId)
        => ByRawId.TryGetValue(rawId, out var type) ? type : null;

    //UnknownType placeholder type for unregistered network indices, the client keeps the entity but does not render it
    //The vanilla client also keeps the entity for unknown types, just without a model; throwing during decode would drop the whole packet
    private sealed class UnknownType(int rawId) : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("unknown");
        public override int RawId { get; } = rawId;
    }

    //ByIdOrUnknown resolves an entity type by network index, an unregistered one gives a placeholder preserving the original index
    public static EntityType<object> ByIdOrUnknown(int rawId)
        => ByRawId.TryGetValue(rawId, out var type) ? type : new UnknownType(rawId);

    //Register registers an entity type into the ENTITY_TYPE registry and records its network index
    private static void Register(EntityType<object> type)
    {
        Registry<EntityType<object>>.Register(BuiltInRegistries.ENTITY_TYPE, type.Id, type);
        ByRawId[type.RawId] = type;
    }
}
