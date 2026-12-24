using NacreCraft.Codec;
using NacreCraft.Network;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items.Component;

//DyedItemColor the dye color of a leather item, maps to vanilla net.minecraft.world.item.component.DyedItemColor
public sealed record DyedItemColor(int Rgb)
{
    public const int LeatherColor = -6265536;

    public static readonly Codec<DyedItemColor> Codec =
        Codecs.Int.Xmap(rgb => new DyedItemColor(rgb), value => value.Rgb);

    public static readonly StreamCodec<FriendlyByteBuf, DyedItemColor> StreamCodec =
        ByteBufCodecs.Int.Map(rgb => new DyedItemColor(rgb), value => value.Rgb);

    //GetOrDefault returns the opaque dyed color or the fallback when absent, maps to vanilla getOrDefault
    public static int GetOrDefault(ItemStack itemStack, int defaultColor)
        => itemStack.Get<object>(DataComponents.DYED_COLOR) is DyedItemColor color
            ? NacreCraft.Util.ARGB.Color(255, color.Rgb)
            : defaultColor;

    //ApplyDyes copies the stack with one item and the mixed dye color, maps to vanilla applyDyes(ItemStack, List)
    public static ItemStack ApplyDyes(ItemStack itemStack, IReadOnlyList<DyeColor> dyes)
    {
        var current = itemStack.Get<object>(DataComponents.DYED_COLOR) as DyedItemColor;
        var newColor = ApplyDyes(current, dyes);
        var result = itemStack.CopyWithCount(1);
        result.Set<object>(DataComponents.DYED_COLOR, newColor);
        return result;
    }

    //ApplyDyes mixes the current dye and the new dyes by average channel intensity, maps to vanilla applyDyes(DyedItemColor, List)
    public static DyedItemColor ApplyDyes(DyedItemColor? currentDye, IReadOnlyList<DyeColor> dyes)
    {
        var redTotal = 0;
        var greenTotal = 0;
        var blueTotal = 0;
        var intensityTotal = 0;
        var colorCount = 0;
        if (currentDye is not null)
        {
            var red = NacreCraft.Util.ARGB.Red(currentDye.Rgb);
            var green = NacreCraft.Util.ARGB.Green(currentDye.Rgb);
            var blue = NacreCraft.Util.ARGB.Blue(currentDye.Rgb);
            intensityTotal += Math.Max(red, Math.Max(green, blue));
            redTotal += red;
            greenTotal += green;
            blueTotal += blue;
            colorCount++;
        }
        foreach (var dye in dyes)
        {
            var color = dye.TextureDiffuseColor;
            var red = NacreCraft.Util.ARGB.Red(color);
            var green = NacreCraft.Util.ARGB.Green(color);
            var blue = NacreCraft.Util.ARGB.Blue(color);
            intensityTotal += Math.Max(red, Math.Max(green, blue));
            redTotal += red;
            greenTotal += green;
            blueTotal += blue;
            colorCount++;
        }
        if (colorCount == 0) return new DyedItemColor(0);
        var redAverage = redTotal / colorCount;
        var greenAverage = greenTotal / colorCount;
        var blueAverage = blueTotal / colorCount;
        var averageIntensity = intensityTotal / (float)colorCount;
        var resultIntensity = Math.Max(redAverage, Math.Max(greenAverage, blueAverage));
        if (resultIntensity <= 0f) return new DyedItemColor(NacreCraft.Util.ARGB.Color(0, 0, 0, 0));
        var rgb = NacreCraft.Util.ARGB.Color(0,
            (int)((redAverage * averageIntensity) / resultIntensity),
            (int)((greenAverage * averageIntensity) / resultIntensity),
            (int)((blueAverage * averageIntensity) / resultIntensity));
        return new DyedItemColor(rgb);
    }
}
