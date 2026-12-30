namespace NacreCraft.Network.Chat;

using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using NacreCraft.Codec;
using NacreCraft.Nbt;
using NacreCraft.Network.Chat.Contents;
using NacreCraft.Network;

//Component serialization, maps to vanilla net.minecraft.network.chat.ComponentSerialization
//Uses one recursive codec for JSON, NBT and the network NBT stream; strings collapse plain un-styled components
public static class ComponentSerialization
{
    private static readonly ComponentCodec CodecInstance = new();

    //Codec component persistence codec, maps to vanilla ComponentSerialization.CODEC
    public static Codec<Component> Codec => CodecInstance;

    //JsonCodec component codec used by data-driven JSON loading; the dynamic ops decide the concrete format
    public static Codec<Component> JsonCodec => CodecInstance;

    //FriendlyByteBuf StreamCodec, encodes the component as a rootless NBT tag, maps to vanilla STREAM_CODEC
    public static StreamCodec<FriendlyByteBuf, Component> StreamCodec { get; } = new ComponentStreamCodec();

    //JSON-serializes a Component into a string
    public static string ToJson(Component component)
    {
        var encoded = CodecInstance.EncodeStart(JsonOps.Instance, component);
        if (!encoded.TryGet(out var node) || node is null)
            throw new InvalidOperationException(encoded.ErrorMessage ?? "Failed to encode component");
        return node.ToJsonString();
    }

    //JSON-deserializes a string into a Component
    public static Component FromJson(string json)
    {
        var parsed = JsonOps.Parse(json);
        if (!parsed.TryGet(out var node))
            throw new InvalidOperationException(parsed.ErrorMessage ?? "Failed to parse component JSON");
        var result = CodecInstance.Parse(JsonOps.Instance, node);
        return result.GetOrThrow();
    }

    //Restores a Component from an NBT tag, maps to ComponentSerialization.CODEC with NbtOps
    public static Component FromTag(Tag tag) => CodecInstance.Parse(NbtOps.Instance, tag).GetOrThrow();

    //FriendlyByteBuf StreamCodec implementation
    private sealed class ComponentStreamCodec : StreamCodec<FriendlyByteBuf, Component>
    {
        public Component Decode(FriendlyByteBuf buf)
        {
            var tag = buf.ReadNbt();
            return CodecInstance.Parse(NbtOps.Instance, tag).GetOrThrow();
        }

        public void Encode(FriendlyByteBuf buf, Component value)
        {
            var tag = CodecInstance.EncodeStart(NbtOps.Instance, value).GetOrThrow();
            buf.WriteNbt(tag);
        }
    }

    //ComponentCodec recursive component codec, supports string collapse, arrays and full component objects
    private sealed class ComponentCodec : ScalarCodec<Component>
    {
        private static (string TypeId, MapCodec<ComponentContents> Codec)[]? _contentCodecs;

        private static (string TypeId, MapCodec<ComponentContents> Codec)[] ContentCodecs => _contentCodecs ??=
            new (string TypeId, MapCodec<ComponentContents> Codec)[]
            {
                ("text", PlainTextContents.CONTENT_CODEC),
                ("translatable", TranslatableContents.CONTENT_CODEC),
                ("keybind", KeybindContents.CONTENT_CODEC),
                ("score", ScoreContents.CONTENT_CODEC),
                ("selector", SelectorContents.CONTENT_CODEC),
                ("nbt", NbtContents.CONTENT_CODEC),
                ("object", ObjectContents.CONTENT_CODEC),
            };

        public override DataResult<Component> Parse<U>(DynamicOps<U> ops, U input)
        {
            try
            {
                var text = ops.GetStringValue(input);
                if (text.TryGet(out var literal))
                    return DataResult<Component>.Success(Component.Literal(literal));

                var stream = ops.GetStream(input);
                if (stream.TryGet(out var items))
                {
                    var children = new List<Component>();
                    foreach (var item in items)
                    {
                        var child = Parse(ops, item);
                        if (!child.TryGet(out var listComponent))
                            return DataResult<Component>.Error(() => child.ErrorMessage ?? "Failed to decode component list entry");
                        children.Add(listComponent);
                    }
                    if (children.Count == 0)
                        return DataResult<Component>.Error(() => "Component list must not be empty");
                    var first = children[0].Copy();
                    for (var i = 1; i < children.Count; i++) first.Append(children[i]);
                    return DataResult<Component>.Success(first);
                }

                var mapResult = ops.GetMap(input);
                if (!mapResult.TryGet(out var map))
                    return DataResult<Component>.Error(() => mapResult.ErrorMessage ?? "Component must be a string, list or object");

                var contents = ReadContents(ops, map);
                if (!contents.TryGet(out var content))
                    return DataResult<Component>.Error(() => contents.ErrorMessage ?? "No matching component codec found");
                var styleResult = StyleSerialization.MAP_CODEC.Decode(ops, map);
                if (!styleResult.TryGet(out var style))
                    return DataResult<Component>.Error(() => styleResult.ErrorMessage ?? "Invalid component style");

                var component = MutableComponent.Create(content).SetStyle(style);
                var extra = map.Get("extra");
                if (extra.IsPresent)
                {
                    var extraStream = ops.GetStream(extra.Get());
                    if (extraStream.TryGet(out var extras))
                    {
                        foreach (var item in extras)
                        {
                            var child = Parse(ops, item);
                            if (!child.TryGet(out var sibling))
                                return DataResult<Component>.Error(() => child.ErrorMessage ?? "Failed to decode extra component");
                            component.Append(sibling);
                        }
                    }
                    else
                    {
                        var child = Parse(ops, extra.Get());
                        if (!child.TryGet(out var sibling))
                            return DataResult<Component>.Error(() => child.ErrorMessage ?? "Failed to decode extra component");
                        component.Append(sibling);
                    }
                }
                return DataResult<Component>.Success(component);
            }
            catch (Exception e)
            {
                return DataResult<Component>.Error(() => e.Message);
            }
        }

        private static DataResult<ComponentContents> ReadContents<U>(DynamicOps<U> ops, MapLike<U> map)
        {
            var typeTag = map.Get("type");
            if (typeTag.IsPresent)
            {
                var typeText = ops.GetStringValue(typeTag.Get());
                if (!typeText.TryGet(out var typeName))
                    return DataResult<ComponentContents>.Error(() => "Component type must be a string");
                foreach (var (id, codec) in ContentCodecs)
                    if (id == typeName)
                        return codec.Decode(ops, map);
                return DataResult<ComponentContents>.Error(() => $"Unknown component type {typeName}");
            }

            foreach (var (_, codec) in ContentCodecs)
            {
                var result = codec.Decode(ops, map);
                if (result.TryGet(out var content)) return DataResult<ComponentContents>.Success(content);
            }
            return DataResult<ComponentContents>.Error(() => "No matching component codec found");
        }

        public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, Component value)
        {
            try
            {
                if (value.TryCollapseToString() is { } text)
                    return DataResult<U>.Success(ops.CreateString(text));

                var builder = ops.MapBuilder();
                value.Contents.Codec().EncodeTo(ops, value.Contents, builder);
                if (value.Siblings.Count > 0)
                {
                    var encodedSiblings = new List<U>();
                    foreach (var sibling in value.Siblings)
                    {
                        var encoded = EncodeStart(ops, sibling);
                        if (!encoded.TryGet(out var child))
                            return DataResult<U>.Error(() => encoded.ErrorMessage ?? "Failed to encode sibling");
                        encodedSiblings.Add(child);
                    }
                    builder.Add("extra", ops.CreateList(encodedSiblings));
                }
                StyleSerialization.MAP_CODEC.EncodeTo(ops, value.Style, builder);
                return builder.Build(ops.Empty());
            }
            catch (Exception e)
            {
                return DataResult<U>.Error(() => e.Message);
            }
        }
    }
}
