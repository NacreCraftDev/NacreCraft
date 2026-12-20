using NacreCraft.Game.World.Items;

namespace NacreCraft.Game.World.Level.Block;

//ColorCollection non-generic companion for the string-based registration path, maps to vanilla ColorCollection.create/prefixWithColor
public static class ColorCollection
{
    public static ColorCollection<string> Create(string value) => ColorCollection<string>.Create(value);

    public static ColorCollection<string> PrefixWithColor(ColorCollection<string> ids)
        => ColorCollection<string>.PrefixWithColor(ids);
}

//ColorCollection the sixteen dye-colored variants of one value, maps to vanilla net.minecraft.world.level.block.ColorCollection
//The order is DyeColor declaration order so Pick and per-color registration line up with vanilla
public sealed class ColorCollection<T>
{
    public const int ColorCount = 16;

    private readonly T[] _values;

    private ColorCollection(T[] values) => _values = values;

    public ColorCollection(
        T white, T orange, T magenta, T lightBlue,
        T yellow, T lime, T pink, T gray,
        T lightGray, T cyan, T purple, T blue,
        T brown, T green, T red, T black)
        => _values = new[]
        {
            white, orange, magenta, lightBlue, yellow, lime, pink, gray,
            lightGray, cyan, purple, blue, brown, green, red, black,
        };

    public T White => _values[0];
    public T Orange => _values[1];
    public T Magenta => _values[2];
    public T LightBlue => _values[3];
    public T Yellow => _values[4];
    public T Lime => _values[5];
    public T Pink => _values[6];
    public T Gray => _values[7];
    public T LightGray => _values[8];
    public T Cyan => _values[9];
    public T Purple => _values[10];
    public T Blue => _values[11];
    public T Brown => _values[12];
    public T Green => _values[13];
    public T Red => _values[14];
    public T Black => _values[15];

    //Values the dye colors in declaration order, maps to vanilla VALUES
    public static readonly ColorCollection<DyeColor> Values = new(
        DyeColor.White, DyeColor.Orange, DyeColor.Magenta, DyeColor.LightBlue,
        DyeColor.Yellow, DyeColor.Lime, DyeColor.Pink, DyeColor.Gray,
        DyeColor.LightGray, DyeColor.Cyan, DyeColor.Purple, DyeColor.Blue,
        DyeColor.Brown, DyeColor.Green, DyeColor.Red, DyeColor.Black);

    //Names the registry names of the dye colors, maps to vanilla NAMES
    public static readonly ColorCollection<string> Names = Values.Map(color => color.Name);

    public static ColorCollection<T> Create(T value)
        => new(Enumerable.Repeat(value, ColorCount).ToArray());

    //PrefixWithColor prepends every color name to the matching base name, maps to vanilla prefixWithColor
    public static ColorCollection<string> PrefixWithColor(ColorCollection<string> ids)
        => ZipMap(Names, ids, static (color, id) => color + "_" + id);

    public T Pick(DyeColor color) => _values[color.Id];

    public IReadOnlyList<T> AsList() => _values;

    public void ForEach(Action<T> consumer)
    {
        foreach (var value in _values) consumer(value);
    }

    public ColorCollection<U> Map<U>(Func<T, U> mapper)
        => new(_values.Select(mapper).ToArray());

    public static void ZipApply<TLeft, TRight>(ColorCollection<TLeft> first, ColorCollection<TRight> second,
        Action<TLeft, TRight> consumer)
    {
        for (var i = 0; i < ColorCount; i++) consumer(first._values[i], second._values[i]);
    }

    public static ColorCollection<R> ZipMap<TLeft, TRight, R>(ColorCollection<TLeft> first,
        ColorCollection<TRight> second, Func<TLeft, TRight, R> operation)
    {
        var values = new R[ColorCount];
        for (var i = 0; i < ColorCount; i++) values[i] = operation(first._values[i], second._values[i]);
        return new ColorCollection<R>(values);
    }

    public override string ToString() => "ColorCollection[" + string.Join(", ", _values) + "]";
}
