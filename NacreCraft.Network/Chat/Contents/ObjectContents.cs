using System.Buffers.Binary;
using NacreCraft.Codec;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;

namespace NacreCraft.Network.Chat.Contents;

//ObjectInfo describes an inline object glyph rendered by the client, maps to vanilla net.minecraft.network.chat.contents.objects.ObjectInfo
public interface ObjectInfo
{
    //TypeName discriminator name used by the legacy matcher, maps to the vanilla id mapper keys
    string TypeName { get; }

    FontDescription FontDescription { get; }

    string DefaultFallback { get; }
}

//AtlasSpriteObject an atlas sprite object glyph, maps to vanilla net.minecraft.network.chat.contents.objects.AtlasSprite
public sealed record AtlasSpriteObject(Identifier Atlas, Identifier Sprite) : ObjectInfo
{
    public static readonly Identifier DefaultAtlas = Identifier.WithDefaultNamespace("blocks");

    public string TypeName => "atlas";

    public FontDescription FontDescription => new FontDescription.AtlasSprite(Atlas, Sprite);

    public string DefaultFallback => FormatFallback();

    private string FormatFallback()
    {
        var sprite = ShortName(Sprite);
        return Atlas.Equals(DefaultAtlas) ? $"[{sprite}]" : $"[{sprite}@{ShortName(Atlas)}]";
    }

    private static string ShortName(Identifier id) => id.Namespace == "minecraft" ? id.Path : id.ToString();
}

//PlayerSpriteObject a player head object glyph, maps to vanilla net.minecraft.network.chat.contents.objects.PlayerSprite
//The profile is carried as name and uuid because the Game profile component lives in the Game layer
public sealed record PlayerSpriteObject(string Name, Guid Id, bool Hat) : ObjectInfo
{
    public string TypeName => "player";

    public FontDescription FontDescription => new FontDescription.PlayerSprite(Id, Name, Hat);

    public string DefaultFallback => string.IsNullOrEmpty(Name) ? "[unknown player head]" : $"[{Name} head]";
}

//ObjectInfos codecs for object glyphs, maps to vanilla ObjectInfos
public static class ObjectInfos
{
    //CODEC legacy matcher accepting compressed object maps or an explicit object discriminator
    public static readonly MapCodec<ObjectInfo> CODEC = new ObjectInfoMapCodec();

    private static readonly MapCodec<AtlasSpriteObject> AtlasCodec =
        RecordCodecBuilder.Of2<AtlasSpriteObject, Identifier, Identifier>(
            IdentifierCodec.Instance.OptionalFieldOf("atlas", AtlasSpriteObject.DefaultAtlas)
                .ForGetter((AtlasSpriteObject value) => value.Atlas),
            IdentifierCodec.Instance.FieldOf("sprite")
                .ForGetter((AtlasSpriteObject value) => value.Sprite),
            (atlas, sprite) => new AtlasSpriteObject(atlas, sprite));

    private static readonly MapCodec<PlayerSpriteObject> PlayerCodec =
        RecordCodecBuilder.Of2<PlayerSpriteObject, PlayerProfileValue, bool>(
            new PlayerProfileCodec().FieldOf("player")
                .ForGetter((PlayerSpriteObject value) => new PlayerProfileValue(value.Name, value.Id)),
            Codecs.Bool.OptionalFieldOf("hat", true)
                .ForGetter((PlayerSpriteObject value) => value.Hat),
            (profile, hat) => new PlayerSpriteObject(profile.Name, profile.Id, hat));

    private sealed class ObjectInfoMapCodec : AbstractMapCodec<ObjectInfo>
    {
        private const string TypeField = "object";

        public override DataResult<ObjectInfo> Decode<U>(DynamicOps<U> ops, MapLike<U> input)
        {
            if (input.Get(TypeField).IsPresent)
            {
                var typeResult = ops.GetStringValue(input.Get(TypeField).Get());
                if (!typeResult.Result().IsPresent)
                    return DataResult<ObjectInfo>.Error(() => "Object type must be a string");
                return DecodeTyped(ops, input, typeResult.GetOrThrow());
            }
            if (input.Get("sprite").IsPresent) return AtlasCodec.Decode(ops, input).Map<ObjectInfo>(value => value);
            if (input.Get("player").IsPresent) return PlayerCodec.Decode(ops, input).Map<ObjectInfo>(value => value);
            return DataResult<ObjectInfo>.Error(() => "No matching object info codec found");
        }

        private static DataResult<ObjectInfo> DecodeTyped<U>(DynamicOps<U> ops, MapLike<U> input, string type)
            => type switch
            {
                "atlas" => AtlasCodec.Decode(ops, input).Map<ObjectInfo>(value => value),
                "player" => PlayerCodec.Decode(ops, input).Map<ObjectInfo>(value => value),
                _ => DataResult<ObjectInfo>.Error(() => $"Unknown object type {type}"),
            };

        public override RecordBuilder<U> EncodeTo<U>(DynamicOps<U> ops, ObjectInfo value, RecordBuilder<U> builder)
        {
            switch (value)
            {
                case AtlasSpriteObject atlas:
                    AtlasCodec.EncodeTo(ops, atlas, builder);
                    break;
                case PlayerSpriteObject player:
                    PlayerCodec.EncodeTo(ops, player, builder);
                    break;
                default:
                    throw new InvalidOperationException($"Unsupported object info type {value.GetType().Name}");
            }
            return builder;
        }
    }
}

//PlayerProfileValue profile data carried by the player sprite object codec
internal sealed record PlayerProfileValue(string Name, Guid Id);

//PlayerProfileCodec accepts the bare name form or the profile object with name and uuid, mirroring ResolvableProfile.CODEC
internal sealed class PlayerProfileCodec : ScalarCodec<PlayerProfileValue>
{
    public override DataResult<PlayerProfileValue> Parse<U>(DynamicOps<U> ops, U input)
    {
        var text = ops.GetStringValue(input);
        if (text.Result().IsPresent)
            return DataResult<PlayerProfileValue>.Success(new PlayerProfileValue(text.GetOrThrow(), UuidUtil.OfflineUuid(text.GetOrThrow())));
        return ops.GetMap(input).FlatMap(map =>
        {
            string? name = null;
            if (map.Get("name").IsPresent)
            {
                var nameResult = ops.GetStringValue(map.Get("name").Get());
                if (!nameResult.Result().IsPresent)
                    return DataResult<PlayerProfileValue>.Error(() => "Profile name must be a string");
                name = nameResult.GetOrThrow();
            }
            Guid? id = null;
            if (map.Get("id").IsPresent)
            {
                var idResult = ops.GetStringValue(map.Get("id").Get());
                if (idResult.Result().IsPresent && Guid.TryParse(idResult.GetOrThrow(), out var parsedString))
                    id = parsedString;
                else
                {
                    var stream = ops.GetStream(map.Get("id").Get());
                    if (stream.Result().IsPresent)
                    {
                        var ints = new List<int>();
                        foreach (var element in stream.GetOrThrow())
                        {
                            var number = ops.GetNumberValue(element);
                            if (!number.Result().IsPresent) return DataResult<PlayerProfileValue>.Error(() => "Profile id must be four integers");
                            ints.Add((int)number.GetOrThrow());
                        }
                        id = UuidUtil.FromInts(ints);
                    }
                }
                if (id is null) return DataResult<PlayerProfileValue>.Error(() => "Profile id is not a valid UUID");
            }
            if (string.IsNullOrEmpty(name) && id is null)
                return DataResult<PlayerProfileValue>.Error(() => "Profile requires a name or an id");
            var actualName = name ?? string.Empty;
            return DataResult<PlayerProfileValue>.Success(new PlayerProfileValue(actualName, id ?? UuidUtil.OfflineUuid(actualName)));
        });
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, PlayerProfileValue value)
    {
        var builder = ops.MapBuilder();
        builder.Add("name", ops.CreateString(value.Name));
        builder.Add("id", ops.CreateIntList(UuidUtil.ToInts(value.Id)));
        return builder.Build(ops.Empty());
    }
}

//UuidUtil UUID conversions shared by chat tooltip/profile codecs, maps to vanilla UUIDUtil
internal static class UuidUtil
{
    public static int[] ToInts(Guid uuid)
    {
        Span<byte> bytes = stackalloc byte[16];
        uuid.TryWriteBytes(bytes, bigEndian: true, out _);
        var result = new int[4];
        for (var i = 0; i < 4; i++)
            result[i] = BinaryPrimitives.ReadInt32BigEndian(bytes.Slice(i * 4, 4));
        return result;
    }

    public static Guid? FromInts(IReadOnlyList<int> ints)
    {
        if (ints.Count != 4) return null;
        Span<byte> bytes = stackalloc byte[16];
        for (var i = 0; i < 4; i++)
            BinaryPrimitives.WriteInt32BigEndian(bytes.Slice(i * 4, 4), ints[i]);
        return new Guid(bytes, bigEndian: true);
    }

    public static Guid OfflineUuid(string name)
    {
        var hash = System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes("OfflinePlayer:" + name));
        hash[6] = (byte)((hash[6] & 0x0F) | 0x30);
        hash[8] = (byte)((hash[8] & 0x3F) | 0x80);
        return new Guid(hash, bigEndian: true);
    }
}

//ObjectContents object content carrying an inline glyph and optional fallback, maps to vanilla ObjectContents
public sealed class ObjectContents : ComponentContents
{
    public const string Placeholder = "\uFFFC";

    public static readonly MapCodec<ObjectContents> MAP_CODEC =
        RecordCodecBuilder.Of2<ObjectContents, ObjectInfo, Optional<Component>>(
            ObjectInfos.CODEC.ForGetter((ObjectContents value) => value.Contents),
            ComponentSerialization.Codec.OptionalFieldOf("fallback")
                .ForGetter((ObjectContents value) => Optional<Component>.OfNullable(value.Fallback)),
            (contents, fallback) => new ObjectContents(contents, fallback.IsPresent ? fallback.Get() : null));

    public static readonly MapCodec<ComponentContents> CONTENT_CODEC =
        MAP_CODEC.Xmap<ObjectContents, ComponentContents>(value => value, value => (ObjectContents)value);

    public ObjectInfo Contents { get; }
    public Component? Fallback { get; }

    public ObjectContents(ObjectInfo contents, Component? fallback = null)
    {
        Contents = contents;
        Fallback = fallback;
    }

    public MapCodec<ComponentContents> Codec() => CONTENT_CODEC;

    public Optional<T> Visit<T>(FormattedText.ContentConsumer<T> output)
        => Fallback is not null ? Fallback.Visit(output) : output(Contents.DefaultFallback);

    public Optional<T> Visit<T>(FormattedText.StyledContentConsumer<T> output, Style currentStyle)
        => output(currentStyle.WithFont(Contents.FontDescription), Placeholder);

    public override bool Equals(object? obj)
        => obj is ObjectContents that && Equals(Contents, that.Contents) && Equals(Fallback, that.Fallback);

    public override int GetHashCode() => HashCode.Combine(Contents, Fallback);

    public override string ToString() => $"object{{{Contents}}}";
}
