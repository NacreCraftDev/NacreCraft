using NacreCraft.Registry;

namespace NacreCraft.Network.Protocol.Common;

//TagNetworkSerialization serializes registry tag bindings for network synchronization, maps to vanilla net.minecraft.tags.TagNetworkSerialization
public static class TagNetworkSerialization
{
    public static NetworkPayload SerializeToNetwork<T>(Registry<T> registry) where T : class
    {
        var result = new Dictionary<Identifier, int[]>();
        foreach (var tag in registry.GetTags())
        {
            var ids = new List<int>();
            foreach (var holder in tag)
            {
                var value = holder.Value;
                ids.Add(registry.GetId(value));
            }
            result[tag.Key.Location] = ids.ToArray();
        }
        return new NetworkPayload(result);
    }

    public static Dictionary<TagKey<T>, List<Holder<T>>> DeserializeTagsFromNetwork<T>(Registry<T> registry,
        NetworkPayload payload) where T : class
    {
        var result = new Dictionary<TagKey<T>, List<Holder<T>>>();
        foreach (var (tagName, ids) in payload.Tags)
        {
            var key = TagKey<T>.Create(registry.Key, tagName);
            var values = new List<Holder<T>>();
            foreach (var id in ids)
            {
                if (registry.Get(id) is { } holder) values.Add(holder);
            }
            result[key] = values;
        }
        return result;
    }

    public sealed class NetworkPayload
    {
        public static readonly NetworkPayload Empty = new(new Dictionary<Identifier, int[]>());

        public NetworkPayload(Dictionary<Identifier, int[]> tags) => Tags = tags;

        public Dictionary<Identifier, int[]> Tags { get; }

        public bool IsEmpty => Tags.Count == 0;

        public int Size => Tags.Count;

        public void Write(FriendlyByteBuf buf)
        {
            buf.WriteVarInt(Tags.Count);
            foreach (var (tag, ids) in Tags)
            {
                buf.WriteIdentifier(tag);
                buf.WriteVarInt(ids.Length);
                foreach (var id in ids) buf.WriteVarInt(id);
            }
        }

        public static NetworkPayload Read(FriendlyByteBuf buf)
        {
            var count = buf.ReadVarInt();
            var tags = new Dictionary<Identifier, int[]>(count);
            for (var i = 0; i < count; i++)
            {
                var id = buf.ReadIdentifier();
                var length = buf.ReadVarInt();
                var ids = new int[length];
                for (var j = 0; j < length; j++) ids[j] = buf.ReadVarInt();
                tags[id] = ids;
            }
            return new NetworkPayload(tags);
        }

        public Dictionary<TagKey<T>, List<Holder<T>>> Resolve<T>(Registry<T> registry) where T : class
            => DeserializeTagsFromNetwork(registry, this);
    }
}
