using NacreCraft.Codec;
using NacreCraft.Network;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items;

//DyeColor the sixteen dye colors and their texture/map/firework values, maps to vanilla net.minecraft.world.item.DyeColor
//Vanilla is an enum with six fields; C# enums cannot carry fields, so this is a value class with static instances
public sealed class DyeColor
{
    public static readonly DyeColor White = new(0, "white", 16383998, MapColor.Snow, MapColor.TerracottaWhite, 15790320, 16777215);
    public static readonly DyeColor Orange = new(1, "orange", 16351261, MapColor.ColorOrange, MapColor.TerracottaOrange, 15435844, 16738335);
    public static readonly DyeColor Magenta = new(2, "magenta", 13061821, MapColor.ColorMagenta, MapColor.TerracottaMagenta, 12801229, 16711935);
    public static readonly DyeColor LightBlue = new(3, "light_blue", 3847130, MapColor.ColorLightBlue, MapColor.TerracottaLightBlue, 6719955, 10141901);
    public static readonly DyeColor Yellow = new(4, "yellow", 16701501, MapColor.ColorYellow, MapColor.TerracottaYellow, 14602026, 16776960);
    public static readonly DyeColor Lime = new(5, "lime", 8439583, MapColor.ColorLightGreen, MapColor.TerracottaLightGreen, 4312372, 12582656);
    public static readonly DyeColor Pink = new(6, "pink", 15961002, MapColor.ColorPink, MapColor.TerracottaPink, 14188952, 16738740);
    public static readonly DyeColor Gray = new(7, "gray", 4673362, MapColor.ColorGray, MapColor.TerracottaGray, 4408131, 8421504);
    public static readonly DyeColor LightGray = new(8, "light_gray", 10329495, MapColor.ColorLightGray, MapColor.TerracottaLightGray, 11250603, 13882323);
    public static readonly DyeColor Cyan = new(9, "cyan", 1481884, MapColor.ColorCyan, MapColor.TerracottaCyan, 2651799, 65535);
    public static readonly DyeColor Purple = new(10, "purple", 8991416, MapColor.ColorPurple, MapColor.TerracottaPurple, 8073150, 10494192);
    public static readonly DyeColor Blue = new(11, "blue", 3949738, MapColor.ColorBlue, MapColor.TerracottaBlue, 2437522, 255);
    public static readonly DyeColor Brown = new(12, "brown", 8606770, MapColor.ColorBrown, MapColor.TerracottaBrown, 5320730, 9127187);
    public static readonly DyeColor Green = new(13, "green", 6192150, MapColor.ColorGreen, MapColor.TerracottaGreen, 3887386, 65280);
    public static readonly DyeColor Red = new(14, "red", 11546150, MapColor.ColorRed, MapColor.TerracottaRed, 11743532, 0xFF0000);
    public static readonly DyeColor Black = new(15, "black", 1908001, MapColor.ColorBlack, MapColor.TerracottaBlack, 1973019, 0);

    public static readonly IReadOnlyList<DyeColor> Values = new[]
    {
        White, Orange, Magenta, LightBlue, Yellow, Lime, Pink, Gray, LightGray, Cyan, Purple, Blue, Brown, Green, Red, Black,
    };

    private static readonly Dictionary<int, DyeColor> ByFirework = Values.ToDictionary(color => color.FireworkColor);

    private DyeColor(int id, string name, int textureDiffuseColor, MapColor mapColor, MapColor terracottaColor,
        int fireworkColor, int textColor)
    {
        Id = id;
        Name = name;
        TextureDiffuseColor = unchecked((int)0xFF000000) | textureDiffuseColor;
        MapColor = mapColor;
        TerracottaColor = terracottaColor;
        FireworkColor = fireworkColor;
        TextColor = unchecked((int)0xFF000000) | textColor;
    }

    public int Id { get; }
    public string Name { get; }
    public int TextureDiffuseColor { get; }
    public MapColor MapColor { get; }
    public MapColor TerracottaColor { get; }
    public int FireworkColor { get; }
    public int TextColor { get; }

    public static readonly Codec<DyeColor> Codec = Codecs.String.ComapFlatMap(
        name => TryByName(name) is { } color
            ? DataResult<DyeColor>.Success(color)
            : DataResult<DyeColor>.Error(() => $"Unknown dye color '{name}'"),
        color => color.Name);

    public static readonly StreamCodec<FriendlyByteBuf, DyeColor> StreamCodec =
        ByteBufCodecs.VarInt.Map(ById, color => color.Id);

    public static DyeColor ById(int id) => id is >= 0 and <= 15 ? Values[id] : White;

    public static DyeColor ByFireworkColor(int color)
        => ByFirework.TryGetValue(color, out var dye) ? dye : White;

    public string GetSerializedName() => Name;

    private static DyeColor? TryByName(string name)
    {
        foreach (var color in Values)
        {
            if (string.Equals(color.Name, name, StringComparison.Ordinal)) return color;
        }
        return null;
    }
}
