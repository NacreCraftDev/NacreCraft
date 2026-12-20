using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using NacreCraft.Codec;

namespace NacreCraft.Util;

//strict JSON parser, maps to vanilla net.minecraft.util.StrictJsonParser
//System.Text.Json rejects malformed syntax, trailing commas and comments by default, matching Gson STRICT mode
public static class StrictJsonParser
{
    private static readonly JsonDocumentOptions StrictOptions = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
    };

    public static JsonNode? Parse(string json)
    {
        var node = JsonNode.Parse(json, documentOptions: StrictOptions);
        return node;
    }

    public static JsonNode? Parse(TextReader reader) => Parse(reader.ReadToEnd());
}

//lenient JSON parser, maps to vanilla net.minecraft.util.LenientJsonParser
//The lenient options allow comments and trailing commas to match Gson's default parser
public static class LenientJsonParser
{
    private static readonly JsonDocumentOptions LenientOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
    };

    public static JsonNode? Parse(string json) => JsonNode.Parse(json, documentOptions: LenientOptions);

    public static JsonNode? Parse(TextReader reader) => Parse(reader.ReadToEnd());
}

//JSON helper APIs, maps to vanilla net.minecraft.util.GsonHelper
//Vanilla uses Gson; NC uses System.Text.Json.Nodes and keeps JsonNode/JsonObject names
public static class GsonHelper
{
    public static bool IsStringValue(JsonObject? node, string name)
        => IsValidPrimitive(node, name) && node![name]!.GetValueKind() == JsonValueKind.String;

    public static bool IsStringValue(JsonNode? node)
        => node is JsonValue && node.GetValueKind() == JsonValueKind.String;

    public static bool IsNumberValue(JsonObject? node, string name)
        => IsValidPrimitive(node, name) && node![name]!.GetValueKind() == JsonValueKind.Number;

    public static bool IsNumberValue(JsonNode? node)
        => node is JsonValue && node.GetValueKind() == JsonValueKind.Number;

    public static bool IsBooleanValue(JsonObject? node, string name)
    {
        if (!IsValidPrimitive(node, name)) return false;
        var kind = node![name]!.GetValueKind();
        return kind is JsonValueKind.True or JsonValueKind.False;
    }

    public static bool IsBooleanValue(JsonNode? node)
    {
        if (node is not JsonValue) return false;
        var kind = node.GetValueKind();
        return kind is JsonValueKind.True or JsonValueKind.False;
    }

    public static bool IsArrayNode(JsonObject? node, string name)
        => IsValidNode(node, name) && node![name] is JsonArray;

    public static bool IsObjectNode(JsonObject? node, string name)
        => IsValidNode(node, name) && node![name] is JsonObject;

    public static bool IsValidPrimitive(JsonObject? node, string name)
        => IsValidNode(node, name) && node![name] is JsonValue;

    public static bool IsValidNode(JsonObject? node, string name) => node is not null && node[name] is not null;

    public static JsonNode GetNonNull(JsonObject node, string name)
    {
        var result = node[name];
        if (result is null) throw new JsonException("Missing field " + name);
        return result;
    }

    public static string ConvertToString(JsonNode? element, string name)
    {
        if (element is JsonValue elementValue && elementValue.GetValueKind() == JsonValueKind.String)
            return elementValue.GetValue<string>();
        throw new JsonException($"Expected {name} to be a string, was {GetType(element)}");
    }

    public static string GetAsString(JsonObject node, string name)
    {
        if (node[name] is not null) return ConvertToString(node[name], name);
        throw new JsonException($"Missing {name}, expected to find a string");
    }

    public static string GetAsString(JsonObject node, string name, string? def)
        => node[name] is not null ? ConvertToString(node[name], name) : def!;

    public static bool ConvertToBoolean(JsonNode? element, string name)
    {
        if (element is JsonValue value)
        {
            var kind = value.GetValueKind();
            if (kind == JsonValueKind.True) return true;
            if (kind == JsonValueKind.False) return false;
        }
        throw new JsonException($"Expected {name} to be a Boolean, was {GetType(element)}");
    }

    public static bool GetAsBoolean(JsonObject node, string name)
    {
        if (node[name] is not null) return ConvertToBoolean(node[name], name);
        throw new JsonException($"Missing {name}, expected to find a Boolean");
    }

    public static bool GetAsBoolean(JsonObject node, string name, bool def)
        => node[name] is not null ? ConvertToBoolean(node[name], name) : def;

    public static double ConvertToDouble(JsonNode? element, string name)
        => TryGetNumber(element, out var number)
            ? number
            : throw new JsonException($"Expected {name} to be a Double, was {GetType(element)}");

    public static double GetAsDouble(JsonObject node, string name)
    {
        if (node[name] is not null) return ConvertToDouble(node[name], name);
        throw new JsonException($"Missing {name}, expected to find a Double");
    }

    public static double GetAsDouble(JsonObject node, string name, double def)
        => node[name] is not null ? ConvertToDouble(node[name], name) : def;

    public static float ConvertToFloat(JsonNode? element, string name)
        => (float)ConvertToDouble(element, name);

    public static float GetAsFloat(JsonObject node, string name)
    {
        if (node[name] is not null) return ConvertToFloat(node[name], name);
        throw new JsonException($"Missing {name}, expected to find a Float");
    }

    public static float GetAsFloat(JsonObject node, string name, float def)
        => node[name] is not null ? ConvertToFloat(node[name], name) : def;

    public static long ConvertToLong(JsonNode? element, string name)
        => TryGetNumber(element, out var number)
            ? (long)number
            : throw new JsonException($"Expected {name} to be a Long, was {GetType(element)}");

    public static long GetAsLong(JsonObject node, string name)
    {
        if (node[name] is not null) return ConvertToLong(node[name], name);
        throw new JsonException($"Missing {name}, expected to find a Long");
    }

    public static long GetAsLong(JsonObject node, string name, long def)
        => node[name] is not null ? ConvertToLong(node[name], name) : def;

    public static int ConvertToInt(JsonNode? element, string name)
        => TryGetNumber(element, out var number)
            ? (int)number
            : throw new JsonException($"Expected {name} to be an Int, was {GetType(element)}");

    public static int GetAsInt(JsonObject node, string name)
    {
        if (node[name] is not null) return ConvertToInt(node[name], name);
        throw new JsonException($"Missing {name}, expected to find an Int");
    }

    public static int GetAsInt(JsonObject node, string name, int def)
        => node[name] is not null ? ConvertToInt(node[name], name) : def;

    public static byte ConvertToByte(JsonNode? element, string name)
        => TryGetNumber(element, out var number)
            ? (byte)number
            : throw new JsonException($"Expected {name} to be a Byte, was {GetType(element)}");

    public static byte GetAsByte(JsonObject node, string name)
    {
        if (node[name] is not null) return ConvertToByte(node[name], name);
        throw new JsonException($"Missing {name}, expected to find a Byte");
    }

    public static byte GetAsByte(JsonObject node, string name, byte def)
        => node[name] is not null ? ConvertToByte(node[name], name) : def;

    public static short ConvertToShort(JsonNode? element, string name)
        => TryGetNumber(element, out var number)
            ? (short)number
            : throw new JsonException($"Expected {name} to be a Short, was {GetType(element)}");

    public static short GetAsShort(JsonObject node, string name)
    {
        if (node[name] is not null) return ConvertToShort(node[name], name);
        throw new JsonException($"Missing {name}, expected to find a Short");
    }

    public static short GetAsShort(JsonObject node, string name, short def)
        => node[name] is not null ? ConvertToShort(node[name], name) : def;

    public static char ConvertToCharacter(JsonNode? element, string name)
    {
        if (element is JsonValue value && value.GetValueKind() == JsonValueKind.String)
        {
            var text = value.GetValue<string>();
            if (text.Length == 1) return text[0];
        }
        throw new JsonException($"Expected {name} to be a Character, was {GetType(element)}");
    }

    public static char GetAsCharacter(JsonObject node, string name)
    {
        if (node[name] is not null) return ConvertToCharacter(node[name], name);
        throw new JsonException($"Missing {name}, expected to find a Character");
    }

    public static char GetAsCharacter(JsonObject node, string name, char def)
        => node[name] is not null ? ConvertToCharacter(node[name], name) : def;

    public static JsonObject ConvertToJsonObject(JsonNode? element, string name)
    {
        if (element is JsonObject obj) return obj;
        throw new JsonException($"Expected {name} to be a JsonObject, was {GetType(element)}");
    }

    public static JsonObject GetAsJsonObject(JsonObject node, string name)
    {
        if (node[name] is not null) return ConvertToJsonObject(node[name], name);
        throw new JsonException($"Missing {name}, expected to find a JsonObject");
    }

    public static JsonObject? GetAsJsonObject(JsonObject node, string name, JsonObject? def)
        => node[name] is not null ? ConvertToJsonObject(node[name], name) : def;

    public static JsonArray ConvertToJsonArray(JsonNode? element, string name)
    {
        if (element is JsonArray array) return array;
        throw new JsonException($"Expected {name} to be a JsonArray, was {GetType(element)}");
    }

    public static JsonArray GetAsJsonArray(JsonObject node, string name)
    {
        if (node[name] is not null) return ConvertToJsonArray(node[name], name);
        throw new JsonException($"Missing {name}, expected to find a JsonArray");
    }

    public static JsonArray? GetAsJsonArray(JsonObject node, string name, JsonArray? def)
        => node[name] is not null ? ConvertToJsonArray(node[name], name) : def;

    public static T ConvertToObject<T>(JsonNode? element, string name, Func<JsonNode, T> deserializer)
    {
        if (element is null) throw new JsonException("Missing " + name);
        return deserializer(element);
    }

    public static T GetAsObject<T>(JsonObject node, string name, Func<JsonNode, T> deserializer)
    {
        if (node[name] is not null) return ConvertToObject(node[name], name, deserializer);
        throw new JsonException("Missing " + name);
    }

    public static T GetAsObject<T>(JsonObject node, string name, T def, Func<JsonNode, T> deserializer)
        => node[name] is not null ? ConvertToObject(node[name], name, deserializer) : def;

    public static string GetType(JsonNode? element)
    {
        if (element is null) return "null (missing)";
        var kind = element.GetValueKind();
        var text = element.ToJsonString();
        if (text.Length > 10) text = text[..5] + "..." + text[^4..];
        return kind switch
        {
            JsonValueKind.Null => "null (json)",
            JsonValueKind.Array => $"an array ({text})",
            JsonValueKind.Object => $"an object ({text})",
            JsonValueKind.Number => $"a number ({text})",
            JsonValueKind.String => text,
            JsonValueKind.True or JsonValueKind.False => $"a boolean ({text})",
            _ => text,
        };
    }

    public static JsonObject Parse(string text)
    {
        var parsed = StrictJsonParser.Parse(text);
        if (parsed is JsonObject obj) return obj;
        throw new JsonException("JSON root is not an object");
    }

    public static JsonObject Parse(TextReader reader) => Parse(reader.ReadToEnd());

    public static JsonArray ParseArray(string text)
    {
        var parsed = StrictJsonParser.Parse(text);
        if (parsed is JsonArray array) return array;
        throw new JsonException("JSON root is not an array");
    }

    public static JsonArray ParseArray(TextReader reader) => ParseArray(reader.ReadToEnd());

    public static string ToStableString(JsonNode? element) => WriteStable(element, sortKeys: true);

    public static string ToStableString(JsonNode? element, bool sortKeys) => WriteStable(element, sortKeys);

    private static string WriteStable(JsonNode? element, bool sortKeys)
    {
        switch (element)
        {
            case null:
                return "null";
            case JsonObject obj:
                var props = sortKeys ? obj.OrderBy(kv => kv.Key, StringComparer.Ordinal) : obj.AsEnumerable();
                return "{" + string.Join(",", props.Select(kv => JsonSerializer.Serialize(kv.Key) + ":" + WriteStable(kv.Value, sortKeys))) + "}";
            case JsonArray array:
                return "[" + string.Join(",", array.Select(item => WriteStable(item, sortKeys))) + "]";
            default:
                return element.ToJsonString();
        }
    }

    public static bool EncodesLongerThan(JsonNode? element, int limit)
        => WriteStable(element, true).Length > limit;

    private static bool TryGetNumber(JsonNode? element, out double number)
    {
        number = 0;
        if (element is not JsonValue value || value.GetValueKind() != JsonValueKind.Number) return false;
        if (value.TryGetValue<double>(out number)) return true;
        if (value.TryGetValue<long>(out var longValue)) { number = longValue; return true; }
        return false;
    }
}

//serialized-name enum-like interface, maps to vanilla net.minecraft.util.StringRepresentable
public interface StringRepresentable
{
    const int PreBuiltMapThreshold = 16;

    string GetSerializedName();

    //StringRepresentableCodec resolves by serialized name and accepts numeric ids as fallback, maps to vanilla StringRepresentableCodec
    public class StringRepresentableCodec<S> : ScalarCodec<S> where S : class, StringRepresentable
    {
        private readonly S[] _values;
        private readonly Func<string, S?> _nameResolver;
        private readonly Func<S, int> _idResolver;

        public StringRepresentableCodec(S[] valueArray, Func<string, S?> nameResolver, Func<S, int> idResolver)
        {
            _values = valueArray;
            _nameResolver = nameResolver;
            _idResolver = idResolver;
        }

        public override DataResult<S> Parse<U>(DynamicOps<U> ops, U input)
        {
            var asString = ops.GetStringValue(input);
            if (asString.Result().IsPresent)
            {
                var name = asString.GetOrThrow();
                var match = _nameResolver(name);
                return match is not null
                    ? DataResult<S>.Success(match)
                    : DataResult<S>.Error(() => $"Unknown serialized name: {name}");
            }
            var asNumber = ops.GetNumberValue(input);
            if (asNumber.Result().IsPresent)
            {
                var index = (int)asNumber.GetOrThrow();
                if (index < 0 || index >= _values.Length)
                    return DataResult<S>.Error(() => $"Index out of range: {index}");
                var match = _values[index];
                return match is not null
                    ? DataResult<S>.Success(match)
                    : DataResult<S>.Error(() => $"No value at index: {index}");
            }
            return DataResult<S>.Error(() => $"Expected string or number, got {input}");
        }

        public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, S value)
            => value is null
                ? DataResult<U>.Error(() => "Cannot encode null value")
                : DataResult<U>.Success(ops.CreateString(value.GetSerializedName()));

        public static S[] Values(S[] values) => values.ToArray();
    }

    //EnumCodec resolves enum-like values from names, maps to vanilla StringRepresentable.EnumCodec
    public sealed class EnumCodec<S> : StringRepresentableCodec<S> where S : class, StringRepresentable
    {
        private readonly Func<string, S?> _resolver;

        public EnumCodec(S[] values, Func<string, S?> nameResolver)
            : base(values, nameResolver, value => Array.IndexOf(values, value))
        {
            _resolver = nameResolver;
        }

        public S? ByName(string name) => _resolver(name);

        public S ByName(string name, S defaultValue) => _resolver(name) ?? defaultValue;

        public S ByName(string name, Func<S> defaultSupplier) => _resolver(name) ?? defaultSupplier();
    }

    static EnumCodec<S> FromEnum<S>(Func<S[]> values) where S : class, StringRepresentable
        => FromEnumWithMapping(values, name => name);

    static EnumCodec<S> FromEnumWithMapping<S>(Func<S[]> values, Func<string, string> nameMapper) where S : class, StringRepresentable
    {
        var array = values();
        Func<string, S?> lookup = name =>
        {
            var mapped = nameMapper(name);
            foreach (var value in array)
                if (value.GetSerializedName() == mapped) return value;
            return null;
        };
        return new EnumCodec<S>(array, lookup);
    }

    static Codec<S> FromValues<S>(Func<S[]> values) where S : class, StringRepresentable
    {
        var array = values();
        return new StringRepresentableCodec<S>(array, name =>
        {
            foreach (var value in array)
                if (value.GetSerializedName() == name) return value;
            return null;
        }, value => Array.IndexOf(array, value));
    }

    static Func<string, S?> CreateNameLookup<S>(S[] valueArray, Func<S, string>? converter = null) where S : class
    {
        converter ??= value => value switch
        {
            StringRepresentable representable => representable.GetSerializedName(),
            _ => value.ToString()!,
        };
        var map = valueArray.ToDictionary(converter, value => value);
        return name => map.TryGetValue(name, out var value) ? value : null;
    }
}

//caches encode results per codec/value/ops triple, maps to vanilla net.minecraft.util.EncoderCache
public sealed class EncoderCache
{
    private readonly Dictionary<object, object?> _cache = new();

    public EncoderCache(int maximumSize) => MaximumSize = maximumSize;

    public int MaximumSize { get; }

    public Codec<T> Wrap<T>(Codec<T> codec) => new CachedCodec<T>(this, codec);

    private sealed class CachedCodec<T>(EncoderCache owner, Codec<T> inner) : ScalarCodec<T>
    {
        private sealed record CacheKey(Codec<T> Codec, object? Value, object Ops);

        public override DataResult<T> Parse<U>(DynamicOps<U> ops, U input) => inner.Parse(ops, input);

        public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, T value)
        {
            var key = new CacheKey(inner, value, ops);
            lock (owner._cache)
            {
                if (owner._cache.TryGetValue(key, out var cached))
                    return (DataResult<U>)cached!;
            }
            var result = inner.EncodeStart(ops, value);
            lock (owner._cache)
            {
                if (owner._cache.Count >= Math.Max(1, owner.MaximumSize)) owner._cache.Clear();
                owner._cache[key] = result;
            }
            return result;
        }
    }
}

//empty dynamic ops retaining no data, maps to vanilla net.minecraft.util.NullOps
//NC has no Unit in the Util layer; null represents the null payload
public sealed class NullOps : DynamicOps<object?>
{
    public static readonly NullOps Instance = new();
    private static readonly object NullPayload = new();

    private NullOps() { }

    public object? Empty() => NullPayload;
    public object? EmptyList() => NullPayload;
    public object? EmptyMap() => NullPayload;
    public object? CreateByte(byte value) => NullPayload;
    public object? CreateShort(short value) => NullPayload;
    public object? CreateInt(int value) => NullPayload;
    public object? CreateLong(long value) => NullPayload;
    public object? CreateFloat(float value) => NullPayload;
    public object? CreateDouble(double value) => NullPayload;
    public object? CreateBoolean(bool value) => NullPayload;
    public object? CreateNumeric(double value) => NullPayload;
    public object? CreateString(string value) => NullPayload;
    public object? CreateList(IEnumerable<object?> stream) => NullPayload;
    public object? CreateMap(IEnumerable<Pair<object?, object?>> map) => NullPayload;

    public DataResult<double> GetNumberValue(object? input) => DataResult<double>.Success(0);
    public DataResult<string> GetStringValue(object? input) => DataResult<string>.Success(string.Empty);
    public DataResult<bool> GetBooleanValue(object? input) => DataResult<bool>.Success(false);
    public DataResult<object?> MergeToList(object? list, object? value) => DataResult<object?>.Success(NullPayload);
    public DataResult<object?> MergeToList(object? list, IReadOnlyList<object?> values) => DataResult<object?>.Success(NullPayload);
    public DataResult<object?> MergeToMap(object? map, object? key, object? value) => DataResult<object?>.Success(NullPayload);
    public DataResult<object?> MergeToMap(object? map, MapLike<object?> values) => DataResult<object?>.Success(NullPayload);
    public DataResult<object?> MergeToMap(object? map, IReadOnlyDictionary<object?, object?> values) => DataResult<object?>.Success(NullPayload);
    public DataResult<MapLike<object?>> GetMap(object? input) => DataResult<MapLike<object?>>.Success(EmptyMapLike.Instance);
    public DataResult<IEnumerable<Pair<object?, object?>>> GetMapValues(object? input)
        => DataResult<IEnumerable<Pair<object?, object?>>>.Success(Array.Empty<Pair<object?, object?>>());
    public DataResult<IEnumerable<object?>> GetStream(object? input)
        => DataResult<IEnumerable<object?>>.Success(Array.Empty<object?>());
    public object? Remove(object? input, string key) => NullPayload;
    public U ConvertTo<U>(DynamicOps<U> ops, object? input) => ops.Empty()!;
    public RecordBuilder<object?> MapBuilder() => new NullMapBuilder(this);

    private sealed class EmptyMapLike : MapLike<object?>
    {
        public static readonly EmptyMapLike Instance = new();
        public Optional<object?> Get(object? key) => Optional<object?>.Empty();
        public Optional<object?> Get(string key) => Optional<object?>.Empty();
        public IEnumerable<Pair<object?, object?>> Entries() => Array.Empty<Pair<object?, object?>>();
    }

    private sealed class NullMapBuilder(DynamicOps<object?> ops) : AbstractRecordBuilder<object?>(ops)
    {
        protected override object? InitBuilder() => NullPayload;
        protected override object? Append(string key, object? value, object? builder) => builder;
        protected override DataResult<object?> Build(IReadOnlyList<KeyValuePair<string, object?>> entries, object? builder, object? prefix)
            => DataResult<object?>.Success(prefix);
    }
}

//hash-encoding dynamic ops, maps to vanilla net.minecraft.util.HashOps
//NC uses SHA-256 over the same tagged bytes; vanilla uses CRC32C from Guava
public sealed class HashOps : DynamicOps<byte[]>
{
    private const byte TagEmpty = 1;
    private const byte TagMapStart = 2;
    private const byte TagMapEnd = 3;
    private const byte TagListStart = 4;
    private const byte TagListEnd = 5;
    private const byte TagByte = 6;
    private const byte TagShort = 7;
    private const byte TagInt = 8;
    private const byte TagLong = 9;
    private const byte TagFloat = 10;
    private const byte TagDouble = 11;
    private const byte TagString = 12;
    private const byte TagBoolean = 13;
    private const byte TagByteArrayStart = 14;
    private const byte TagByteArrayEnd = 15;
    private const byte TagIntArrayStart = 16;
    private const byte TagIntArrayEnd = 17;
    private const byte TagLongArrayStart = 18;
    private const byte TagLongArrayEnd = 19;

    public static readonly byte[] EmptyMapPayload = { TagMapStart, TagMapEnd };
    public static readonly byte[] EmptyListPayload = { TagListStart, TagListEnd };

    public static readonly HashOps Instance = new();

    public static readonly HashOps CRC32C_INSTANCE = Instance;

    private readonly byte[] _empty = HashBytes(new[] { TagEmpty });
    private readonly byte[] _emptyMap = HashBytes(EmptyMapPayload);
    private readonly byte[] _emptyList = HashBytes(EmptyListPayload);
    private readonly byte[] _trueHash = HashBytes(new[] { TagBoolean, (byte)1 });
    private readonly byte[] _falseHash = HashBytes(new[] { TagBoolean, (byte)0 });

    private HashOps() { }

    private static byte[] HashBytes(byte[] payload) => SHA256.HashData(payload);

    private static void WriteInt(List<byte> buffer, int value)
    {
        buffer.Add((byte)(value >> 24));
        buffer.Add((byte)(value >> 16));
        buffer.Add((byte)(value >> 8));
        buffer.Add((byte)value);
    }

    private static void WriteLong(List<byte> buffer, long value)
    {
        for (var i = 56; i >= 0; i -= 8) buffer.Add((byte)(value >> i));
    }

    private static byte[] HashPayload(params byte[][] chunks)
    {
        var len = chunks.Sum(c => c.Length);
        var bytes = new byte[len];
        var offset = 0;
        foreach (var chunk in chunks)
        {
            Buffer.BlockCopy(chunk, 0, bytes, offset, chunk.Length);
            offset += chunk.Length;
        }
        return HashBytes(bytes);
    }

    public byte[] Empty() => _empty;
    public byte[] EmptyList() => _emptyList;
    public byte[] EmptyMap() => _emptyMap;
    public byte[] CreateByte(byte value) => HashPayload(new[] { TagByte, value });
    public byte[] CreateShort(short value) { var b = new List<byte> { TagShort }; b.Add((byte)(value >> 8)); b.Add((byte)value); return HashBytes(b.ToArray()); }
    public byte[] CreateInt(int value) { var b = new List<byte> { TagInt }; WriteInt(b, value); return HashBytes(b.ToArray()); }
    public byte[] CreateLong(long value) { var b = new List<byte> { TagLong }; WriteLong(b, value); return HashBytes(b.ToArray()); }
    public byte[] CreateFloat(float value) => HashPayload(new[] { TagFloat }, BitConverter.GetBytes(value).Reverse().ToArray());
    public byte[] CreateDouble(double value) => HashPayload(new[] { TagDouble }, BitConverter.GetBytes(value).Reverse().ToArray());
    public byte[] CreateBoolean(bool value) => value ? _trueHash : _falseHash;
    public byte[] CreateNumeric(double value) => CreateDouble(value);
    public byte[] CreateString(string value)
    {
        var bytes = Encoding.BigEndianUnicode.GetBytes(value);
        var payload = new List<byte> { TagString };
        WriteInt(payload, value.Length);
        payload.AddRange(bytes);
        return HashBytes(payload.ToArray());
    }

    public byte[] CreateList(IEnumerable<byte[]> stream)
    {
        var payload = new List<byte> { TagListStart };
        foreach (var item in stream) payload.AddRange(item);
        payload.Add(TagListEnd);
        return HashBytes(payload.ToArray());
    }

    public byte[] CreateMap(IEnumerable<Pair<byte[], byte[]>> map)
    {
        var entries = map
            .Select(pair => (Key: pair.First, Value: pair.Second))
            .OrderBy(e => e.Key, ByteComparer.Instance)
            .ThenBy(e => e.Value, ByteComparer.Instance)
            .ToList();
        var payload = new List<byte> { TagMapStart };
        foreach (var entry in entries)
        {
            payload.AddRange(entry.Key);
            payload.AddRange(entry.Value);
        }
        payload.Add(TagMapEnd);
        return HashBytes(payload.ToArray());
    }

    public DataResult<double> GetNumberValue(byte[] input) => Unsupported<double>();
    public DataResult<string> GetStringValue(byte[] input) => Unsupported<string>();
    public DataResult<bool> GetBooleanValue(byte[] input) => Unsupported<bool>();
    public DataResult<byte[]> MergeToList(byte[] list, byte[] value)
        => IsEmpty(list) ? DataResult<byte[]>.Success(CreateList(new[] { value })) : Unsupported<byte[]>();
    public DataResult<byte[]> MergeToList(byte[] list, IReadOnlyList<byte[]> values)
        => IsEmpty(list) ? DataResult<byte[]>.Success(CreateList(values)) : Unsupported<byte[]>();
    public DataResult<byte[]> MergeToMap(byte[] map, byte[] key, byte[] value)
        => IsEmpty(map) ? DataResult<byte[]>.Success(CreateMap(new[] { new Pair<byte[], byte[]>(key, value) })) : Unsupported<byte[]>();
    public DataResult<byte[]> MergeToMap(byte[] map, MapLike<byte[]> values)
        => IsEmpty(map) ? DataResult<byte[]>.Success(CreateMap(values.Entries())) : Unsupported<byte[]>();
    public DataResult<byte[]> MergeToMap(byte[] map, IReadOnlyDictionary<byte[], byte[]> values)
        => IsEmpty(map) ? DataResult<byte[]>.Success(CreateMap(values.Select(kv => new Pair<byte[], byte[]>(kv.Key, kv.Value)))) : Unsupported<byte[]>();
    public DataResult<MapLike<byte[]>> GetMap(byte[] input) => Unsupported<MapLike<byte[]>>();
    public DataResult<IEnumerable<Pair<byte[], byte[]>>> GetMapValues(byte[] input) => Unsupported<IEnumerable<Pair<byte[], byte[]>>>();
    public DataResult<IEnumerable<byte[]>> GetStream(byte[] input) => Unsupported<IEnumerable<byte[]>>();
    public byte[] Remove(byte[] input, string key) => input;
    public U ConvertTo<U>(DynamicOps<U> ops, byte[] input) => throw new NotSupportedException("Can't convert from HashOps");
    public RecordBuilder<byte[]> MapBuilder() => new HashMapBuilder(this);

    private bool IsEmpty(byte[] value) => ByteComparer.Instance.Equals(value, _empty);

    private static DataResult<T> Unsupported<T>() => DataResult<T>.Error(() => "Unsupported operation");

    private sealed class ByteComparer : IComparer<byte[]>, IEqualityComparer<byte[]>
    {
        public static readonly ByteComparer Instance = new();
        public int Compare(byte[]? x, byte[]? y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x is null) return -1;
            if (y is null) return 1;
            var length = Math.Min(x.Length, y.Length);
            for (var i = 0; i < length; i++)
            {
                var diff = x[i].CompareTo(y[i]);
                if (diff != 0) return diff;
            }
            return x.Length.CompareTo(y.Length);
        }
        public bool Equals(byte[]? x, byte[]? y) => Compare(x, y) == 0;
        public int GetHashCode(byte[] obj)
        {
            var hash = 17;
            foreach (var b in obj) hash = hash * 31 + b;
            return hash;
        }
    }

    private sealed class HashMapBuilder : AbstractRecordBuilder<byte[]>
    {
        private readonly List<KeyValuePair<string, byte[]>> _entries = new();
        private readonly HashOps _owner;

        public HashMapBuilder(HashOps owner) : base(owner) => _owner = owner;

        protected override byte[] InitBuilder() => _owner.EmptyMap();
        protected override byte[] Append(string key, byte[] value, byte[] builder) => builder;
        protected override DataResult<byte[]> Build(IReadOnlyList<KeyValuePair<string, byte[]>> entries, byte[] builder, byte[] prefix)
            => DataResult<byte[]>.Success(_owner.EmptyMap());
    }
}

//builds list values through DynamicOps, maps to vanilla net.minecraft.util.AbstractListBuilder
public abstract class AbstractListBuilder<T, B>
{
    private readonly DynamicOps<T> _ops;
    protected DataResult<B> Builder;

    protected AbstractListBuilder(DynamicOps<T> ops)
    {
        _ops = ops;
        Builder = DataResult<B>.Success(InitBuilder());
    }

    protected abstract B InitBuilder();
    protected abstract B Append(B builder, T value);
    protected abstract DataResult<T> Build(B builder, T prefix);

    public DynamicOps<T> Ops => _ops;

    public AbstractListBuilder<T, B> Add(T value)
    {
        var current = Builder;
        Builder = current.Result().IsPresent
            ? DataResult<B>.Success(Append(current.GetOrThrow(), value))
            : DataResult<B>.Error(() => current.ErrorMessage ?? "list builder failed");
        return this;
    }

    public AbstractListBuilder<T, B> Add(DataResult<T> value)
    {
        if (value.Result().IsPresent && Builder.Result().IsPresent)
            Builder = DataResult<B>.Success(Append(Builder.GetOrThrow(), value.GetOrThrow()));
        else if (!value.Result().IsPresent)
            Builder = DataResult<B>.Error(() => value.ErrorMessage ?? "list element failed");
        return this;
    }

    public AbstractListBuilder<T, B> WithErrorsFrom(DataResult<object> result)
    {
        if (!result.Result().IsPresent && Builder.Result().IsPresent)
            Builder = DataResult<B>.Error(() => result.ErrorMessage ?? "list error");
        return this;
    }

    public AbstractListBuilder<T, B> MapError(Func<string, string> onError)
    {
        var error = Builder.ErrorMessage;
        if (!Builder.Result().IsPresent && error is not null)
            Builder = DataResult<B>.Error(() => onError(error));
        return this;
    }

    public DataResult<T> Build(T prefix)
    {
        var result = Builder.Result().IsPresent
            ? Build(Builder.GetOrThrow(), prefix)
            : DataResult<T>.Error(() => Builder.ErrorMessage ?? "list builder failed");
        Builder = DataResult<B>.Success(InitBuilder());
        return result;
    }
}

//wraps a map codec for type-keyed dispatch, maps to vanilla net.minecraft.util.KeyDispatchDataCodec
public sealed record KeyDispatchDataCodec<A>(MapCodec<A> Codec)
{
    public static KeyDispatchDataCodec<A> Of(MapCodec<A> codec) => new(codec);
}
