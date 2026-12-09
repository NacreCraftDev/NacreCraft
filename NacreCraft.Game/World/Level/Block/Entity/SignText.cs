using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Network.Chat;
using NacreCraft.Storage;
using ChatComponent = NacreCraft.Network.Chat.Component;

namespace NacreCraft.Game.World.Level.Block.Entity;

//SignText the four lines of one sign face, maps to vanilla net.minecraft.world.level.block.entity.SignText
public sealed class SignText
{
    public const int Lines = 4;

    private static readonly ChatComponent[] EmptyMessages =
    {
        CommonComponents.Empty, CommonComponents.Empty, CommonComponents.Empty, CommonComponents.Empty,
    };

    private static readonly Codec<ChatComponent[]> LinesCodec = ComponentSerialization.Codec.ListOf().ComapFlatMap(
        list => list.Count == Lines
            ? DataResult<ChatComponent[]>.Success(list.ToArray())
            : DataResult<ChatComponent[]>.Error(() => "Expected exactly 4 sign lines"),
        array => array.ToList());

    public static readonly Codec<SignText> DirectCodec = RecordCodecBuilder.Of4(
        LinesCodec.FieldOf("messages").ForGetter((SignText value) => value.Messages),
        LinesCodec.OptionalFieldOf("filtered_messages").ForGetter((SignText value) => value.FilteredMessagesOption()),
        DyeColor.Codec.OptionalFieldOf("color", DyeColor.Black).ForGetter((SignText value) => value.Color),
        Codecs.Bool.OptionalFieldOf("has_glowing_text", false).ForGetter((SignText value) => value.HasGlowingText),
        (messages, filtered, color, glowing) => new SignText(messages, filtered.OrElse(messages), color, glowing));

    private readonly ChatComponent[] _messages;
    private readonly ChatComponent[] _filteredMessages;

    public SignText()
        : this((ChatComponent[])EmptyMessages.Clone(), (ChatComponent[])EmptyMessages.Clone(), DyeColor.Black, false)
    {
    }

    public SignText(ChatComponent[] messages, ChatComponent[] filteredMessages, DyeColor color, bool hasGlowingText)
    {
        _messages = messages;
        _filteredMessages = filteredMessages;
        Color = color;
        HasGlowingText = hasGlowingText;
    }

    public DyeColor Color { get; }

    public bool HasGlowingText { get; }

    public ChatComponent[] Messages => _messages;

    public ChatComponent[] GetMessages(bool filtered) => filtered ? _filteredMessages : _messages;

    public ChatComponent GetMessage(int index, bool filtered) => GetMessages(filtered)[index];

    public SignText SetHasGlowingText(bool glowing)
        => glowing == HasGlowingText ? this : new SignText(_messages, _filteredMessages, Color, glowing);

    public SignText SetColor(DyeColor color)
        => ReferenceEquals(color, Color) ? this : new SignText(_messages, _filteredMessages, color, HasGlowingText);

    public SignText SetMessage(int index, ChatComponent message) => SetMessage(index, message, message);

    public SignText SetMessage(int index, ChatComponent raw, ChatComponent filtered)
    {
        var messages = (ChatComponent[])_messages.Clone();
        var filteredMessages = (ChatComponent[])_filteredMessages.Clone();
        messages[index] = raw;
        filteredMessages[index] = filtered;
        return new SignText(messages, filteredMessages, Color, HasGlowingText);
    }

    public bool HasMessage(Player player)
        => GetMessages(player.IsTextFilteringEnabled()).Any(message => !string.IsNullOrEmpty(message.GetString()));

    public bool HasAnyClickCommands(Player player)
        => GetMessages(player.IsTextFilteringEnabled()).Any(message => message.Style.ClickEvent is ClickEvent.RunCommand);

    private Optional<ChatComponent[]> FilteredMessagesOption()
        => _filteredMessages.SequenceEqual(_messages) ? Optional<ChatComponent[]>.Empty() : Optional<ChatComponent[]>.Of(_filteredMessages);
}
