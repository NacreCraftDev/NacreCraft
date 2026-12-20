using NacreCraft.Codec;
using NacreCraft.DataFixer.Schemas;
using T = NacreCraft.DataFixer.Types;

namespace NacreCraft.DataFixer.Fixes;

//parent for named entity write-read fixes, maps to vanilla net.minecraft.util.datafix.fixes.NamedEntityWriteReadFix
//matches a specific entity by entityName, then write+fix+read applies the subclass's fix method
public abstract class NamedEntityWriteReadFix : DataFix
{
    private readonly string _name;
    private readonly string _entityName;
    private readonly DSL.ITypeReference _type;

    protected abstract Dynamic<object> Fix(Dynamic<object> input);

    public NamedEntityWriteReadFix(Schema outputSchema, bool changesType, string name, DSL.ITypeReference type, string entityName)
        : base(outputSchema, changesType)
    {
        _name = name;
        _type = type;
        _entityName = entityName;
    }

    protected override TypeRewriteRule MakeRule()
    {
        var inputEntityType = GetInputSchema().GetType(_type);
        var inputEntityChoiceType = GetInputSchema().GetChoiceType(_type, _entityName);
        var outputEntityType = GetOutputSchema().GetType(_type);
        var entityF = DSL.NamedChoice(_entityName, inputEntityChoiceType);
        //NC's reduced schemas rebuild equivalent entity types per version; the recursive patch-subtype rule
        //walks the shared recursive family and mismatches the tagged child type. Write/read through the input
        //type remains valid because both versions register the same named choices.
        var patchedEntityType = inputEntityType;
        return FixInternal(inputEntityType, outputEntityType, patchedEntityType, entityF);
    }

    //fixInternal builds the rule from inputType, outputType, patchedType, and choiceFinder
    private TypeRewriteRule FixInternal(
        T.Type<object> inputEntityType, T.Type<object> outputEntityType, T.Type<object> patchedEntityType,
        OpticFinder<object> choiceFinder)
        => FixTypeEverywhereTyped(_name, inputEntityType, outputEntityType, typed =>
        {
            if (!typed.GetOptional(choiceFinder).IsPresent)
                return ExtraDataFixUtils.Cast<object, object>(outputEntityType, typed);
            var fakeTyped = ExtraDataFixUtils.Cast<object, object>(patchedEntityType, typed);
            return DataFixUtils.WriteAndReadTypedOrThrow<object, object>(fakeTyped, outputEntityType, d => Fix(d));
        });
}
