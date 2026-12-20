using NacreCraft.Client.Model;
using NacreCraft.Client.Render.Model;
using NacreCraft.Game.World.Entity;
using NacreCraft.Registry;

namespace NacreCraft.Client.Render.Entity;

//EntityRenderers built-in entity renderer registration, maps to vanilla net.minecraft.client.renderer.entity.EntityRenderers
//The dispatcher keys renderers by entity type id; every renderer instance owns one baked model and one skin
public static class EntityRenderers
{
    public static void RegisterBuiltin(EntityRenderDispatcher dispatcher, BlockStateModelMapper mapper)
    {
        dispatcher.Register(EntityTypes.ITEM.Id.ToString(), new ItemEntityRenderer(mapper));
        dispatcher.Register(EntityTypes.PLAYER.Id.ToString(), new PlayerRenderer());
        //nc:debug_quad is the RenderType probe used by NC_DEBUG_MOBS=quad
        dispatcher.Register("nc:debug_quad", new DebugQuadRenderer());

        RegisterHumanoid(dispatcher, EntityTypes.ZOMBIE, new ZombieRenderer());
        RegisterHumanoid(dispatcher, EntityTypes.HUSK,
            new ZombieRenderer("zombie/husk.png", "zombie/husk_baby.png", 1.0625f));
        RegisterHumanoid(dispatcher, EntityTypes.DROWNED,
            new ZombieRenderer("zombie/drowned.png", "zombie/drowned_baby.png",
                model: new DrownedModel(), babyModel: new BabyZombieModel(),
                outerTexture: "zombie/drowned_outer_layer.png",
                babyOuterTexture: "zombie/drowned_outer_layer_baby.png"));
        RegisterHumanoid(dispatcher, EntityTypes.ZOMBIE_VILLAGER,
            new ZombieRenderer("zombie_villager/zombie_villager.png", "zombie_villager/zombie_villager_baby.png",
                model: new ZombieVillagerModel(), babyModel: new BabyZombieVillagerModel()));
        RegisterHumanoid(dispatcher, EntityTypes.ZOMBIFIED_PIGLIN,
            new ZombieRenderer("piglin/zombified_piglin.png", "piglin/zombified_piglin_baby.png",
                model: new ZombifiedPiglinModel(), babyModel: new BabyZombifiedPiglinModel()));
        RegisterHumanoid(dispatcher, EntityTypes.SKELETON, new SkeletonRenderer());
        RegisterHumanoid(dispatcher, EntityTypes.STRAY,
            new SkeletonRenderer("skeleton/stray.png", outerTexture: "skeleton/stray_overlay.png"));
        RegisterHumanoid(dispatcher, EntityTypes.BOGGED,
            new SkeletonRenderer("skeleton/bogged.png", outerTexture: "skeleton/bogged_overlay.png",
                outerGrow: 0.2f, model: new BoggedModel()));
        RegisterHumanoid(dispatcher, EntityTypes.PARCHED,
            new SkeletonRenderer("skeleton/parched.png", model: new ParchedModel()));
        RegisterHumanoid(dispatcher, EntityTypes.WITHER_SKELETON,
            new SkeletonRenderer("skeleton/wither_skeleton.png", 1.2f));
        RegisterHumanoid(dispatcher, EntityTypes.ENDERMAN,
            new ZombieRenderer("enderman/enderman.png", "enderman/enderman.png", 1.15f));
        RegisterHumanoid(dispatcher, EntityTypes.WITCH,
            new ZombieRenderer("witch/witch.png", "witch/witch.png"));
        RegisterHumanoid(dispatcher, EntityTypes.VEX,
            new ZombieRenderer("vex/vex.png", "vex/vex.png", 0.5f));
        dispatcher.Register(EntityTypes.GHAST.Id.ToString(), new GhastRenderer());
        dispatcher.Register(EntityTypes.GUARDIAN.Id.ToString(), new GuardianRenderer());
        dispatcher.Register(EntityTypes.ELDER_GUARDIAN.Id.ToString(), new GuardianRenderer(elder: true));
        dispatcher.Register(EntityTypes.PHANTOM.Id.ToString(), new PhantomRenderer());
        dispatcher.Register(EntityTypes.RAVAGER.Id.ToString(), new RavagerRenderer());
        dispatcher.Register(EntityTypes.STRIDER.Id.ToString(), new StriderRenderer());
        dispatcher.Register(EntityTypes.ZOGLIN.Id.ToString(), new ZoglinRenderer());
        dispatcher.Register(EntityTypes.SHULKER.Id.ToString(), new ShulkerRenderer());

        dispatcher.Register(EntityTypes.CREEPER.Id.ToString(), new CreeperRenderer());
        dispatcher.Register(EntityTypes.COW.Id.ToString(), new CowRenderer());
        dispatcher.Register(EntityTypes.MOOSHROOM.Id.ToString(),
            new CowRenderer("cow/mooshroom_red.png", "cow/mooshroom_red_baby.png"));
        dispatcher.Register(EntityTypes.PIG.Id.ToString(), new PigRenderer());
        dispatcher.Register(EntityTypes.SHEEP.Id.ToString(), new SheepRenderer());
        dispatcher.Register(EntityTypes.CHICKEN.Id.ToString(), new ChickenRenderer());
        dispatcher.Register(EntityTypes.SQUID.Id.ToString(), new SquidRenderer());
        dispatcher.Register(EntityTypes.GLOW_SQUID.Id.ToString(),
            new SquidRenderer("squid/glow_squid.png", "squid/glow_squid_baby.png"));
        dispatcher.Register(EntityTypes.POLAR_BEAR.Id.ToString(), new PolarBearRenderer());
        dispatcher.Register(EntityTypes.ENDERMITE.Id.ToString(), new EndermiteRenderer());
        dispatcher.Register(EntityTypes.SILVERFISH.Id.ToString(), new SilverfishRenderer());
        dispatcher.Register(EntityTypes.TNT.Id.ToString(), new TntRenderer(mapper));
        dispatcher.Register(EntityTypes.ARMOR_STAND.Id.ToString(), new ArmorStandRenderer());
        dispatcher.Register(EntityTypes.LEASH_KNOT.Id.ToString(), new LeashKnotRenderer());
        dispatcher.Register(EntityTypes.ARROW.Id.ToString(), new ArrowRenderer("arrow"));
        dispatcher.Register(EntityTypes.SPECTRAL_ARROW.Id.ToString(), new ArrowRenderer("arrow_spectral"));
        dispatcher.Register(EntityTypes.MINECART.Id.ToString(), new MinecartRenderer(mapper));
        dispatcher.Register(EntityTypes.CHEST_MINECART.Id.ToString(),
            new MinecartRenderer(mapper, NacreCraft.Game.World.Level.Block.Blocks.CHEST.DefaultBlockState, 8f));
        dispatcher.Register(EntityTypes.FURNACE_MINECART.Id.ToString(),
            new MinecartRenderer(mapper, NacreCraft.Game.World.Level.Block.Blocks.FURNACE.DefaultBlockState, 6f));
        dispatcher.Register(EntityTypes.TNT_MINECART.Id.ToString(),
            new MinecartRenderer(mapper, NacreCraft.Game.World.Level.Block.Blocks.TNT.DefaultBlockState, 6f));
        dispatcher.Register(EntityTypes.COMMAND_BLOCK_MINECART.Id.ToString(),
            new MinecartRenderer(mapper, NacreCraft.Game.World.Level.Block.Blocks.COMMAND_BLOCK.DefaultBlockState, 6f));
        dispatcher.Register(EntityTypes.HOPPER_MINECART.Id.ToString(), new MinecartRenderer(mapper, null, 1f));
        dispatcher.Register(EntityTypes.SPAWNER_MINECART.Id.ToString(), new MinecartRenderer(mapper, null, 6f));
        dispatcher.Register(EntityTypes.VILLAGER.Id.ToString(), new VillagerRenderer());
        dispatcher.Register(EntityTypes.SLIME.Id.ToString(), new SlimeRenderer());
        dispatcher.Register(EntityTypes.SPIDER.Id.ToString(), new SpiderRenderer());
        dispatcher.Register(EntityTypes.CAVE_SPIDER.Id.ToString(),
            new SpiderRenderer("spider/cave_spider.png", 0.7f, 0.56f));
    }

    private static void RegisterHumanoid(EntityRenderDispatcher dispatcher, EntityType<object> type,
        HumanoidMobRenderer renderer)
        => dispatcher.Register(type.Id.ToString(), renderer);
}
