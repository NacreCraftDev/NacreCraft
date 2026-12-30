using NacreCraft.Codec;

namespace NacreCraft.Network.Chat;

//ChatTypeDecoration chat type decoration, maps to vanilla net.minecraft.network.chat.ChatTypeDecoration
//A translationKey + parameters + style triple, used by Bound.decorate to build the translatable component
//Parameter enum aligns with vanilla SENDER/TARGET/CONTENT, coded by VarInt id
public sealed class ChatTypeDecoration
{
    public string TranslationKey { get; }
    public List<Parameter> Parameters { get; }
    public Style Style { get; }

    //CODEC data pack codec, maps to vanilla ChatTypeDecoration.CODEC
    public static readonly Codec<ChatTypeDecoration> CODEC =
        RecordCodecBuilder.Of3<ChatTypeDecoration, string, IReadOnlyList<Parameter>, Style>(
            Codecs.String.FieldOf("translation_key").ForGetter((ChatTypeDecoration value) => value.TranslationKey),
            new ChatTypeParameterCodec().ListOf().FieldOf("parameters")
                .ForGetter((ChatTypeDecoration value) => value.Parameters),
            StyleSerialization.CODEC.OptionalFieldOf("style", Style.Empty)
                .ForGetter((ChatTypeDecoration value) => value.Style),
            (key, parameters, style) => new ChatTypeDecoration(key, parameters.ToList(), style));

    //StreamCodec network codec, maps to vanilla ChatTypeDecoration.STREAM_CODEC
    public static StreamCodec<FriendlyByteBuf, ChatTypeDecoration> StreamCodec { get; }
        = new ChatTypeDecorationCodec();

    public ChatTypeDecoration(string translationKey, List<Parameter> parameters, Style style)
    {
        TranslationKey = translationKey;
        Parameters = parameters;
        Style = style;
    }

    //WithSender only SENDER+CONTENT parameters, aligns with vanilla withSender
    public static ChatTypeDecoration WithSender(string translationKey)
        => new(translationKey, new List<Parameter> { Parameter.SENDER, Parameter.CONTENT }, Style.Empty);

    //IncomingDirectMessage gray italic TARGET+CONTENT, aligns with vanilla incomingDirectMessage
    public static ChatTypeDecoration IncomingDirectMessage(string translationKey)
        => new(translationKey,
            new List<Parameter> { Parameter.SENDER, Parameter.CONTENT },
            Style.Empty.WithColor(0x808080).WithItalic(true));

    //OutgoingDirectMessage gray italic TARGET+CONTENT, aligns with vanilla outgoingDirectMessage
    public static ChatTypeDecoration OutgoingDirectMessage(string translationKey)
        => new(translationKey,
            new List<Parameter> { Parameter.TARGET, Parameter.CONTENT },
            Style.Empty.WithColor(0x808080).WithItalic(true));

    //TeamMessage TARGET+SENDER+CONTENT, aligns with vanilla teamMessage
    public static ChatTypeDecoration TeamMessage(string translationKey)
        => new(translationKey,
            new List<Parameter> { Parameter.TARGET, Parameter.SENDER, Parameter.CONTENT },
            Style.Empty);

    //Parameter decoration parameter enum, aligns with vanilla ChatTypeDecoration.Parameter
    public enum Parameter
    {
        SENDER = 0,
        TARGET = 1,
        CONTENT = 2,
    }
}

//ParameterExtensions extension methods for Parameter, which must live in a top-level static class
public static class ParameterExtensions
{
    //ById looks up Parameter by id and falls back to SENDER when out of range, aligns with vanilla ByIdMap.OutOfBoundsStrategy.ZERO
    public static ChatTypeDecoration.Parameter ById(int id)
        => id >= 0 && id <= 2 ? (ChatTypeDecoration.Parameter)id : ChatTypeDecoration.Parameter.SENDER;

    //GetName returns the lowercase name, aligns to getSerializedName
    public static string GetName(this ChatTypeDecoration.Parameter parameter) => parameter switch
    {
        ChatTypeDecoration.Parameter.SENDER => "sender",
        ChatTypeDecoration.Parameter.TARGET => "target",
        ChatTypeDecoration.Parameter.CONTENT => "content",
        _ => throw new ArgumentOutOfRangeException(nameof(parameter))
    };
}

//ChatTypeParameterCodec parameter enum codec by serialized name, maps to vanilla Parameter.CODEC
internal sealed class ChatTypeParameterCodec : ScalarCodec<ChatTypeDecoration.Parameter>
{
    public override DataResult<ChatTypeDecoration.Parameter> Parse<U>(DynamicOps<U> ops, U input)
        => ops.GetStringValue(input).FlatMap(name => name switch
        {
            "sender" => DataResult<ChatTypeDecoration.Parameter>.Success(ChatTypeDecoration.Parameter.SENDER),
            "target" => DataResult<ChatTypeDecoration.Parameter>.Success(ChatTypeDecoration.Parameter.TARGET),
            "content" => DataResult<ChatTypeDecoration.Parameter>.Success(ChatTypeDecoration.Parameter.CONTENT),
            _ => DataResult<ChatTypeDecoration.Parameter>.Error(() => $"Unknown decoration parameter {name}")
        });

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, ChatTypeDecoration.Parameter value)
        => DataResult<U>.Success(ops.CreateString(value.GetName()));
}

//ChatTypeDecorationCodec codes the chat type decoration: translationKey(string) + parameters(VarInt length-prefixed list) + style
internal sealed class ChatTypeDecorationCodec : StreamCodec<FriendlyByteBuf, ChatTypeDecoration>
{
    public ChatTypeDecoration Decode(FriendlyByteBuf buf)
    {
        var key = buf.ReadString();
        int count = buf.ReadVarInt();
        var parameters = new List<ChatTypeDecoration.Parameter>(count);
        for (int i = 0; i < count; i++)
            parameters.Add(ParameterExtensions.ById(buf.ReadVarInt()));
        var style = StyleSerialization.StreamCodec.Decode(buf);
        return new(key, parameters, style);
    }

    public void Encode(FriendlyByteBuf buf, ChatTypeDecoration value)
    {
        buf.WriteString(value.TranslationKey);
        buf.WriteVarInt(value.Parameters.Count);
        foreach (var p in value.Parameters)
            buf.WriteVarInt((int)p);
        StyleSerialization.StreamCodec.Encode(buf, value.Style);
    }
}
