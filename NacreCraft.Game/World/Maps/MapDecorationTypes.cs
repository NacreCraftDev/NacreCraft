using NacreCraft.Game.World.Items;
using NacreCraft.Registry;
using MapColor = NacreCraft.Registry.MapColor;

namespace NacreCraft.Game.World.Maps;

//MapDecorationTypes built-in map decoration descriptors, maps to vanilla net.minecraft.world.level.saveddata.maps.MapDecorationTypes
public static class MapDecorationTypes
{
    private const int CopperColor = 12741452;

    public static readonly Holder<NacreCraft.Registry.MapDecorationType> PLAYER = Register("player", "player", false, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> FRAME = Register("frame", "frame", true, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> RED_MARKER = Register("red_marker", "red_marker", false, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> BLUE_MARKER = Register("blue_marker", "blue_marker", false, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> TARGET_X = Register("target_x", "target_x", true, false);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> TARGET_POINT = Register("target_point", "target_point", true, false);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> PLAYER_OFF_MAP = Register("player_off_map", "player_off_map", false, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> PLAYER_OFF_LIMITS = Register("player_off_limits", "player_off_limits", false, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> WOODLAND_MANSION = Register("mansion", "woodland_mansion", true, 5393476, true, false);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> OCEAN_MONUMENT = Register("monument", "ocean_monument", true, 3830373, true, false);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> WHITE_BANNER = Register("banner_white", "white_banner", true, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> ORANGE_BANNER = Register("banner_orange", "orange_banner", true, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> MAGENTA_BANNER = Register("banner_magenta", "magenta_banner", true, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> LIGHT_BLUE_BANNER = Register("banner_light_blue", "light_blue_banner", true, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> YELLOW_BANNER = Register("banner_yellow", "yellow_banner", true, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> LIME_BANNER = Register("banner_lime", "lime_banner", true, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> PINK_BANNER = Register("banner_pink", "pink_banner", true, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> GRAY_BANNER = Register("banner_gray", "gray_banner", true, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> LIGHT_GRAY_BANNER = Register("banner_light_gray", "light_gray_banner", true, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> CYAN_BANNER = Register("banner_cyan", "cyan_banner", true, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> PURPLE_BANNER = Register("banner_purple", "purple_banner", true, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> BLUE_BANNER = Register("banner_blue", "blue_banner", true, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> BROWN_BANNER = Register("banner_brown", "brown_banner", true, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> GREEN_BANNER = Register("banner_green", "green_banner", true, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> RED_BANNER = Register("banner_red", "red_banner", true, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> BLACK_BANNER = Register("banner_black", "black_banner", true, true);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> RED_X = Register("red_x", "red_x", true, false);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> DESERT_VILLAGE = Register("village_desert", "desert_village", true, MapColor.ColorLightGray.Col, true, false);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> PLAINS_VILLAGE = Register("village_plains", "plains_village", true, MapColor.ColorLightGray.Col, true, false);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> SAVANNA_VILLAGE = Register("village_savanna", "savanna_village", true, MapColor.ColorLightGray.Col, true, false);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> SNOWY_VILLAGE = Register("village_snowy", "snowy_village", true, MapColor.ColorLightGray.Col, true, false);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> TAIGA_VILLAGE = Register("village_taiga", "taiga_village", true, MapColor.ColorLightGray.Col, true, false);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> JUNGLE_TEMPLE = Register("jungle_temple", "jungle_temple", true, MapColor.ColorLightGray.Col, true, false);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> SWAMP_HUT = Register("swamp_hut", "swamp_hut", true, MapColor.ColorLightGray.Col, true, false);
    public static readonly Holder<NacreCraft.Registry.MapDecorationType> TRIAL_CHAMBERS = Register("trial_chambers", "trial_chambers", true, CopperColor, true, false);

    private static readonly IReadOnlyDictionary<DyeColor, Holder<NacreCraft.Registry.MapDecorationType>> BannerByColor =
        new Dictionary<DyeColor, Holder<NacreCraft.Registry.MapDecorationType>>
        {
            [DyeColor.White] = WHITE_BANNER,
            [DyeColor.Orange] = ORANGE_BANNER,
            [DyeColor.Magenta] = MAGENTA_BANNER,
            [DyeColor.LightBlue] = LIGHT_BLUE_BANNER,
            [DyeColor.Yellow] = YELLOW_BANNER,
            [DyeColor.Lime] = LIME_BANNER,
            [DyeColor.Pink] = PINK_BANNER,
            [DyeColor.Gray] = GRAY_BANNER,
            [DyeColor.LightGray] = LIGHT_GRAY_BANNER,
            [DyeColor.Cyan] = CYAN_BANNER,
            [DyeColor.Purple] = PURPLE_BANNER,
            [DyeColor.Blue] = BLUE_BANNER,
            [DyeColor.Brown] = BROWN_BANNER,
            [DyeColor.Green] = GREEN_BANNER,
            [DyeColor.Red] = RED_BANNER,
            [DyeColor.Black] = BLACK_BANNER,
        };

    //Bootstrap forces the static field initializers to register every decoration type before the registry freezes
    public static void Bootstrap()
    {
        _ = PLAYER;
        _ = TRIAL_CHAMBERS;
    }

    //ForBanner returns the banner decoration matching a dye color, maps to vanilla MapBanner.getDecoration
    public static Holder<NacreCraft.Registry.MapDecorationType> ForBanner(DyeColor color)
        => BannerByColor.TryGetValue(color, out var holder) ? holder : WHITE_BANNER;

    private static Holder<NacreCraft.Registry.MapDecorationType> Register(string name, string assetName,
        bool showOnItemFrame, bool trackCount)
        => Register(name, assetName, showOnItemFrame, -1, false, trackCount);

    private static Holder<NacreCraft.Registry.MapDecorationType> Register(string name, string assetName,
        bool showOnItemFrame, int mapColor, bool explorationMapElement, bool trackCount)
    {
        var key = ResourceKey<NacreCraft.Registry.MapDecorationType>.Create(
            Registries.MAP_DECORATION_TYPE, Identifier.WithDefaultNamespace(name));
        var type = new MapDecorationType(Identifier.WithDefaultNamespace(assetName), showOnItemFrame,
            mapColor, explorationMapElement, trackCount);
        return Registry<NacreCraft.Registry.MapDecorationType>.RegisterForHolder(
            BuiltInRegistries.MAP_DECORATION_TYPE, key, type);
    }
}
