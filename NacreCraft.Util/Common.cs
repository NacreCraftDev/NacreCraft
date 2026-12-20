using System.Runtime.CompilerServices;
using NacreCraft.Codec;
using NacreCraft.Primitives;

namespace NacreCraft.Util;

//marker attribute for debug-only members, maps to vanilla net.minecraft.util.VisibleForDebug
[AttributeUsage(AttributeTargets.All)]
public sealed class VisibleForDebug : Attribute { }

//single-input float function, maps to vanilla net.minecraft.util.ToFloatFunction
public interface ToFloatFunction<in T>
{
    float ApplyAsFloat(T value);
}

//crypto failure wrapping checked exceptions, maps to vanilla net.minecraft.util.CryptException
public class CryptException : Exception
{
    public CryptException(Exception cause) : base(cause.Message, cause) { }
    public CryptException(string message) : base(message) { }
}

//linear congruential generator helper, maps to vanilla net.minecraft.util.LinearCongruentialGenerator
public static class LinearCongruentialGenerator
{
    private const long Multiplier = 6364136223846793005L;
    private const long Increment = 1442695040888963407L;

    public static long Next(long rval, long c) => unchecked((rval * ((rval * Multiplier) + Increment)) + c);
}

//time constants and helpers, maps to vanilla net.minecraft.util.TimeUtil
//RangeOfSeconds returns a (min,max) pair instead of UniformInt because UniformInt belongs to the Game layer
public static class TimeUtil
{
    public const long NanosecondsPerSecond = 1_000_000_000L;
    public const long NanosecondsPerMillisecond = 1_000_000L;
    public const long MillisecondsPerSecond = 1000L;
    public const long SecondsPerHour = 3600L;
    public const int SecondsPerMinute = 60;

    public static (int Min, int Max) RangeOfSeconds(int minInclusive, int maxInclusive)
        => (minInclusive * 20, maxInclusive * 20);
}

//common ARGB color constants, maps to vanilla net.minecraft.util.CommonColors
public static class CommonColors
{
    public const int White = -1;
    public const int Black = -16777216;
    public const int Gray = -8355712;
    public const int DarkGray = -12566464;
    public const int LightGray = -6250336;
    public const int LighterGray = -4539718;
    public const int Red = -65536;
    public const int SoftRed = -2142128;
    public const int Green = -16711936;
    public const int Blue = -16776961;
    public const int Yellow = -256;
    public const int SoftYellow = -171;
    public const int DarkPurple = -11534256;
    public const int HighContrastDiamond = -11010079;
    public const int CosmosPink = -13108;
    public const int TextGray = -2039584;
}

//external links shown in UI, maps to vanilla net.minecraft.util.CommonLinks
public static class CommonLinks
{
    public const string ExtendRealmsLink = "https://aka.ms/ExtendJavaRealms";
    public const string IntentionalGameDesignBugId = "MCPE-28723";
    public static readonly Uri Gdpr = new("https://aka.ms/MinecraftGDPR");
    public static readonly Uri Eula = new("https://aka.ms/MinecraftEULA");
    public static readonly Uri PrivacyStatement = new("http://go.microsoft.com/fwlink/?LinkId=521839");
    public static readonly Uri Attribution = new("https://aka.ms/MinecraftJavaAttribution");
    public static readonly Uri Licenses = new("https://aka.ms/MinecraftJavaLicenses");
    public static readonly Uri BuyMinecraftJava = new("https://aka.ms/BuyMinecraftJava");
    public static readonly Uri AccountSettings = new("https://aka.ms/JavaAccountSettings");
    public static readonly Uri SnapshotFeedback = new("https://aka.ms/snapshotfeedback?ref=game");
    public static readonly Uri ReleaseFeedback = new("https://aka.ms/javafeedback?ref=game");
    public static readonly Uri SnapshotBugsFeedback = new("https://aka.ms/snapshotbugs?ref=game");
    public static readonly Uri GeneralHelp = new("https://aka.ms/Minecraft-Support");
    public static readonly Uri AccessibilityHelp = new("https://aka.ms/MinecraftJavaAccessibility");
    public static readonly Uri ReportingHelp = new("https://aka.ms/aboutjavareporting");
    public static readonly Uri SuspensionHelp = new("https://aka.ms/mcjavamoderation");
    public static readonly Uri BlockingHelp = new("https://aka.ms/javablocking");
    public static readonly Uri SymlinkHelp = new("https://aka.ms/MinecraftSymLinks");
    public static readonly Uri PrivacyAndOnlineSettings = new("https://aka.ms/MinecraftJavaXboxPrivacyAndSafety");
    public static readonly Uri StartRealmsTrial = new("https://aka.ms/startjavarealmstrial");
    public static readonly Uri BuyRealms = new("https://aka.ms/BuyJavaRealms");
    public static readonly Uri RealmsTerms = new("https://aka.ms/MinecraftRealmsTerms");
    public static readonly Uri RealmsContentCreation = new("https://aka.ms/MinecraftRealmsContentCreator");
    public static readonly Uri IntentionalGameDesignBug = new("https://bugs.mojang.com/browse/MCPE-28723");

    public static string ExtendRealms(string? subscriptionId, Guid profileId, bool trial)
        => subscriptionId is null
            ? ExtendRealmsLink
            : ExtendRealms(subscriptionId, profileId) + "&ref=" + (trial ? "expiredTrial" : "expiredRealm");

    public static string ExtendRealms(string? subscriptionId, Guid profileId)
        => subscriptionId is null
            ? ExtendRealmsLink
            : "https://aka.ms/ExtendJavaRealms?subscriptionId=" + subscriptionId + "&profileId=" + profileId.ToString("N");
}

//ARGB color value record, maps to vanilla net.minecraft.util.ColorRGBA
//The codec uses an 8 digit lowercase hex string, matching HexFormat.toHexDigits(int)
public readonly struct ColorRGBA : IEquatable<ColorRGBA>
{
    public static readonly Codec<ColorRGBA> CODEC = Codecs.String.ComapFlatMap(
        text => uint.TryParse(text, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out var rgba)
            ? DataResult<ColorRGBA>.Success(new ColorRGBA(unchecked((int)rgba)))
            : DataResult<ColorRGBA>.Error(() => $"Invalid ARGB color: {text}"),
        value => value.Rgba.ToString("x8"));

    public int Rgba { get; }

    public ColorRGBA(int rgba) => Rgba = rgba;

    public bool Equals(ColorRGBA other) => Rgba == other.Rgba;
    public override bool Equals(object? obj) => obj is ColorRGBA other && Equals(other);
    public override int GetHashCode() => Rgba;
    public override string ToString() => Rgba.ToString("x8");
}

//smooth double low-pass filter, maps to vanilla net.minecraft.util.SmoothDouble
public sealed class SmoothDouble
{
    private double _targetValue;
    private double _remainingValue;
    private double _lastAmount;

    public double GetNewDeltaValue(double targetDelta, double time)
    {
        _targetValue += targetDelta;
        var delta = _targetValue - _remainingValue;
        var newLastAmount = _lastAmount + (delta - _lastAmount) * 0.5d;
        var deltaSign = Math.Sign(delta);
        if (deltaSign * delta > deltaSign * _lastAmount) delta = newLastAmount;
        _lastAmount = newLastAmount;
        _remainingValue += delta * time;
        return delta * time;
    }

    public void Reset()
    {
        _targetValue = 0.0d;
        _remainingValue = 0.0d;
        _lastAmount = 0.0d;
    }
}

//throttles a counter toward a threshold, maps to vanilla net.minecraft.util.TickThrottler
public sealed class TickThrottler(int incrementStep, int threshold)
{
    private int _count;

    public void Increment() => _count += incrementStep;

    public void Tick()
    {
        if (_count > 0) _count--;
    }

    public bool IsUnderThreshold() => threshold <= 0 || _count < threshold;
}

//binary animation ramp with easing, maps to vanilla net.minecraft.util.BinaryAnimator
public sealed class BinaryAnimator
{
    private readonly int _animationLength;
    private readonly EasingType _easing;
    private int _ticks;
    private int _ticksOld;

    public BinaryAnimator(int animationLength, EasingType easing)
    {
        _animationLength = animationLength;
        _easing = easing;
    }

    public BinaryAnimator(int animationLength) : this(animationLength, EasingType.Linear) { }

    public void Tick(bool active)
    {
        _ticksOld = _ticks;
        if (active)
        {
            if (_ticks < _animationLength) _ticks++;
        }
        else if (_ticks > 0)
        {
            _ticks--;
        }
    }

    public float GetFactor(float partialTicks)
    {
        var denominator = Math.Max(1, _animationLength);
        var factor = (_ticksOld + (_ticks - _ticksOld) * partialTicks) / denominator;
        return _easing.Apply(factor);
    }
}

//calendar date helpers for seasonal cosmetics, maps to vanilla net.minecraft.util.SpecialDates
public static class SpecialDates
{
    public readonly record struct MonthDay(int Month, int Day);

    public static readonly MonthDay Halloween = new(10, 31);
    public static readonly IReadOnlyList<MonthDay> ChristmasRange = new[]
    {
        new MonthDay(12, 24), new MonthDay(12, 25), new MonthDay(12, 26),
    };
    public static readonly MonthDay Christmas = new(12, 24);
    public static readonly MonthDay NewYear = new(1, 1);

    public static MonthDay DayNow()
    {
        var now = DateTime.Now;
        return new MonthDay(now.Month, now.Day);
    }

    public static bool IsHalloween() => DayNow().Equals(Halloween);

    public static bool IsExtendedChristmas() => ChristmasRange.Contains(DayNow());
}

//dependency graph visitor helper, maps to vanilla net.minecraft.util.Graph
public static class Graph
{
    public static bool DepthFirstSearch<T>(IReadOnlyDictionary<T, ISet<T>> edges, ISet<T> discovered,
        ISet<T> currentlyVisiting, Action<T> reverseTopologicalOrder, T current) where T : notnull
    {
        if (discovered.Contains(current)) return false;
        if (currentlyVisiting.Contains(current)) return true;
        currentlyVisiting.Add(current);
        if (edges.TryGetValue(current, out var nextEdges))
        {
            foreach (var next in nextEdges)
                if (DepthFirstSearch(edges, discovered, currentlyVisiting, reverseTopologicalOrder, next))
                    return true;
        }
        currentlyVisiting.Remove(current);
        discovered.Add(current);
        reverseTopologicalOrder(current);
        return false;
    }
}

//orders entries by required and optional dependencies, maps to vanilla net.minecraft.util.DependencySorter
public sealed class DependencySorter<K, V> where K : notnull where V : DependencySorter<K, V>.IEntry
{
    public interface IEntry
    {
        void VisitRequiredDependencies(Action<K> output);
        void VisitOptionalDependencies(Action<K> output);
    }

    private readonly Dictionary<K, V> _contents = new();

    public DependencySorter<K, V> AddEntry(K id, V value)
    {
        _contents[id] = value;
        return this;
    }

    private void VisitDependenciesAndElement(Dictionary<K, HashSet<K>> dependencies, HashSet<K> alreadyVisited,
        K id, Action<K, V> output)
    {
        if (!alreadyVisited.Add(id)) return;
        if (dependencies.TryGetValue(id, out var next))
            foreach (var dependency in next)
                VisitDependenciesAndElement(dependencies, alreadyVisited, dependency, output);
        if (_contents.TryGetValue(id, out var current)) output(id, current);
    }

    private static bool IsCyclic(Dictionary<K, HashSet<K>> directDependencies, K from, K to)
    {
        if (!directDependencies.TryGetValue(to, out var dependencies)) return false;
        if (dependencies.Contains(from)) return true;
        return dependencies.Any(dep => IsCyclic(directDependencies, from, dep));
    }

    private static void AddDependencyIfNotCyclic(Dictionary<K, HashSet<K>> directDependencies, K from, K to)
    {
        if (IsCyclic(directDependencies, from, to)) return;
        if (!directDependencies.TryGetValue(from, out var set))
            directDependencies[from] = set = new HashSet<K>();
        set.Add(to);
    }

    public void OrderByDependencies(Action<K, V> output)
    {
        var directDependencies = new Dictionary<K, HashSet<K>>();
        foreach (var (id, value) in _contents)
            value.VisitRequiredDependencies(dep => AddDependencyIfNotCyclic(directDependencies, id, dep));
        foreach (var (id, value) in _contents)
            value.VisitOptionalDependencies(dep => AddDependencyIfNotCyclic(directDependencies, id, dep));
        var alreadyVisited = new HashSet<K>();
        foreach (var id in _contents.Keys.ToList())
            VisitDependenciesAndElement(directDependencies, alreadyVisited, id, output);
    }
}

//detects a modified or missing Minecraft jar, maps to vanilla net.minecraft.util.ModCheck
public sealed class ModCheck
{
    public enum Confidence
    {
        ProbablyNot,
        VeryLikely,
        Definitely,
    }

    public Confidence Level { get; }
    public string Description { get; }

    public ModCheck(Confidence confidence, string description)
    {
        Level = confidence;
        Description = description;
    }

    private static string ConfidenceText(Confidence confidence) => confidence switch
    {
        Confidence.ProbablyNot => "Probably not.",
        Confidence.VeryLikely => "Very likely;",
        _ => "Definitely;",
    };

    public bool ShouldReportAsModified() => Level != Confidence.ProbablyNot;

    public ModCheck Merge(ModCheck other)
        => new((int)Level > (int)other.Level ? Level : other.Level, Description + "; " + other.Description);

    public string FullDescription() => ConfidenceText(Level) + " " + Description;

    //Identify compares the expected brand and component signature; the canary type is retained for API compatibility
    public static ModCheck Identify(string expectedBrand, Func<string> actualBrand, string component, Type canaryType)
    {
        var brand = actualBrand();
        if (!expectedBrand.Equals(brand))
            return new ModCheck(Confidence.Definitely, component + " brand changed to '" + brand + "'");
        return new ModCheck(Confidence.ProbablyNot, component + " jar signature and brand is untouched");
    }
}

//string plus compiled value pair, maps to vanilla net.minecraft.util.CompilableString
public sealed class CompilableString<T> : IEquatable<CompilableString<T>>
{
    public string Source { get; }

    public T Compiled { get; }

    private CompilableString(string source, T compiled)
    {
        Source = source;
        Compiled = compiled;
    }

    public static Codec<CompilableString<T>> Codec(Func<string, DataResult<T>> compiler)
        => Codecs.String.ComapFlatMap(
            source => compiler(source).Map(compiled => new CompilableString<T>(source, compiled)),
            value => value.Source);

    public bool Equals(CompilableString<T>? other) => other is not null && Source == other.Source;

    public override bool Equals(object? obj) => obj is CompilableString<T> other && Equals(other);

    public override int GetHashCode() => Source.GetHashCode();

    public override string ToString() => Source;

    //CommandParserHelper adapts a parser to a compiler function, maps to vanilla CompilableString.CommandParserHelper
    //The Brigadier StringReader is replaced by the raw string and a remainder offset tuple
    public abstract class CommandParserHelper
    {
        protected abstract T Parse(string input, out int consumed);

        protected abstract string ErrorMessage(string original, Exception exception);

        public DataResult<T> Apply(string contents)
        {
            try
            {
                var result = Parse(contents, out var consumed);
                if (consumed < contents.Length)
                    return DataResult<T>.Error(() => "Trailing data after command: " + contents[consumed..]);
                return DataResult<T>.Success(result);
            }
            catch (Exception ex)
            {
                return DataResult<T>.Error(() => ErrorMessage(contents, ex));
            }
        }
    }
}

//16-bit angle quantization helper, maps to vanilla net.minecraft.util.SegmentedAnglePrecision
public sealed class SegmentedAnglePrecision
{
    private readonly int _mask;
    private readonly int _precision;
    private readonly float _degreeToAngle;
    private readonly float _angleToDegree;

    public SegmentedAnglePrecision(int bitPrecision)
    {
        if (bitPrecision < 2) throw new ArgumentException("Precision cannot be less than 2 bits", nameof(bitPrecision));
        if (bitPrecision > 30) throw new ArgumentException("Precision cannot be greater than 30 bits", nameof(bitPrecision));
        var twoPi = 1 << bitPrecision;
        _mask = twoPi - 1;
        _precision = bitPrecision;
        _degreeToAngle = twoPi / 360.0f;
        _angleToDegree = 360.0f / twoPi;
    }

    public bool IsSameAxis(int binaryAngleA, int binaryAngleB)
    {
        var semicircleMask = Mask >> 1;
        return (binaryAngleA & semicircleMask) == (binaryAngleB & semicircleMask);
    }

    public int FromDirection(Direction direction)
    {
        if (direction.AxisValue == Direction.Axis.Y) return 0;
        return direction.Get2DDataValue << (_precision - 2);
    }

    public int FromDegreesWithTurns(float degrees) => (int)MathF.Round(degrees * _degreeToAngle);

    public int FromDegrees(float degrees) => Normalize(FromDegreesWithTurns(degrees));

    public float ToDegreesWithTurns(int binaryAngle) => binaryAngle * _angleToDegree;

    public float ToDegrees(int binaryAngle)
    {
        var degrees = ToDegreesWithTurns(Normalize(binaryAngle));
        return degrees >= 180.0f ? degrees - 360.0f : degrees;
    }

    public int Normalize(int binaryAngle) => binaryAngle & _mask;

    public int Mask => _mask;
}

//fixed size 2D lookup cache, maps to vanilla net.minecraft.util.StaticCache2D
public sealed class StaticCache2D<T>
{
    public delegate T Initializer(int x, int z);

    private readonly int _minX;
    private readonly int _minZ;
    private readonly int _sizeX;
    private readonly int _sizeZ;
    private readonly T[] _cache;

    public static StaticCache2D<T> Create(int centerX, int centerZ, int range, Initializer initializer)
        => new(centerX - range, centerZ - range, 2 * range + 1, 2 * range + 1, initializer);

    private StaticCache2D(int minX, int minZ, int sizeX, int sizeZ, Initializer initializer)
    {
        _minX = minX;
        _minZ = minZ;
        _sizeX = sizeX;
        _sizeZ = sizeZ;
        _cache = new T[sizeX * sizeZ];
        for (var x = minX; x < minX + sizeX; x++)
            for (var z = minZ; z < minZ + sizeZ; z++)
                _cache[Index(x, z)] = initializer(x, z);
    }

    public void ForEach(Action<T> consumer)
    {
        foreach (var value in _cache) consumer(value);
    }

    public T Get(int x, int z)
    {
        if (!Contains(x, z))
            throw new ArgumentException($"Requested out of range value ({x},{z}) from {this}");
        return _cache[Index(x, z)];
    }

    public bool Contains(int x, int z)
    {
        var dx = x - _minX;
        var dz = z - _minZ;
        return dx >= 0 && dx < _sizeX && dz >= 0 && dz < _sizeZ;
    }

    public override string ToString() => $"StaticCache2D[{_minX}, {_minZ}, {_minX + _sizeX}, {_minZ + _sizeZ}]";

    private int Index(int x, int z) => (x - _minX) * _sizeZ + (z - _minZ);
}

//Holds a value and its source string, maps to vanilla net.minecraft.util.ReturnableString
//Kept in this file because the vanilla class is a small record-like helper
public readonly record struct ReturnableString<T>(string Source, T Contents);
