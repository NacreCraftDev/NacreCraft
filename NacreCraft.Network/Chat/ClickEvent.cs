using NacreCraft.Codec;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;

namespace NacreCraft.Network.Chat;

//Click event, maps to vanilla net.minecraft.network.chat.ClickEvent
//The action triggered when the text is clicked, such as opening a URL/running a command/changing page
public interface ClickEvent
{
    //CODEC click event codec dispatched by the action field, maps to vanilla ClickEvent.CODEC
    public static readonly Codec<ClickEvent> CODEC = new ClickEventCodec();

    //The action enum, maps to vanilla ClickEvent.Action
    //Identifies the click event type and carries its corresponding MapCodec
    public enum Action
    {
        OpenUrl,
        OpenFile,
        RunCommand,
        SuggestCommand,
        ChangePage,
        CopyToClipboard,
        Custom
    }

    public Action EventAction { get; }

    //Open URL, maps to vanilla ClickEvent.OpenUrl
    public sealed record OpenUrl(Uri Uri) : ClickEvent
    {
        public static readonly MapCodec<OpenUrl> CODEC = RecordCodecBuilder.Of1(
            Codecs.String.ComapFlatMap(ParseUri, uri => uri.ToString()).FieldOf("url")
                .ForGetter((OpenUrl value) => value.Uri),
            uri => new OpenUrl(uri));

        public Action EventAction => Action.OpenUrl;

        private static DataResult<Uri> ParseUri(string value)
            => Uri.TryCreate(value, UriKind.Absolute, out var uri)
                ? DataResult<Uri>.Success(uri)
                : DataResult<Uri>.Error(() => $"Invalid URL: {value}");
    }

    //Open file, maps to vanilla ClickEvent.OpenFile
    public sealed record OpenFile(string Path) : ClickEvent
    {
        public static readonly MapCodec<OpenFile> CODEC = RecordCodecBuilder.Of1(
            Codecs.String.FieldOf("path").ForGetter((OpenFile value) => value.Path),
            path => new OpenFile(path));

        public Action EventAction => Action.OpenFile;
    }

    //Run command, maps to vanilla ClickEvent.RunCommand
    public sealed record RunCommand(string Command) : ClickEvent
    {
        public static readonly MapCodec<RunCommand> CODEC = RecordCodecBuilder.Of1(
            Codecs.String.FieldOf("command").ForGetter((RunCommand value) => value.Command),
            command => new RunCommand(command));

        public Action EventAction => Action.RunCommand;
    }

    //Suggest command, maps to vanilla ClickEvent.SuggestCommand
    public sealed record SuggestCommand(string Command) : ClickEvent
    {
        public static readonly MapCodec<SuggestCommand> CODEC = RecordCodecBuilder.Of1(
            Codecs.String.FieldOf("command").ForGetter((SuggestCommand value) => value.Command),
            command => new SuggestCommand(command));

        public Action EventAction => Action.SuggestCommand;
    }

    //Change page, maps to vanilla ClickEvent.ChangePage
    public sealed record ChangePage(int Page) : ClickEvent
    {
        public static readonly MapCodec<ChangePage> CODEC = RecordCodecBuilder.Of1(
            Codecs.Int.FieldOf("page").ForGetter((ChangePage value) => value.Page),
            page => new ChangePage(page));

        public Action EventAction => Action.ChangePage;
    }

    //Copy to clipboard, maps to vanilla ClickEvent.CopyToClipboard
    public sealed record CopyToClipboard(string Value) : ClickEvent
    {
        public static readonly MapCodec<CopyToClipboard> CODEC = RecordCodecBuilder.Of1(
            Codecs.String.FieldOf("value").ForGetter((CopyToClipboard value) => value.Value),
            value => new CopyToClipboard(value));

        public Action EventAction => Action.CopyToClipboard;
    }

    //Custom server payload, maps to vanilla ClickEvent.Custom
    //Carries any dynamic NBT tag as payload
    public sealed record Custom(Identifier Id, Optional<Tag> Payload) : ClickEvent
    {
        public static readonly MapCodec<Custom> CODEC = RecordCodecBuilder.Of2(
            IdentifierCodec.Instance.FieldOf("id").ForGetter((Custom value) => value.Id),
            new NbtTagCodec().OptionalFieldOf("payload").ForGetter((Custom value) => value.Payload),
            (id, payload) => new Custom(id, payload));

        public Action EventAction => Action.Custom;
    }
}

//ClickEventActions serialized names and server eligibility of the click actions, maps to vanilla ClickEvent.Action methods
public static class ClickEventActions
{
    //GetSerializedName the save name of the action, maps to vanilla getSerializedName
    public static string GetSerializedName(this ClickEvent.Action action) => action switch
    {
        ClickEvent.Action.OpenUrl => "open_url",
        ClickEvent.Action.OpenFile => "open_file",
        ClickEvent.Action.RunCommand => "run_command",
        ClickEvent.Action.SuggestCommand => "suggest_command",
        ClickEvent.Action.ChangePage => "change_page",
        ClickEvent.Action.CopyToClipboard => "copy_to_clipboard",
        _ => "custom"
    };

    //IsAllowedFromServer whether a server-side dialog may use the action, maps to vanilla isAllowedFromServer
    //OpenFile touches the client filesystem and is therefore client-only
    public static bool IsAllowedFromServer(this ClickEvent.Action action) => action != ClickEvent.Action.OpenFile;

    public static ClickEvent.Action? TryParse(string name) => name switch
    {
        "open_url" => ClickEvent.Action.OpenUrl,
        "open_file" => ClickEvent.Action.OpenFile,
        "run_command" => ClickEvent.Action.RunCommand,
        "suggest_command" => ClickEvent.Action.SuggestCommand,
        "change_page" => ClickEvent.Action.ChangePage,
        "copy_to_clipboard" => ClickEvent.Action.CopyToClipboard,
        "custom" => ClickEvent.Action.Custom,
        _ => null
    };
}

//ClickEventCodec action-dispatched click event codec, maps to vanilla ClickEvent.CODEC dispatch
internal sealed class ClickEventCodec : AbstractMapCodec<ClickEvent>
{
    private const string ActionField = "action";

    public override DataResult<ClickEvent> Decode<U>(DynamicOps<U> ops, MapLike<U> input)
    {
        var actionTag = input.Get(ActionField);
        if (!actionTag.IsPresent) return DataResult<ClickEvent>.Error(() => $"Missing key {ActionField}");
        var actionText = ops.GetStringValue(actionTag.Get());
        if (!actionText.Result().IsPresent) return DataResult<ClickEvent>.Error(() => "Click action must be a string");
        var action = ClickEventActions.TryParse(actionText.GetOrThrow());
        if (action is null) return DataResult<ClickEvent>.Error(() => $"Unknown click action {actionText.GetOrThrow()}");
        if (!action.Value.IsAllowedFromServer())
            return DataResult<ClickEvent>.Error(() => $"Click event type not allowed: {action.Value.GetSerializedName()}");
        return DecodeAction(ops, input, action.Value);
    }

    private static DataResult<ClickEvent> DecodeAction<U>(DynamicOps<U> ops, MapLike<U> input, ClickEvent.Action action)
        => action switch
        {
            ClickEvent.Action.OpenUrl => ClickEvent.OpenUrl.CODEC.Decode(ops, input).Map<ClickEvent>(value => value),
            ClickEvent.Action.RunCommand => ClickEvent.RunCommand.CODEC.Decode(ops, input).Map<ClickEvent>(value => value),
            ClickEvent.Action.SuggestCommand => ClickEvent.SuggestCommand.CODEC.Decode(ops, input).Map<ClickEvent>(value => value),
            ClickEvent.Action.ChangePage => ClickEvent.ChangePage.CODEC.Decode(ops, input).Map<ClickEvent>(value => value),
            ClickEvent.Action.CopyToClipboard => ClickEvent.CopyToClipboard.CODEC.Decode(ops, input).Map<ClickEvent>(value => value),
            ClickEvent.Action.Custom => ClickEvent.Custom.CODEC.Decode(ops, input).Map<ClickEvent>(value => value),
            _ => DataResult<ClickEvent>.Error(() => $"Click event type not allowed: {action.GetSerializedName()}")
        };

    public override RecordBuilder<U> EncodeTo<U>(DynamicOps<U> ops, ClickEvent value, RecordBuilder<U> builder)
    {
        if (!value.EventAction.IsAllowedFromServer())
            throw new InvalidOperationException($"Click event type not allowed: {value.EventAction.GetSerializedName()}");
        switch (value)
        {
            case ClickEvent.OpenUrl openUrl:
                ClickEvent.OpenUrl.CODEC.EncodeTo(ops, openUrl, builder);
                break;
            case ClickEvent.RunCommand runCommand:
                ClickEvent.RunCommand.CODEC.EncodeTo(ops, runCommand, builder);
                break;
            case ClickEvent.SuggestCommand suggestCommand:
                ClickEvent.SuggestCommand.CODEC.EncodeTo(ops, suggestCommand, builder);
                break;
            case ClickEvent.ChangePage changePage:
                ClickEvent.ChangePage.CODEC.EncodeTo(ops, changePage, builder);
                break;
            case ClickEvent.CopyToClipboard copy:
                ClickEvent.CopyToClipboard.CODEC.EncodeTo(ops, copy, builder);
                break;
            case ClickEvent.Custom custom:
                ClickEvent.Custom.CODEC.EncodeTo(ops, custom, builder);
                break;
            default:
                throw new InvalidOperationException($"Unsupported click event type {value.GetType().Name}");
        }
        builder.Add(ActionField, ops.CreateString(value.EventAction.GetSerializedName()));
        return builder;
    }
}

//NbtTagCodec encodes an arbitrary NBT tag through the source ops conversion, maps to vanilla ExtraCodecs.NBT
internal sealed class NbtTagCodec : ScalarCodec<Tag>
{
    public override DataResult<Tag> Parse<U>(DynamicOps<U> ops, U input)
    {
        try
        {
            return DataResult<Tag>.Success(ops.ConvertTo(NbtOps.Instance, input));
        }
        catch (Exception e)
        {
            return DataResult<Tag>.Error(() => e.Message);
        }
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, Tag value)
    {
        try
        {
            return DataResult<U>.Success(NbtOps.Instance.ConvertTo(ops, value));
        }
        catch (Exception e)
        {
            return DataResult<U>.Error(() => e.Message);
        }
    }
}
