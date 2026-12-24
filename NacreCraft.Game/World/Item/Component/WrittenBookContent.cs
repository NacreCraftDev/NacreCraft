using NacreCraft.Codec;
using NacreCraft.Network;
using NacreCraft.Network.Chat;
using NacreCraft.Util;
//Alias avoids clashing with Component, the last segment of the enclosing namespace; namespace members take precedence over using aliases so the names cannot match
using ChatComponent = NacreCraft.Network.Chat.Component;

namespace NacreCraft.Game.World.Items.Component;

//WrittenBookContent written book contents: title plus author plus generation plus page list plus resolved flag
//Maps to vanilla net.minecraft.world.item.component.WrittenBookContent
public sealed class WrittenBookContent : IEquatable<WrittenBookContent>
{
    //TitleMaxLength title length limit, maps to vanilla TITLE_MAX_LENGTH
    public const int TitleMaxLength = 32;

    //MaxGeneration generation limit, maps to vanilla MAX_GENERATION
    public const int MaxGeneration = 3;

    //PageListCodec page list codec, each page is a filterable component, exposed for the written-book functions
    public static readonly Codec<IReadOnlyList<Filterable<ChatComponent>>> PagesCodec =
        Filterable<ChatComponent>.CodecOf(ComponentSerialization.JsonCodec).ListOf();

    //TitleCodec filterable title limited to 32 characters, maps to vanilla title codec
    public static readonly Codec<Filterable<string>> TitleCodec =
        Filterable<string>.CodecOf(ExtraCodecs.StringLength(0, TitleMaxLength));

    //Codec persistence codec, five fields, maps to vanilla CODEC
    public static readonly Codec<WrittenBookContent> Codec = RecordCodecBuilder.Of5(
        TitleCodec.FieldOf("title")
            .ForGetter((WrittenBookContent content) => content.Title),
        Codecs.String.FieldOf("author").ForGetter((WrittenBookContent content) => content.Author),
        ExtraCodecs.IntRange(0, MaxGeneration).OptionalFieldOf("generation", 0)
            .ForGetter((WrittenBookContent content) => content.Generation),
        PagesCodec.OptionalFieldOf("pages", Array.Empty<Filterable<ChatComponent>>())
            .ForGetter((WrittenBookContent content) => content.Pages),
        Codecs.Bool.OptionalFieldOf("resolved", false).ForGetter((WrittenBookContent content) => content.Resolved),
        (title, author, generation, pages, resolved)
            => new WrittenBookContent(title, author, generation, pages, resolved));

    //StreamCodec network codec, maps to vanilla STREAM_CODEC
    public static readonly StreamCodec<RegistryFriendlyByteBuf, WrittenBookContent> StreamCodec =
        new WrittenBookContentStreamCodec();

    //Empty empty written book, maps to vanilla EMPTY
    public static readonly WrittenBookContent Empty = new(
        Filterable<string>.PassThrough(""), "", 0, Array.Empty<Filterable<ChatComponent>>(), true);

    public WrittenBookContent(
        Filterable<string> title, string author, int generation,
        IReadOnlyList<Filterable<ChatComponent>> pages, bool resolved)
    {
        if (generation < 0 || generation > MaxGeneration)
            throw new ArgumentException($"generation {generation} is outside the range 0 to {MaxGeneration}");
        Title = title;
        Author = author;
        Generation = generation;
        Pages = pages;
        Resolved = resolved;
    }

    public Filterable<string> Title { get; }
    public string Author { get; }
    public int Generation { get; }
    public IReadOnlyList<Filterable<ChatComponent>> Pages { get; }
    public bool Resolved { get; }

    //CraftCopy copies it and increments the generation, maps to vanilla craftCopy
    public WrittenBookContent CraftCopy()
        => new(Title, Author, Generation + 1, Pages, Resolved);

    //MarkResolved marks it as resolved, maps to vanilla markResolved
    public WrittenBookContent MarkResolved() => new(Title, Author, Generation, Pages, true);

    //WithReplacedPages swaps the page list and marks the content unresolved, maps to vanilla withReplacedPages
    public WrittenBookContent WithReplacedPages(IReadOnlyList<Filterable<ChatComponent>> pages)
        => new(Title, Author, Generation, pages, false);

    public bool Equals(WrittenBookContent? other)
        => other is not null
           && Author == other.Author
           && Generation == other.Generation
           && Resolved == other.Resolved
           && Title == other.Title
           && Pages.SequenceEqual(other.Pages);

    public override bool Equals(object? obj) => Equals(obj as WrittenBookContent);

    public override int GetHashCode() => HashCode.Combine(Title, Author, Generation, Resolved);

    public override string ToString() => $"WrittenBookContent[{Author}, generation={Generation}, pages={Pages.Count}]";
}

//WrittenBookContentStreamCodec title plus author plus generation plus page list plus resolved flag, maps to vanilla STREAM_CODEC
internal sealed class WrittenBookContentStreamCodec : StreamCodec<RegistryFriendlyByteBuf, WrittenBookContent>
{
    private static readonly StreamCodec<RegistryFriendlyByteBuf, Filterable<string>> TitleCodec =
        Filterable<string>.StreamCodecOf(ByteBufCodecs.StringUtf8(WrittenBookContent.TitleMaxLength));

    private static readonly StreamCodec<RegistryFriendlyByteBuf, Filterable<ChatComponent>> PageCodec =
        Filterable<ChatComponent>.StreamCodecOf(ComponentSerialization.StreamCodec);

    public WrittenBookContent Decode(RegistryFriendlyByteBuf buf)
    {
        var title = TitleCodec.Decode(buf);
        var author = buf.ReadString();
        var generation = buf.ReadVarInt();
        var size = buf.ReadVarInt();
        var pages = new List<Filterable<ChatComponent>>(Math.Min(size, ByteBufCodecs.MaxInitialCollectionSize));
        for (var i = 0; i < size; i++) pages.Add(PageCodec.Decode(buf));
        var resolved = buf.ReadBoolean();
        return new WrittenBookContent(title, author, generation, pages, resolved);
    }

    public void Encode(RegistryFriendlyByteBuf buf, WrittenBookContent value)
    {
        TitleCodec.Encode(buf, value.Title);
        buf.WriteString(value.Author);
        buf.WriteVarInt(value.Generation);
        buf.WriteVarInt(value.Pages.Count);
        foreach (var page in value.Pages) PageCodec.Encode(buf, page);
        buf.WriteBoolean(value.Resolved);
    }
}
