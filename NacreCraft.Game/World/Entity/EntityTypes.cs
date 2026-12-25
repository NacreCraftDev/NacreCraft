using NacreCraft.Game.World.Entity.Animal.Axolotl;
using NacreCraft.Game.World.Entity.Animal.Chicken;
using NacreCraft.Game.World.Entity.Animal.Fish;
using NacreCraft.Game.World.Entity.Animal.Frog;
using NacreCraft.Game.World.Entity.Animal.Cow;
using NacreCraft.Game.World.Entity.Animal.Equine;
using NacreCraft.Game.World.Entity.Animal.Pig;
using NacreCraft.Game.World.Entity.Animal.PolarBear;
using NacreCraft.Game.World.Entity.Animal.Sheep;
using NacreCraft.Game.World.Entity.Animal.Squid;
using NacreCraft.Game.World.Entity.Vehicle.Boat;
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
    //SimpleMobType reusable descriptor for one mob entity type with explicit id, raw id, size, category and tracking range
    public sealed class SimpleMobType(string id, int rawId, float width, float height, MobCategory category,
        int trackingRange = 10, bool fireImmune = false, float eyeHeight = -1f) : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace(id);
        public override int RawId => rawId;
        public override float Width => width;
        public override float Height => height;
        public override float EyeHeight => eyeHeight >= 0f ? eyeHeight : height * 0.85f;
        public override MobCategory MobCategory => category;
        public override int TrackingRangeChunks => trackingRange;
        public override bool FireImmune => fireImmune;
    }

    //MonsterEntityType reusable type descriptor for the remaining monster package entries
    public sealed class MonsterEntityType : EntityType<object>
    {
        private readonly Identifier _id;
        private readonly int _rawId;
        private readonly float _width;
        private readonly float _height;
        private readonly int _trackingRange;
        private readonly float _eyeHeight;
        private readonly bool _fireImmune;
        private readonly bool _canSpawnFarFromPlayer;

        public MonsterEntityType(string id, int rawId, float width, float height, int trackingRange = 10,
            float eyeHeight = -1f, bool fireImmune = false, bool canSpawnFarFromPlayer = false)
        {
            _id = Identifier.WithDefaultNamespace(id);
            _rawId = rawId;
            _width = width;
            _height = height;
            _trackingRange = trackingRange;
            _eyeHeight = eyeHeight >= 0f ? eyeHeight : height * 0.85f;
            _fireImmune = fireImmune;
            _canSpawnFarFromPlayer = canSpawnFarFromPlayer;
        }

        public override Identifier Id => _id;
        public override int RawId => _rawId;
        public override float Width => _width;
        public override float Height => _height;
        public override float EyeHeight => _eyeHeight;
        public override bool FireImmune => _fireImmune;
        public override bool CanSpawnFarFromPlayer => _canSpawnFarFromPlayer;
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

    //BeeType bee type, maps to vanilla EntityTypes.BEE
    public sealed class BeeType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("bee");
        public override int RawId => 11;
        public override float Width => 0.55f;
        public override float Height => 0.5f;
        public override float EyeHeight => 0.3f;
        public override MobCategory MobCategory => MobCategory.Creature;
        public override int TrackingRangeChunks => 8;
    }

    //CreakingType creaking type, maps to vanilla EntityTypes.CREAKING
    public sealed class CreakingType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("creaking");
        public override int RawId => 31;
        public override float Width => 0.9f;
        public override float Height => 2.7f;
        public override float EyeHeight => 2.3f;
        public override MobCategory MobCategory => MobCategory.Monster;
        public override int TrackingRangeChunks => 8;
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

    //EndCrystalType end crystal type, maps to vanilla EntityTypes.END_CRYSTAL
    public sealed class EndCrystalType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("end_crystal");
        public override int RawId => 45;
        public override int TrackingRangeChunks => 16;
        public override float Width => 2.0f;
        public override float Height => 2.0f;
    }

    //WindChargeType wind charge type, maps to vanilla EntityTypes.WIND_CHARGE
    public sealed class WindChargeType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("wind_charge");
        public override int RawId => 144;
        public override int TrackingRangeChunks => 4;
        public override float Width => 0.3125f;
        public override float Height => 0.3125f;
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
        public override float EyeHeight => 1.7775f;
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
        public override int TrackingRangeChunks => 32;
        public override float Width => 0.6f;
        public override float Height => 1.8f;
        public override float EyeHeight => 1.62f;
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

    //BoatType wooden boat and bamboo raft entity type descriptors, maps to vanilla boat/chest-boat EntityTypes entries
    //Boats share the 1.375 x 0.5625 hull and ten-chunk tracking range; the raw id follows vanilla EntityTypes registration order
    public sealed class BoatType(string id, int rawId) : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace(id);
        public override int RawId => rawId;
        public override int TrackingRangeChunks => 10;
        public override float Width => 1.375f;
        public override float Height => 0.5625f;
        public override MobCategory MobCategory => MobCategory.Misc;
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
    public sealed class SlimeType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("slime");
        public override int RawId => 117;
        //Slimes are tracked at ten chunks, maps to vanilla clientTrackingRange(10)
        public override int TrackingRangeChunks => 10;
        //Small slime box 0.52 square, maps to vanilla sized(0.52f, 0.52f)
        public override float Width => 0.52f;
        public override float Height => 0.52f;
        //Eye height 0.325, maps to vanilla eyeHeight(0.325f)
        public override float EyeHeight => 0.325f;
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
    public static readonly BeeType BEE = new() { Factory = (type, level) => new NacreCraft.Game.World.Entity.Animal.Bee.Bee(type) };
    public static readonly CreakingType CREAKING = new() { Factory = (type, level) => new NacreCraft.Game.World.Entity.Monster.Creaking.Creaking(type) };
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
    public static readonly MonsterEntityType GIANT = new("giant", 59, 3.6f, 12.0f, 10, 10.44f)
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
    public static readonly MonsterEntityType SHULKER = new("shulker", 112, 1.0f, 1.0f, 10, 0.5f, true, true)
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
    public static readonly MonsterEntityType ZOGLIN = new("zoglin", 150, 1.3964844f, 1.4f, 8, -1f, true)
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

    //SLIME slime type, spawned by the oozing effect and natural slime chunks
    public static readonly SlimeType SLIME = new() { Factory = (type, level) => new Slime(type) };

    //Projectile entity types ported with the projectile batch
    public static readonly EvokerFangsType EVOKER_FANGS = new() { Factory = (type, level) => new EvokerFangs(type) };
    public static readonly EyeOfEnderType EYE_OF_ENDER = new() { Factory = (type, level) => new EyeOfEnder(type) };
    public static readonly FireworkRocketType FIREWORK_ROCKET = new() { Factory = (type, level) => new FireworkRocketEntity(type) };
    public static readonly LlamaSpitType LLAMA_SPIT = new() { Factory = (type, level) => new LlamaSpit(type) };
    public static readonly ShulkerBulletType SHULKER_BULLET = new() { Factory = (type, level) => new ShulkerBullet(type) };
    public static readonly FishingBobberType FISHING_BOBBER = new() { Factory = (type, level) => new FishingHook(type) };

    //Decoration entity types
    public static readonly BoatType ACACIA_BOAT = new("acacia_boat", 0) { Factory = (type, level) => new Boat(type, BoatDrop("acacia_boat")) };
    public static readonly BoatType ACACIA_CHEST_BOAT = new("acacia_chest_boat", 1) { Factory = (type, level) => new ChestBoat(type, BoatDrop("acacia_chest_boat")) };
    public static readonly BoatType BAMBOO_CHEST_RAFT = new("bamboo_chest_raft", 8) { Factory = (type, level) => new ChestRaft(type, BoatDrop("bamboo_chest_raft")) };
    public static readonly BoatType BAMBOO_RAFT = new("bamboo_raft", 9) { Factory = (type, level) => new Raft(type, BoatDrop("bamboo_raft")) };
    public static readonly BoatType BIRCH_BOAT = new("birch_boat", 12) { Factory = (type, level) => new Boat(type, BoatDrop("birch_boat")) };
    public static readonly BoatType BIRCH_CHEST_BOAT = new("birch_chest_boat", 13) { Factory = (type, level) => new ChestBoat(type, BoatDrop("birch_chest_boat")) };
    public static readonly BoatType CHERRY_BOAT = new("cherry_boat", 23) { Factory = (type, level) => new Boat(type, BoatDrop("cherry_boat")) };
    public static readonly BoatType CHERRY_CHEST_BOAT = new("cherry_chest_boat", 24) { Factory = (type, level) => new ChestBoat(type, BoatDrop("cherry_chest_boat")) };
    public static readonly BoatType DARK_OAK_BOAT = new("dark_oak_boat", 33) { Factory = (type, level) => new Boat(type, BoatDrop("dark_oak_boat")) };
    public static readonly BoatType DARK_OAK_CHEST_BOAT = new("dark_oak_chest_boat", 34) { Factory = (type, level) => new ChestBoat(type, BoatDrop("dark_oak_chest_boat")) };
    public static readonly BoatType JUNGLE_BOAT = new("jungle_boat", 74) { Factory = (type, level) => new Boat(type, BoatDrop("jungle_boat")) };
    public static readonly BoatType JUNGLE_CHEST_BOAT = new("jungle_chest_boat", 75) { Factory = (type, level) => new ChestBoat(type, BoatDrop("jungle_chest_boat")) };
    public static readonly BoatType MANGROVE_BOAT = new("mangrove_boat", 81) { Factory = (type, level) => new Boat(type, BoatDrop("mangrove_boat")) };
    public static readonly BoatType MANGROVE_CHEST_BOAT = new("mangrove_chest_boat", 82) { Factory = (type, level) => new ChestBoat(type, BoatDrop("mangrove_chest_boat")) };
    public static readonly BoatType OAK_BOAT = new("oak_boat", 89) { Factory = (type, level) => new Boat(type, BoatDrop("oak_boat")) };
    public static readonly BoatType OAK_CHEST_BOAT = new("oak_chest_boat", 90) { Factory = (type, level) => new ChestBoat(type, BoatDrop("oak_chest_boat")) };
    public static readonly BoatType PALE_OAK_BOAT = new("pale_oak_boat", 94) { Factory = (type, level) => new Boat(type, BoatDrop("pale_oak_boat")) };
    public static readonly BoatType PALE_OAK_CHEST_BOAT = new("pale_oak_chest_boat", 95) { Factory = (type, level) => new ChestBoat(type, BoatDrop("pale_oak_chest_boat")) };
    public static readonly BoatType SPRUCE_BOAT = new("spruce_boat", 125) { Factory = (type, level) => new Boat(type, BoatDrop("spruce_boat")) };
    public static readonly BoatType SPRUCE_CHEST_BOAT = new("spruce_chest_boat", 126) { Factory = (type, level) => new ChestBoat(type, BoatDrop("spruce_chest_boat")) };

    private static Func<Item> BoatDrop(string id)
        => () => BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace(id))!;

    public static readonly ArmorStandType ARMOR_STAND = new() { Factory = (type, level) => new Decoration.ArmorStand(type) };
    public static readonly ItemFrameType ITEM_FRAME = new() { Factory = (type, level) => new Decoration.ItemFrame(type, NacreCraft.Primitives.BlockPos.Zero, NacreCraft.Primitives.Direction.South) };
    public static readonly GlowItemFrameType GLOW_ITEM_FRAME = new() { Factory = (type, level) => new Decoration.GlowItemFrame(type, NacreCraft.Primitives.BlockPos.Zero, NacreCraft.Primitives.Direction.South) };
    public static readonly PaintingType PAINTING = new();
    public static readonly LeashKnotType LEASH_KNOT = new() { Factory = (type, level) => new Decoration.LeashFenceKnotEntity(type, NacreCraft.Primitives.BlockPos.Zero) };
    public static readonly MannequinType MANNEQUIN = new() { Factory = (type, level) => new Decoration.Mannequin(type) };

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

    //End crystal and wind charge projectile types
    public static readonly EndCrystalType END_CRYSTAL = new() { Factory = (type, level) => new EndCrystal(type) };
    public static readonly WindChargeType WIND_CHARGE = new() { Factory = (type, level) => new WindCharge(type) };
    public static readonly SimpleMobType OMINOUS_ITEM_SPAWNER =
        new("ominous_item_spawner", 92, 0.25f, 0.25f, MobCategory.Misc, 8)
        {
            Factory = (type, level) => new OminousItemSpawner(type),
        };

    //Projectile subpackage types: spectral arrow, fireballs, wither skull and potion throwables
    public static readonly SpectralArrowType SPECTRAL_ARROW = new() { Factory = (type, level) => new SpectralArrow(type) };
    public static readonly FireballType FIREBALL = new() { Factory = (type, level) => new LargeFireball(type) };
    public static readonly DragonFireballType DRAGON_FIREBALL = new() { Factory = (type, level) => new DragonFireball(type) };
    public static readonly WitherSkullType WITHER_SKULL = new() { Factory = (type, level) => new WitherSkull(type) };
    public static readonly ExperienceBottleType EXPERIENCE_BOTTLE = new() { Factory = (type, level) => new ThrownExperienceBottle(type) };
    public static readonly SplashPotionType SPLASH_POTION = new() { Factory = (type, level) => new ThrownSplashPotion(type) };
    public static readonly LingeringPotionType LINGERING_POTION = new() { Factory = (type, level) => new ThrownLingeringPotion(type) };

    //Bucketable aquatic and cube mobs: fish share WaterAmbient and 4-chunk tracking, the rest use their vanilla categories
    public static readonly SimpleMobType COD = new("cod", 27, 0.5f, 0.3f, MobCategory.WaterAmbient, 4)
    {
        Factory = (type, level) => new Cod(type),
    };
    public static readonly SimpleMobType SALMON = new("salmon", 110, 0.7f, 0.4f, MobCategory.WaterAmbient, 4)
    {
        Factory = (type, level) => new Salmon(type),
    };
    public static readonly SimpleMobType PUFFERFISH = new("pufferfish", 107, 0.7f, 0.7f, MobCategory.WaterAmbient, 4)
    {
        Factory = (type, level) => new Pufferfish(type),
    };
    public static readonly SimpleMobType TROPICAL_FISH = new("tropical_fish", 137, 0.5f, 0.4f, MobCategory.WaterAmbient, 4)
    {
        Factory = (type, level) => new TropicalFish(type),
    };
    public static readonly SimpleMobType TADPOLE = new("tadpole", 131, 0.4f, 0.3f, MobCategory.Creature, 10)
    {
        Factory = (type, level) => new Tadpole(type),
    };
    public static readonly SimpleMobType AXOLOTL = new("axolotl", 7, 0.75f, 0.42f, MobCategory.Axolotls, 10)
    {
        Factory = (type, level) => new Axolotl(type),
    };
    public static readonly SimpleMobType FROG = new("frog", 55, 0.5f, 0.5f, MobCategory.Creature, 10)
    {
        Factory = (type, level) => new Frog(type),
    };
    public static readonly SimpleMobType SULFUR_CUBE = new("sulfur_cube", 130, 0.49f, 0.49f, MobCategory.Monster, 10)
    {
        Factory = (type, level) => new SulfurCube(type),
    };
    public static readonly SimpleMobType MAGMA_CUBE = new("magma_cube", 80, 0.52f, 0.52f, MobCategory.Monster,
        trackingRange: 8, fireImmune: true, eyeHeight: 0.325f)
    {
        Factory = (type, level) => new MagmaCube(type),
    };
    public static readonly SimpleMobType BREEZE = new("breeze", 17, 0.6f, 1.77f, MobCategory.Monster,
        trackingRange: 10, eyeHeight: 1.3452f)
    {
        Factory = (type, level) => new Breeze(type),
    };
    public static readonly SimpleMobType BREEZE_WIND_CHARGE = new("breeze_wind_charge", 18, 0.3125f, 0.3125f,
        MobCategory.Misc, 4, eyeHeight: 0f)
    {
        Factory = (type, level) => new BreezeWindCharge(type),
    };

    //Area effect cloud, experience orb, marker and display entity types; raw ids follow vanilla EntityTypes registration order
    public static readonly SimpleMobType AREA_EFFECT_CLOUD = new("area_effect_cloud", 3, 6.0f, 0.5f,
        MobCategory.Misc, 10, fireImmune: true)
    {
        Factory = (type, level) => new AreaEffectCloud(type),
    };
    public static readonly SimpleMobType EXPERIENCE_ORB = new("experience_orb", 49, 0.5f, 0.5f,
        MobCategory.Misc, 6)
    {
        Factory = (type, level) => new ExperienceOrb(type),
    };
    public static readonly SimpleMobType BLOCK_DISPLAY = new("block_display", 15, 0.0f, 0.0f,
        MobCategory.Misc, 10, eyeHeight: 0f)
    {
        Factory = (type, level) => new Display.BlockDisplay(type),
    };
    public static readonly SimpleMobType ITEM_DISPLAY = new("item_display", 72, 0.0f, 0.0f,
        MobCategory.Misc, 10, eyeHeight: 0f)
    {
        Factory = (type, level) => new Display.ItemDisplay(type),
    };
    public static readonly SimpleMobType TEXT_DISPLAY = new("text_display", 132, 0.0f, 0.0f,
        MobCategory.Misc, 10, eyeHeight: 0f)
    {
        Factory = (type, level) => new Display.TextDisplay(type),
    };
    public static readonly MarkerType MARKER = new() { Factory = (type, level) => new Marker(type) };

    public sealed class MarkerType : EntityType<object>
    {
        public override Identifier Id => Identifier.WithDefaultNamespace("marker");
        public override int RawId => 84;
        public override int TrackingRangeChunks => 0;
        public override float Width => 0.0f;
        public override float Height => 0.0f;
        public override float EyeHeight => 0.0f;
    }

    //_byRawId reverse map from network index to type, used by AddEntity decoding to resolve the entity type
    private static readonly Dictionary<int, EntityType<object>> ByRawId = new();

    //Bootstrap registers all built-in entity types into BuiltInRegistries.ENTITY_TYPE
    //Called by the Game layer Bootstrap after BuiltInRegistries.BootStrap
    public static void Bootstrap()
    {
        Register(BAT);
        Register(BEE);
        Register(CREAKING);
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
        Register(ACACIA_BOAT);
        Register(ACACIA_CHEST_BOAT);
        Register(BAMBOO_CHEST_RAFT);
        Register(BAMBOO_RAFT);
        Register(BIRCH_BOAT);
        Register(BIRCH_CHEST_BOAT);
        Register(CHERRY_BOAT);
        Register(CHERRY_CHEST_BOAT);
        Register(DARK_OAK_BOAT);
        Register(DARK_OAK_CHEST_BOAT);
        Register(JUNGLE_BOAT);
        Register(JUNGLE_CHEST_BOAT);
        Register(MANGROVE_BOAT);
        Register(MANGROVE_CHEST_BOAT);
        Register(OAK_BOAT);
        Register(OAK_CHEST_BOAT);
        Register(PALE_OAK_BOAT);
        Register(PALE_OAK_CHEST_BOAT);
        Register(SPRUCE_BOAT);
        Register(SPRUCE_CHEST_BOAT);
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
        Register(END_CRYSTAL);
        Register(WIND_CHARGE);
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
        Register(COD);
        Register(SALMON);
        Register(PUFFERFISH);
        Register(TROPICAL_FISH);
        Register(TADPOLE);
        Register(AXOLOTL);
        Register(FROG);
        Register(SULFUR_CUBE);
        Register(MAGMA_CUBE);
        Register(BREEZE);
        Register(BREEZE_WIND_CHARGE);
        Register(OMINOUS_ITEM_SPAWNER);
        Register(AREA_EFFECT_CLOUD);
        Register(EXPERIENCE_ORB);
        Register(BLOCK_DISPLAY);
        Register(ITEM_DISPLAY);
        Register(TEXT_DISPLAY);
        Register(MARKER);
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
