using NacreCraft.Codec;
using NacreCraft.DataFixer.Schemas;

namespace NacreCraft.DataFixer.Fixes;

//forces the default graphics backend option, maps to vanilla OptionsForceDefaultGraphicsApiFix
public class OptionsForceDefaultGraphicsApiFix : SimpleRemainderFix
{
    public OptionsForceDefaultGraphicsApiFix(Schema outputSchema)
        : base(outputSchema, "OptionsForceDefaultGraphicsApiFix", References.Options) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
        => tag.Set("preferredGraphicsBackend", tag.CreateString("default"));
}

//splits the graphics mode value into a settings field, maps to vanilla OptionsGraphicsModeSplitFix
public class OptionsGraphicsModeSplitFix : SimpleRemainderFix
{
    private readonly string _newFieldName;
    private readonly string _valueIfFast;
    private readonly string _valueIfFancy;
    private readonly string _valueIfFabulous;

    public OptionsGraphicsModeSplitFix(Schema outputSchema, string newFieldName, string valueIfFast,
        string valueIfFancy, string valueIfFabulous)
        : base(outputSchema, "graphicsMode split to " + newFieldName, References.Options, true)
    {
        _newFieldName = newFieldName;
        _valueIfFast = valueIfFast;
        _valueIfFancy = valueIfFancy;
        _valueIfFabulous = valueIfFabulous;
    }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
    {
        var mode = tag.Get("graphicsMode").AsString().Result();
        var value = !mode.IsPresent ? _valueIfFancy : mode.Get() switch
        {
            "2" => _valueIfFabulous,
            "0" => _valueIfFast,
            _ => _valueIfFancy,
        };
        return tag.Set(_newFieldName, tag.CreateString(value));
    }
}

//converts menu blurriness float string to an integer percentage step, maps to vanilla OptionsMenuBlurrinessFix
public class OptionsMenuBlurrinessFix : SimpleRemainderFix
{
    public OptionsMenuBlurrinessFix(Schema outputSchema)
        : base(outputSchema, "OptionsMenuBlurrinessFix", References.Options) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
        => tag.Update("menuBackgroundBlurriness", value =>
        {
            var text = value.AsString("0.5");
            var intValue = float.TryParse(text, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var parsed)
                ? (int)MathF.Round(parsed * 10.0f)
                : 5;
            return value.CreateString(intValue.ToString(System.Globalization.CultureInfo.InvariantCulture));
        });
}

//renames showNowPlayingToast to musicToast, maps to vanilla OptionsMusicToastFix
public class OptionsMusicToastFix : SimpleRemainderFix
{
    public OptionsMusicToastFix(Schema outputSchema, bool changesType)
        : base(outputSchema, "OptionsMusicToastFix", References.Options, changesType) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
        => tag.RenameAndFixField("showNowPlayingToast", "musicToast", old =>
        {
            var text = old.AsString("false");
            return tag.CreateString(text == "false" ? "never" : "pause_and_toast");
        });
}

//sets graphicsPreset to custom, maps to vanilla OptionsSetGraphicsPresetToCustomFix
public class OptionsSetGraphicsPresetToCustomFix : SimpleRemainderFix
{
    public OptionsSetGraphicsPresetToCustomFix(Schema outputSchema)
        : base(outputSchema, "graphicsPreset set to \"custom\"", References.Options, true) { }

    protected override Dynamic<object> FixTag(Dynamic<object> tag)
        => tag.Set("graphicsPreset", tag.CreateString("custom"));
}

//remaps chunk status names, maps to vanilla RemapChunkStatusFix
public class RemapChunkStatusFix : SimpleRemainderFix
{
    private readonly Func<string, string> _mapper;

    public RemapChunkStatusFix(Schema schema, string name, Func<string, string> mapper)
        : base(schema, name, References.Chunk)
        => _mapper = mapper;

    protected override Dynamic<object> FixTag(Dynamic<object> data)
        => data.Update("Status", FixStatus)
            .Update("below_zero_retrogen", below => below.Update("target_status", FixStatus));

    private Dynamic<object> FixStatus(Dynamic<object> dynamic)
    {
        var text = dynamic.AsString().Result();
        if (!text.IsPresent) return dynamic;
        return dynamic.CreateString(_mapper(NamespacedSchema.EnsureNamespaced(text.Get())));
    }
}
