using NacreCraft.Codec;
using NacreCraft.Commands;
using NacreCraft.Commands.Arguments;
using NacreCraft.Commands.Context;
using NacreCraft.Commands.Exceptions;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Util;
using StringReader = NacreCraft.Commands.StringReader;
using UtilSyntaxException = NacreCraft.Util.Parsing.Packrat.Commands.CommandSyntaxException;

namespace NacreCraft.Game.Commands.Arguments;

//ResourceOrIdArgument resolves a registry id or an inline SNBT value, maps to vanilla net.minecraft.commands.arguments.ResourceOrIdArgument
//When an inline codec is supplied the argument accepts either an identifier or an SNBT value decoded by that codec
public sealed class ResourceOrIdArgument<T> : ArgumentType<ResourceOrIdArgument<T>.Result> where T : class
{
    public static readonly DynamicCommandExceptionType ErrorFailedToParse =
        new(error => new LiteralMessage($"failed to parse value: {error}"));

    public static readonly Dynamic2CommandExceptionType ErrorNoSuchElement =
        new((id, registry) => new LiteralMessage($"no such element {id} in {registry}"));

    private static RegistryOps<Tag>? _registryOps;
    private static TagParser<Tag>? _tagParser;

    private static RegistryOps<Tag> RegistryOpsForCommands
        => _registryOps ??= new RegistryOps<Tag>(NbtOps.Instance, BuiltInRegistries.CreateRegistryAccess());

    private static TagParser<Tag> TagParserForCommands
        => _tagParser ??= TagParser<Tag>.Create(RegistryOpsForCommands);

    private readonly Registry<T>? _registry;
    private readonly Func<Identifier, T?>? _resolver;
    private readonly Codec<T>? _inlineCodec;

    public ResourceOrIdArgument(Registry<T>? registry = null, Codec<T>? inlineCodec = null,
        Func<Identifier, T?>? resolver = null)
    {
        _registry = registry;
        _resolver = resolver;
        _inlineCodec = inlineCodec;
    }

    public Result Parse(StringReader reader)
    {
        var cursor = reader.Cursor;
        try
        {
            if (reader.CanRead() && (reader.Peek() == '{' || reader.Peek() == '['))
                return ParseInline(reader);
            while (reader.CanRead() && reader.Peek() != ' ') reader.Skip();
            var text = reader.String[cursor..reader.Cursor];
            var id = Identifier.Parse(text);
            if (_resolver is not null)
            {
                var value = _resolver(id);
                return value is null
                    ? new Result(null, id)
                    : new Result(Holder<T>.Direct(value), null);
            }
            if (_registry is null) return new Result(null, id);
            var holder = _registry.GetHolder(id);
            return new Result(holder, id);
        }
        catch (CommandSyntaxException)
        {
            reader.SetCursor(cursor);
            throw;
        }
    }

    private Result ParseInline(StringReader reader)
    {
        if (_inlineCodec is null)
            throw ErrorFailedToParse.CreateWithContext(reader, "inline values are not allowed");
        var nbtReader = new CommandStringReader(reader.String) { Cursor = reader.Cursor };
        Tag tag;
        try
        {
            tag = TagParserForCommands.ParseAsArgument(nbtReader);
        }
        catch (UtilSyntaxException e)
        {
            throw ErrorFailedToParse.CreateWithContext(reader, e.RawMessage);
        }
        reader.SetCursor(nbtReader.Cursor);
        var parsed = _inlineCodec.Parse(RegistryOpsForCommands, tag);
        if (!parsed.IsSuccess)
            throw ErrorFailedToParse.CreateWithContext(reader, parsed.ErrorMessage ?? "invalid value");
        return new Result(Holder<T>.Direct(parsed.GetOrThrow()), null);
    }

    //GetResource resolves the parsed result, failing for an id that was not loaded, maps to vanilla ResourceOrIdArgument.getResource
    public static T GetResource(CommandContext<CommandSourceStack> context, string name, Registry<T>? registry)
    {
        var result = context.GetArgument<Result>(name);
        if (result.Element is { } element) return element.Value;
        throw ErrorNoSuchElement.Create(result.Id?.ToString() ?? "?",
            registry?.Key.Identifier.ToString() ?? "unknown");
    }

    public sealed record Result(Holder<T>? Element, Identifier? Id);
}
