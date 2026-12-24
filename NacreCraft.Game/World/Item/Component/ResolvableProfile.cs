using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using NacreCraft.Codec;
using NacreCraft.Network;
using NacreCraft.Network.Protocol.Login;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items.Component;

//ResolvableProfile a profile reference that can be resolved to a game profile, maps to vanilla net.minecraft.world.item.component.ResolvableProfile
//NC has no skin/remote profile resolution, so the record just carries the name and uuid
public sealed record ResolvableProfile(string Name, Guid Id)
{
    public static readonly Codec<ResolvableProfile> Codec = new ResolvableProfileCodec();

    public static readonly Codec<ResolvableProfile> CODEC = Codec;

    public static readonly StreamCodec<RegistryFriendlyByteBuf, ResolvableProfile> StreamCodec =
        new ResolvableProfileStreamCodec();

    public static readonly StreamCodec<RegistryFriendlyByteBuf, ResolvableProfile> STREAM_CODEC = StreamCodec;

    public static readonly ResolvableProfile Empty = new(string.Empty, Guid.Empty);

    public static readonly ResolvableProfile DefaultProfile = Empty;

    public static ResolvableProfile Of(GameProfile profile) => new(profile.Name, profile.Id);

    //FromName builds an unresolved profile with the offline-mode uuid, maps to vanilla createUnresolved
    public static ResolvableProfile FromName(string name) => new(name, OfflineUuid(name));

    public GameProfile ToGameProfile() => new(Id, Name);

    private static Guid OfflineUuid(string name)
    {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes("OfflinePlayer:" + name));
        hash[6] = (byte)((hash[6] & 0x0F) | 0x30);
        hash[8] = (byte)((hash[8] & 0x3F) | 0x80);
        return new Guid(hash, bigEndian: true);
    }

    internal static int[] UuidToInts(Guid uuid)
    {
        Span<byte> bytes = stackalloc byte[16];
        uuid.TryWriteBytes(bytes, bigEndian: true, out _);
        var result = new int[4];
        for (var i = 0; i < 4; i++) result[i] = BinaryPrimitives.ReadInt32BigEndian(bytes.Slice(i * 4, 4));
        return result;
    }

    internal static Guid? IntsToUuid(IReadOnlyList<int> ints)
    {
        if (ints.Count != 4) return null;
        Span<byte> bytes = stackalloc byte[16];
        for (var i = 0; i < 4; i++) BinaryPrimitives.WriteInt32BigEndian(bytes.Slice(i * 4, 4), ints[i]);
        return new Guid(bytes, bigEndian: true);
    }
}

//ResolvableProfileCodec accepts the bare player name form or the full profile object carrying name and uuid
internal sealed class ResolvableProfileCodec : ScalarCodec<ResolvableProfile>
{
    public override DataResult<ResolvableProfile> Parse<U>(DynamicOps<U> ops, U input)
    {
        var text = ops.GetStringValue(input);
        if (text.Result().IsPresent)
            return DataResult<ResolvableProfile>.Success(ResolvableProfile.FromName(text.GetOrThrow()));
        return ops.GetMap(input).FlatMap(map =>
        {
            string? name = null;
            var nameTag = map.Get("name");
            if (nameTag.IsPresent)
            {
                var nameResult = ops.GetStringValue(nameTag.Get());
                if (!nameResult.Result().IsPresent)
                    return DataResult<ResolvableProfile>.Error(() => "Profile name must be a string");
                name = nameResult.GetOrThrow();
            }
            Guid? id = null;
            var idTag = map.Get("id");
            if (idTag.IsPresent)
            {
                id = ReadUuid(ops, idTag.Get());
                if (id is null) return DataResult<ResolvableProfile>.Error(() => "Profile id is not a valid UUID");
            }
            if (string.IsNullOrEmpty(name) && id is null)
                return DataResult<ResolvableProfile>.Error(() => "Profile requires a name or an id");
            return id is { } actual
                ? DataResult<ResolvableProfile>.Success(new ResolvableProfile(name ?? string.Empty, actual))
                : DataResult<ResolvableProfile>.Success(ResolvableProfile.FromName(name!));
        });
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, ResolvableProfile value)
    {
        var builder = ops.MapBuilder();
        builder.Add("name", ops.CreateString(value.Name));
        builder.Add("id", ops.CreateIntList(ResolvableProfile.UuidToInts(value.Id)));
        return builder.Build(ops.Empty());
    }

    private static Guid? ReadUuid<U>(DynamicOps<U> ops, U input)
    {
        var text = ops.GetStringValue(input);
        if (text.Result().IsPresent && Guid.TryParse(text.GetOrThrow(), out var parsed)) return parsed;
        var stream = ops.GetStream(input);
        if (!stream.Result().IsPresent) return null;
        var ints = new List<int>();
        foreach (var element in stream.GetOrThrow())
        {
            var number = ops.GetNumberValue(element);
            if (!number.Result().IsPresent) return null;
            ints.Add((int)number.GetOrThrow());
        }
        return ResolvableProfile.IntsToUuid(ints);
    }
}

//ResolvableProfileStreamCodec network codec, writes the name and UUID
internal sealed class ResolvableProfileStreamCodec : StreamCodec<RegistryFriendlyByteBuf, ResolvableProfile>
{
    public ResolvableProfile Decode(RegistryFriendlyByteBuf buf)
    {
        var name = buf.ReadString(64);
        var id = buf.ReadUuid();
        return new ResolvableProfile(name, id);
    }

    public void Encode(RegistryFriendlyByteBuf buf, ResolvableProfile value)
    {
        buf.WriteString(value.Name, 64);
        buf.WriteUuid(value.Id);
    }
}
