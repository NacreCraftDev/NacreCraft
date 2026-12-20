using NacreCraft.Codec;
using NacreCraft.Registry;

namespace NacreCraft.Registry;

//TagEntry tag entry, maps to vanilla net.minecraft.tags.TagEntry
//Represents an entry in a tag, either an element reference or a tag reference, each with a required flag
//The serialized format aligns with the vanilla string prefix encoding
//   #id optional tag    !#id required tag    !id required element    id optional element
public sealed record TagEntry(Identifier EntryId, bool Required, bool IsTag)
{
    //FromString parses a string into a TagEntry by its prefix, maps to vanilla TagEntry string form
    //Plain ids and #tag are required; optional entries are represented by the JSON object form, while this parser also
    //accepts the legacy NC !prefix and a trailing ? for older data files
    public static TagEntry FromString(string s)
    {
        var required = true;
        if (s.StartsWith("!#"))
        {
            return new TagEntry(Identifier.Parse(s[2..]), true, true);
        }
        if (s.StartsWith("#"))
        {
            var isOptional = s.EndsWith("?");
            return new TagEntry(Identifier.Parse(isOptional ? s[1..^1] : s[1..]), !isOptional, true);
        }
        if (s.StartsWith("!"))
        {
            return new TagEntry(Identifier.Parse(s[1..]), true, false);
        }
        if (s.EndsWith("?"))
        {
            required = false;
            s = s[..^1];
        }
        return new TagEntry(Identifier.Parse(s), required, false);
    }

    //AsString serializes to vanilla's plain required string form; optional entries use the object form in TagFile.ToJson
    public string AsString()
    {
        var tagPrefix = IsTag ? "#" : "";
        return tagPrefix + EntryId;
    }

    //Element factory that builds an element reference
    public static TagEntry Element(Identifier id, bool required) => new(id, required, false);

    //Tag factory that builds a tag reference
    public static TagEntry Tag(Identifier id, bool required) => new(id, required, true);

    //Build resolves the entry into elements, adds them to output and returns whether it succeeded
    //elementGetter resolves an element reference, returns false on failure when Required, otherwise ignores it
    //tagGetter resolves a tag reference and returns all of its elements
    public bool Build<T>(
        Func<Identifier, Optional<T>> elementGetter,
        Func<Identifier, Optional<IEnumerable<T>>> tagGetter,
        ICollection<T> output)
    {
        if (!IsTag)
        {
            var value = elementGetter(EntryId);
            if (value.IsPresent)
            {
                output.Add(value.Get());
                return true;
            }
            return !Required;
        }
        var tagValues = tagGetter(EntryId);
        if (tagValues.IsPresent)
        {
            foreach (var v in tagValues.Get())
            {
                output.Add(v);
            }
            return true;
        }
        return !Required;
    }

    public override string ToString() => AsString();
}
