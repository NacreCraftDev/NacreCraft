namespace NacreCraft.Game.Stats;

//StatFormatter display conversion for a statistic value, maps to vanilla net.minecraft.stats.StatFormatter
public enum StatFormatter
{
    Default,
    Time,
    Distance,
    DivideByTen,
}

public static class StatFormatters
{
    //Format converts a raw counter into the text the client shows for it
    public static string Format(StatFormatter formatter, long value) => formatter switch
    {
        StatFormatter.Time => FormatTime(value),
        StatFormatter.Distance => FormatDistance(value),
        StatFormatter.DivideByTen => (value / 10.0).ToString("0.##"),
        _ => value.ToString(),
    };

    private static string FormatTime(long ticks)
    {
        var totalSeconds = ticks / 20;
        var hours = totalSeconds / 3600;
        var minutes = totalSeconds % 3600 / 60;
        var seconds = totalSeconds % 60;
        return hours > 0 ? $"{hours}h {minutes}m {seconds}s" : $"{minutes}m {seconds}s";
    }

    private static string FormatDistance(long centimeters)
    {
        var meters = centimeters / 100.0;
        return meters >= 1000 ? $"{meters / 1000.0:0.##} km" : $"{meters:0.##} m";
    }
}
