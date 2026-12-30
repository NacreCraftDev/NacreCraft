using NacreCraft.Network;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Particle;

//ParticleTypes built-in particle types registration plus particle option stream codec, maps to vanilla net.minecraft.core.particles.ParticleTypes
//Registration order strictly follows the vanilla static field declaration order; the registry id must equal the client registry id or the client identifies the wrong particle
public static class ParticleTypes
{
    private static bool _bootstrapped;

    //StreamCodec particle option codec, maps to vanilla ParticleTypes.STREAM_CODEC
    //Writes the type registry id as a VarInt first, then lets the type write its parameters; parameterless types write only the id
    public static readonly StreamCodec<RegistryFriendlyByteBuf, ParticleOptions> StreamCodec = new ParticleOptionsCodec();

    //Vibration the vibration particle type, maps to vanilla ParticleTypes.VIBRATION
    //Published here because the bootstrap registers by side effect, and the vibration system has to build the option
    public static VibrationParticleType Vibration { get; private set; } = null!;

    //SculkSoul the sculk soul particle, maps to vanilla ParticleTypes.SCULK_SOUL
    //Published for the same reason: the catalyst spits it out and the bootstrap keeps no reference
    public static SimpleParticleType SculkSoul { get; private set; } = null!;

    //Combat/squid particles that are sent from entity code, maps to the matching vanilla constants
    public static SimpleParticleType Bubble { get; private set; } = null!;
    public static SimpleParticleType SquidInk { get; private set; } = null!;
    public static SimpleParticleType GlowSquidInk { get; private set; } = null!;
    public static SimpleParticleType Glow { get; private set; } = null!;
    public static SimpleParticleType Smoke { get; private set; } = null!;

    public static SimpleParticleType Enchant { get; private set; } = null!;

    public static SimpleParticleType Nautilus { get; private set; } = null!;

    public static SimpleParticleType DustPlume { get; private set; } = null!;
    public static SimpleParticleType Explosion { get; private set; } = null!;
    public static SimpleParticleType Cloud { get; private set; } = null!;
    public static SimpleParticleType Flame { get; private set; } = null!;
    public static SimpleParticleType Poof { get; private set; } = null!;
    public static SimpleParticleType Portal { get; private set; } = null!;
    public static SimpleParticleType HappyVillager { get; private set; } = null!;
    public static SimpleParticleType Mycelium { get; private set; } = null!;
    public static SimpleParticleType Splash { get; private set; } = null!;
    public static SimpleParticleType ItemSlime { get; private set; } = null!;
    public static SimpleParticleType SulfurCubeGoo { get; private set; } = null!;
    public static SimpleParticleType SulfurBubbles { get; private set; } = null!;
    public static ColorParticleType EntityEffect { get; private set; } = null!;
    public static PowerParticleType DragonBreath { get; private set; } = null!;
    public static BlockParticleType Block { get; private set; } = null!;
    public static SimpleParticleType Gust { get; private set; } = null!;
    public static SimpleParticleType SmallGust { get; private set; } = null!;
    public static SimpleParticleType GustEmitterLarge { get; private set; } = null!;
    public static SimpleParticleType GustEmitterSmall { get; private set; } = null!;
    //Trial chamber particles read by the trial spawner state machine, vault display and ominous item spawner
    public static SimpleParticleType SmallFlame { get; private set; } = null!;
    public static SimpleParticleType SoulFireFlame { get; private set; } = null!;
    public static SimpleParticleType TrialSpawnerDetection { get; private set; } = null!;
    public static SimpleParticleType TrialSpawnerDetectionOminous { get; private set; } = null!;
    public static SimpleParticleType VaultConnection { get; private set; } = null!;
    public static SimpleParticleType OminousSpawning { get; private set; } = null!;
    public static SimpleParticleType RaidOmen { get; private set; } = null!;
    public static SimpleParticleType TrialOmen { get; private set; } = null!;

    //Bootstrap registers all built-in particle types in vanilla declaration order, idempotent
    public static void Bootstrap()
    {
        if (_bootstrapped) return;
        _bootstrapped = true;
        Simple("angry_villager", false);                                  //0
        Block = BlockType("block", false);                                //1
        BlockType("block_marker", true);                                  //2
        Bubble = Simple("bubble", false);                                          //3
        SulfurBubbles = Simple("sulfur_bubbles", false);                 //4
        Simple("noxious_gas", false);                                     //5
        Simple("noxious_gas_cloud", false);                               //6
        GeyserType("geyser", true);                                       //7
        GeyserBaseType("geyser_base", true);                              //8
        GeyserBaseType("geyser_poof", true);                              //9
        GeyserType("geyser_plume", true);                                 //10
        Cloud = Simple("cloud", false);                                   //11
        Simple("copper_fire_flame", false);                               //12
        Simple("crit", false);                                            //13
        Simple("damage_indicator", true);                                 //14
        DragonBreath = PowerType("dragon_breath", false);                 //15
        Simple("dripping_lava", false);                                   //16
        Simple("falling_lava", false);                                    //17
        Simple("landing_lava", false);                                    //18
        Simple("dripping_water", false);                                  //19
        Simple("falling_water", false);                                   //20
        DustType("dust", false);                                          //21
        DustColorTransitionType("dust_color_transition", false);           //22
        SpellType("effect", false);                                       //23
        Simple("elder_guardian", true);                                   //24
        Simple("enchanted_hit", false);                                   //25
        Enchant = Simple("enchant", false);                               //26
        Simple("end_rod", false);                                         //27
        EntityEffect = ColorType("entity_effect", false);                 //28
        Simple("explosion_emitter", true);                                //29
        Explosion = Simple("explosion", true);                                        //30
        Gust = Simple("gust", true);                                             //31
        SmallGust = Simple("small_gust", false);                                      //32
        GustEmitterLarge = Simple("gust_emitter_large", true);                               //33
        GustEmitterSmall = Simple("gust_emitter_small", true);                               //34
        Simple("sonic_boom", true);                                       //35
        BlockType("falling_dust", false);                                 //36
        Simple("firework", false);                                        //37
        Simple("fishing", false);                                         //38
        Flame = Simple("flame", false);                                   //39
        Simple("infested", false);                                        //40
        Simple("cherry_leaves", false);                                   //41
        Simple("pale_oak_leaves", false);                                 //42
        ColorType("tinted_leaves", false);                                //43
        SculkSoul = Simple("sculk_soul", false);                          //44
        SculkChargeType("sculk_charge", true);                            //45
        Simple("sculk_charge_pop", true);                                 //46
        SoulFireFlame = Simple("soul_fire_flame", false);                 //47
        Simple("soul", false);                                            //48
        ColorType("flash", false);                                        //49
        HappyVillager = Simple("happy_villager", false);                  //50
        Simple("composter", false);                                       //51
        Simple("heart", false);                                           //52
        SpellType("instant_effect", false);                               //53
        ItemType("item", false);                                          //54
        Vibration = VibrationType("vibration", true);                     //55
        TrailType("trail", false);                                        //56
        Simple("pause_mob_growth", false);                                //57
        Simple("reset_mob_growth", false);                                //58
        ItemSlime = Simple("item_slime", false);                          //59
        Simple("item_cobweb", false);                                     //60
        Simple("item_snowball", false);                                   //61
        Simple("large_smoke", false);                                     //62
        Simple("lava", false);                                            //63
        Mycelium = Simple("mycelium", false);                             //64
        Simple("note", false);                                            //65
        Poof = Simple("poof", true);                                      //66
        Portal = Simple("portal", false);                                 //67
        Simple("rain", false);                                            //68
        Smoke = Simple("smoke", false);                                           //69
        Simple("white_smoke", false);                                     //70
        Simple("sneeze", false);                                          //71
        Simple("spit", true);                                             //72
        SquidInk = Simple("squid_ink", true);                                        //73
        Simple("sweep_attack", true);                                     //74
        Simple("totem_of_undying", false);                                //75
        Simple("underwater", false);                                      //76
        Splash = Simple("splash", false);                                 //77
        Simple("witch", false);                                           //78
        Simple("bubble_pop", false);                                      //79
        Simple("current_down", false);                                    //80
        Simple("bubble_column_up", false);                                //81
        Nautilus = Simple("nautilus", false);                             //82
        Simple("dolphin", false);                                         //83
        Simple("campfire_cosy_smoke", true);                              //84
        Simple("campfire_signal_smoke", true);                            //85
        Simple("dripping_honey", false);                                  //86
        Simple("falling_honey", false);                                   //87
        Simple("landing_honey", false);                                   //88
        Simple("falling_nectar", false);                                  //89
        Simple("falling_spore_blossom", false);                           //90
        Simple("ash", false);                                             //91
        Simple("crimson_spore", false);                                   //92
        Simple("warped_spore", false);                                    //93
        Simple("spore_blossom_air", false);                               //94
        Simple("dripping_obsidian_tear", false);                          //95
        Simple("falling_obsidian_tear", false);                           //96
        Simple("landing_obsidian_tear", false);                           //97
        Simple("reverse_portal", false);                                  //98
        Simple("white_ash", false);                                       //99
        SmallFlame = Simple("small_flame", false);                        //100
        Simple("snowflake", false);                                       //101
        Simple("dripping_dripstone_lava", false);                         //102
        Simple("falling_dripstone_lava", false);                          //103
        Simple("dripping_dripstone_water", false);                        //104
        Simple("falling_dripstone_water", false);                         //105
        GlowSquidInk = Simple("glow_squid_ink", true);                                   //106
        Glow = Simple("glow", true);                                             //107
        Simple("wax_on", true);                                           //108
        Simple("wax_off", true);                                          //109
        Simple("electric_spark", true);                                   //110
        Simple("scrape", true);                                           //111
        ShriekType("shriek", false);                                      //112
        Simple("egg_crack", false);                                       //113
        DustPlume = Simple("dust_plume", false);                          //114
        TrialSpawnerDetection = Simple("trial_spawner_detection", true);  //115
        TrialSpawnerDetectionOminous = Simple("trial_spawner_detection_ominous", true); //116
        VaultConnection = Simple("vault_connection", true);               //117
        BlockType("dust_pillar", false);                                  //118
        OminousSpawning = Simple("ominous_spawning", true);               //119
        RaidOmen = Simple("raid_omen", false);                            //120
        TrialOmen = Simple("trial_omen", false);                          //121
        BlockType("block_crumble", false);                                //122
        Simple("firefly", false);                                         //123
        SulfurCubeGoo = Simple("sulfur_cube_goo", false);                 //124
    }

    //Find fetches the particle type by registry name; returns null when unregistered or not implemented by this subsystem
    public static ParticleType? Find(Identifier id)
        => BuiltInRegistries.PARTICLE_TYPE.GetValue(id) as ParticleType;

    private static SimpleParticleType Simple(string path, bool overrideLimiter)
        => Register(path, new SimpleParticleType(overrideLimiter));

    private static BlockParticleType BlockType(string path, bool overrideLimiter)
        => Register(path, new BlockParticleType(overrideLimiter));

    private static ItemParticleType ItemType(string path, bool overrideLimiter)
        => Register(path, new ItemParticleType(overrideLimiter));

    private static DustParticleType DustType(string path, bool overrideLimiter)
        => Register(path, new DustParticleType(overrideLimiter));

    private static DustColorTransitionParticleType DustColorTransitionType(string path, bool overrideLimiter)
        => Register(path, new DustColorTransitionParticleType(overrideLimiter));

    private static ColorParticleType ColorType(string path, bool overrideLimiter)
        => Register(path, new ColorParticleType(overrideLimiter));

    private static PowerParticleType PowerType(string path, bool overrideLimiter)
        => Register(path, new PowerParticleType(overrideLimiter));

    private static SpellParticleType SpellType(string path, bool overrideLimiter)
        => Register(path, new SpellParticleType(overrideLimiter));

    private static SculkChargeParticleType SculkChargeType(string path, bool overrideLimiter)
        => Register(path, new SculkChargeParticleType(overrideLimiter));

    private static ShriekParticleType ShriekType(string path, bool overrideLimiter)
        => Register(path, new ShriekParticleType(overrideLimiter));

    private static VibrationParticleType VibrationType(string path, bool overrideLimiter)
        => Register(path, new VibrationParticleType(overrideLimiter));

    private static TrailParticleType TrailType(string path, bool overrideLimiter)
        => Register(path, new TrailParticleType(overrideLimiter));

    private static GeyserParticleType GeyserType(string path, bool overrideLimiter)
        => Register(path, new GeyserParticleType(overrideLimiter));

    private static GeyserBaseParticleType GeyserBaseType(string path, bool overrideLimiter)
        => Register(path, new GeyserBaseParticleType(overrideLimiter));

    //Register registered in call order; the registry id is decided by registration order
    private static T Register<T>(string path, T type) where T : ParticleType
    {
        var id = Identifier.WithDefaultNamespace(path);
        BuiltInRegistries.PARTICLE_TYPE.Register(
            ResourceKey<NacreCraft.Registry.ParticleType<object>>.Create(Registries.PARTICLE_TYPE, id),
            type, RegistrationInfo.BuiltIn);
        return type;
    }

    //ParticleOptionsCodec particle option codec, maps to the vanilla ByteBufCodecs.registry + dispatch combination
    private sealed class ParticleOptionsCodec : StreamCodec<RegistryFriendlyByteBuf, ParticleOptions>
    {
        public ParticleOptions Decode(RegistryFriendlyByteBuf buf)
        {
            var id = buf.ReadVarInt();
            var type = BuiltInRegistries.PARTICLE_TYPE.ById(id) as ParticleType
                ?? throw new InvalidOperationException($"unknown particle type id {id}");
            return type.ReadParameters(buf);
        }

        public void Encode(RegistryFriendlyByteBuf buf, ParticleOptions value)
        {
            var type = value.Type;
            var id = BuiltInRegistries.PARTICLE_TYPE.GetId(type);
            if (id < 0) throw new InvalidOperationException($"particle type not registered: {type}");
            buf.WriteVarInt(id);
            type.WriteParameters(buf, value);
        }
    }
}

