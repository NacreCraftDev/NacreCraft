using NacreCraft.Codec;
using NacreCraft.DataFixer.Schemas;
using T = NacreCraft.DataFixer.Types;
using DfuPair = NacreCraft.DataFixer.Util.Pair<object, object>;

namespace NacreCraft.DataFixer.Fixes;

//abstract block property fix, maps to vanilla net.minecraft.util.datafix.fixes.AbstractBlockPropertyFix
public abstract class AbstractBlockPropertyFix : DataFix
{
    private readonly string _name;

    protected AbstractBlockPropertyFix(Schema outputSchema, string name) : base(outputSchema, false)
    {
        _name = name;
    }

    protected abstract bool ShouldFix(string blockId);

    protected abstract Dynamic<object> FixProperties(string blockId, Dynamic<object> properties);

    protected override TypeRewriteRule MakeRule()
        => FixTypeEverywhereTyped(_name, GetInputSchema().GetType(References.BlockState), input =>
            input.Update(DSL.RemainderFinder(), tag =>
            {
                var nameOpt = tag.Get(FixConstants.StateHolderName).AsString().Result();
                if (!nameOpt.IsPresent) return tag;
                var blockId = NamespacedSchema.EnsureNamespaced(nameOpt.Get());
                if (!ShouldFix(blockId)) return tag;
                return tag.Update(FixConstants.StateHolderProperties, properties => FixProperties(blockId, properties));
            }));
}

//adds a field at the end of a path, maps to vanilla net.minecraft.util.datafix.fixes.AddFieldFix
public class AddFieldFix : DataFix
{
    private readonly string _name;
    private readonly DSL.ITypeReference _type;
    private readonly string _fieldName;
    private readonly string[] _path;
    private readonly Func<Dynamic<object>, Dynamic<object>> _fieldGenerator;

    public AddFieldFix(Schema outputSchema, DSL.ITypeReference type, string fieldName,
        Func<Dynamic<object>, Dynamic<object>> fieldGenerator, params string[] path)
        : base(outputSchema, false)
    {
        _type = type;
        _fieldName = fieldName;
        _fieldGenerator = fieldGenerator;
        _path = path;
        _name = $"Adding field `{fieldName}` to type `{type.TypeName().ToLowerInvariant()}`";
    }

    protected override TypeRewriteRule MakeRule()
        => FixTypeEverywhereTyped(_name, GetInputSchema().GetType(_type), GetOutputSchema().GetType(_type),
            input => input.Update(DSL.RemainderFinder(), tag => AddField(tag, 0)));

    private Dynamic<object> AddField(Dynamic<object> tag, int pathIndex)
    {
        if (pathIndex >= _path.Length)
            return tag.Set(_fieldName, _fieldGenerator(tag));
        var key = _path[pathIndex];
        var child = tag.Get(key).Result();
        if (!child.IsPresent) return tag;
        return tag.Set(key, AddField(child.Get(), pathIndex + 1));
    }
}

//renames advancement ids, maps to vanilla net.minecraft.util.datafix.fixes.AdvancementsRenameFix
public class AdvancementsRenameFix : DataFix
{
    private readonly string _name;
    private readonly Func<string, string> _renamer;

    public AdvancementsRenameFix(Schema outputSchema, bool changesType, string name, Func<string, string> renamer)
        : base(outputSchema, changesType)
    {
        _name = name;
        _renamer = renamer;
    }

    protected override TypeRewriteRule MakeRule()
        => FixTypeEverywhereTyped(_name, GetInputSchema().GetType(References.Advancements), input =>
            input.Update(DSL.RemainderFinder(), tag => tag.UpdateMapValues(entry =>
            {
                var id = entry.First.AsString(string.Empty);
                return new Pair<Dynamic<object>, Dynamic<object>>(tag.CreateString(_renamer(id)), entry.Second);
            })));
}

//renames and fixes a block property for one block id, maps to vanilla BlockPropertyRenameAndFix
public class BlockPropertyRenameAndFix : AbstractBlockPropertyFix
{
    private readonly string _blockId;
    private readonly string _oldPropertyName;
    private readonly string _newPropertyName;
    private readonly Func<string, string> _valueFixer;

    public BlockPropertyRenameAndFix(Schema outputSchema, string name, string blockId, string oldPropertyName,
        string newPropertyName, Func<string, string> valueFixer) : base(outputSchema, name)
    {
        _blockId = blockId;
        _oldPropertyName = oldPropertyName;
        _newPropertyName = newPropertyName;
        _valueFixer = valueFixer;
    }

    protected override bool ShouldFix(string blockId) => blockId == _blockId;

    protected override Dynamic<object> FixProperties(string blockId, Dynamic<object> properties)
        => properties.RenameAndFixField(_oldPropertyName, _newPropertyName,
            value => value.CreateString(_valueFixer(value.AsString(string.Empty))));
}

//renames blocks in block states and flat block states, maps to vanilla BlockRenameFix
public abstract class BlockRenameFix : DataFix
{
    private readonly string _name;

    protected BlockRenameFix(Schema outputSchema, string name) : base(outputSchema, false) => _name = name;

    protected abstract string RenameBlock(string block);

    protected override TypeRewriteRule MakeRule()
    {
        var blockStateRule = FixTypeEverywhereTyped(_name + " for block_state",
            GetInputSchema().GetType(References.BlockState), input =>
                input.Update(DSL.RemainderFinder(), tag =>
                {
                    var name = tag.Get(FixConstants.StateHolderName).AsString().Result();
                    if (!name.IsPresent) return tag;
                    return tag.Set(FixConstants.StateHolderName, tag.CreateString(RenameBlock(name.Get())));
                }));
        var flatRule = FixTypeEverywhereTyped(_name + " for flat_block_state",
            GetInputSchema().GetType(References.FlatBlockState), input =>
                input.Update(DSL.RemainderFinder(), tag =>
                {
                    var text = tag.AsString().Result();
                    if (!text.IsPresent) return tag;
                    return tag.CreateString(FixFlatBlockState(text.Get()));
                }));
        return TypeRewriteRule.Seq(blockStateRule, flatRule);
    }

    private string FixFlatBlockState(string text)
    {
        var end = text.Length;
        var properties = text.IndexOf('[');
        var nbt = text.IndexOf('{');
        if (properties > 0) end = properties;
        if (nbt > 0) end = Math.Min(end, nbt);
        return RenameBlock(text[..end]) + text[end..];
    }

    public static DataFix Create(Schema outputSchema, string name, Func<string, string> renamer)
        => new DynamicBlockRenameFix(outputSchema, name, renamer);

    private sealed class DynamicBlockRenameFix(Schema outputSchema, string name, Func<string, string> renamer)
        : BlockRenameFix(outputSchema, name)
    {
        protected override string RenameBlock(string block) => renamer(block);
    }
}

//renames fields of a named entity, maps to vanilla EntityFieldsRenameFix
public class EntityFieldsRenameFix : NamedEntityFix
{
    private readonly IReadOnlyDictionary<string, string> _renames;

    public EntityFieldsRenameFix(Schema outputSchema, string name, string entityType, IReadOnlyDictionary<string, string> renames)
        : base(outputSchema, false, name, References.Entity, entityType) => _renames = renames;

    protected override Typed<object> Fix(Typed<object> entity)
        => entity.Update(DSL.RemainderFinder(), FixTag);

    public Dynamic<object> FixTag(Dynamic<object> data)
    {
        foreach (var (from, to) in _renames) data = data.RenameField(from, to);
        return data;
    }
}

//renames entity type ids, maps to vanilla EntityRenameFix
public abstract class EntityRenameFix : DataFix
{
    protected readonly string Name;

    protected EntityRenameFix(string name, Schema outputSchema, bool changesType) : base(outputSchema, changesType)
        => Name = name;

    protected abstract (string Name, Typed<object> Entity) Fix(string name, Typed<object> entity);

    protected override TypeRewriteRule MakeRule()
    {
        var inputType = GetInputSchema().FindChoiceType(References.Entity);
        var outputType = GetOutputSchema().FindChoiceType(References.Entity);
        return FixTypeEverywhere(Name, inputType, outputType, ops => input =>
        {
            var oldName = (string)input.First;
            if (!inputType.Types().TryGetValue(oldName, out var childType))
                throw new InvalidOperationException($"Unknown entity type {oldName} in {Name}");
            var entity = new Typed<object>(childType, ops, input.Second);
            var (newName, newEntity) = Fix(oldName, entity);
            if (!outputType.HasType(newName))
                throw new InvalidOperationException($"Unknown renamed entity type {newName} in {Name}");
            return new DfuPair(newName, newEntity.Value);
        });
    }
}

//renames item ids in item stacks, maps to vanilla ItemRenameFix
public abstract class ItemRenameFix : DataFix
{
    private readonly string _name;

    protected ItemRenameFix(Schema outputSchema, string name) : base(outputSchema, false) => _name = name;

    protected abstract string FixItem(string item);

    protected override TypeRewriteRule MakeRule()
        => FixTypeEverywhereTyped(_name, GetInputSchema().GetType(References.ItemStack), input =>
            input.Update(DSL.RemainderFinder(), FixItemStackTag));

    private Dynamic<object> FixItemStackTag(Dynamic<object> tag)
        => FixHelpers.FixStringField(tag, "id", value => FixItem(NamespacedSchema.EnsureNamespaced(value)));

    public static DataFix Create(Schema outputSchema, string name, Func<string, string> fixItem)
        => new DynamicItemRenameFix(outputSchema, name, fixItem);

    private sealed class DynamicItemRenameFix(Schema outputSchema, string name, Func<string, string> fixItem)
        : ItemRenameFix(outputSchema, name)
    {
        protected override string FixItem(string item) => fixItem(item);
    }
}

//fixes item stack tags for matching item ids, maps to vanilla ItemStackTagFix
public abstract class ItemStackTagFix : DataFix
{
    private readonly string _name;
    private readonly Func<string, bool> _idFilter;

    protected ItemStackTagFix(Schema outputSchema, string name, Func<string, bool> idFilter)
        : base(outputSchema, false)
    {
        _name = name;
        _idFilter = idFilter;
    }

    protected abstract Typed<object> FixItemStackTag(Typed<object> tag);

    protected override TypeRewriteRule MakeRule()
    {
        var itemStackType = GetInputSchema().GetType(References.ItemStack);
        var idFinder = DSL.FieldFinder("id", NamespacedSchema.NamespacedString());
        return FixTypeEverywhereTyped(_name, itemStackType, input =>
        {
            var id = input.GetOptional(idFinder);
            return id.IsPresent && _idFilter(id.Get()) ? FixItemStackTag(input) : input;
        });
    }
}

//casts a named entity to the unchecked output type, maps to vanilla NamedEntityConvertUncheckedFix
public class NamedEntityConvertUncheckedFix : NamedEntityFix
{
    public NamedEntityConvertUncheckedFix(Schema outputSchema, string name, DSL.ITypeReference type, string entityName)
        : base(outputSchema, true, name, type, entityName) { }

    protected override Typed<object> Fix(Typed<object> entity)
        => ExtraDataFixUtils.Cast<object, object>(GetOutputSchema().GetChoiceType(TypeRef, EntityName), entity);
}

//renames a namespaced type value through an operator, maps to vanilla NamespacedTypeRenameFix
//NC schemas represent block/item names as const strings in the remainder, so the transform happens on the remainder string
public class NamespacedTypeRenameFix : DataFix
{
    private readonly string _name;
    private readonly DSL.ITypeReference _type;
    private readonly Func<string, string> _renamer;

    public NamespacedTypeRenameFix(Schema outputSchema, string name, DSL.ITypeReference type, Func<string, string> renamer)
        : base(outputSchema, false)
    {
        _name = name;
        _type = type;
        _renamer = renamer;
    }

    protected override TypeRewriteRule MakeRule()
        => FixTypeEverywhereTyped(_name, GetInputSchema().GetType(_type), GetOutputSchema().GetType(_type), input =>
            input.Update(DSL.RemainderFinder(), tag =>
            {
                var text = tag.AsString().Result();
                return text.IsPresent ? tag.CreateString(_renamer(text.Get())) : tag;
            }));
}

//writes then reads a type to migrate its schema format, maps to vanilla WriteAndReadFix
public class WriteAndReadFix : DataFix
{
    private readonly string _name;
    private readonly DSL.ITypeReference _type;

    public WriteAndReadFix(Schema outputSchema, string name, DSL.ITypeReference type) : base(outputSchema, true)
    {
        _name = name;
        _type = type;
    }

    protected override TypeRewriteRule MakeRule()
        => WriteAndRead(_name, GetInputSchema().GetType(_type), GetOutputSchema().GetType(_type));
}

//renames nameplate attributes to name_tag, maps to vanilla RenameNameplateToNameTagFix
public class RenameNameplateToNameTagFix : AttributesRenameFix
{
    public RenameNameplateToNameTagFix(Schema outputSchema)
        : base(outputSchema, "RenameNameplateToNameTag",
            id => id == "minecraft:nameplate_distance" ? "minecraft:name_tag_distance" : id) { }
}

//shared helper extension methods for the datafix classes
internal static class FixHelpers
{
    public static Dynamic<object> FixStringField(Dynamic<object> tag, string field, Func<string, string> fix)
        => ExtraDataFixUtils.FixStringField(tag, field, fix);

    public static Dynamic<object> FixList(Dynamic<object> list, Func<Dynamic<object>, Dynamic<object>> fix)
    {
        var stream = list.AsStream().Result();
        if (!stream.IsPresent) return list;
        return list.CreateList(stream.Get().Select(fix));
    }

    public static Dynamic<object> RenameField(Dynamic<object> tag, string oldKey, string newKey)
        => tag.RenameField(oldKey, newKey);

    public static Dynamic<object> RenameAndFixField(Dynamic<object> tag, string oldKey, string newKey,
        Func<Dynamic<object>, Dynamic<object>> fix)
        => tag.RenameAndFixField(oldKey, newKey, fix);

    public static Dynamic<object> WithBlockPos(Dynamic<object> tag, string x, string y, string z, string newField)
        => ExtraDataFixUtils.FixInlineBlockPos(tag, x, y, z, newField);

    public static Dynamic<object> FixBlockPos(Dynamic<object> tag) => ExtraDataFixUtils.FixBlockPos(tag);

    public static Dynamic<object> ApplyFixInline(this Dynamic<object> tag, string fieldX, string fieldY, string fieldZ,
        string newField)
        => ExtraDataFixUtils.FixInlineBlockPos(tag, fieldX, fieldY, fieldZ, newField);

    public static IEnumerable<R> MapIndexed<T, R>(IEnumerable<T> source, Func<T, int, R> mapper)
    {
        var index = 0;
        foreach (var item in source) yield return mapper(item, index++);
    }

    public static Dynamic<object> FixProfile(Dynamic<object> dynamic)
    {
        var simpleName = dynamic.AsString().Result();
        if (simpleName.IsPresent)
        {
            var name = simpleName.Get();
            return IsValidPlayerName(name)
                ? dynamic.EmptyMap().Set("name", dynamic.CreateString(name))
                : dynamic.EmptyMap();
        }
        var profileName = dynamic.Get("Name").AsString(string.Empty);
        var id = dynamic.Get("Id").Result();
        var properties = FixProfileProperties(dynamic.Get("Properties"));
        var profile = dynamic.EmptyMap();
        if (IsValidPlayerName(profileName)) profile = profile.Set("name", dynamic.CreateString(profileName));
        if (id.IsPresent) profile = profile.Set("id", id.Get());
        if (properties is not null) profile = profile.Set("properties", properties);
        return profile;
    }

    private static Dynamic<object>? FixProfileProperties(OptionalDynamic<object> propertiesDynamic)
    {
        var entries = new List<Dynamic<object>>();
        var propsDynamic = propertiesDynamic.Result();
        if (!propsDynamic.IsPresent) return null;
        var mapOpt = propsDynamic.Get().AsMap().Result();
        if (!mapOpt.IsPresent) return null;
        foreach (var group in mapOpt.Get())
        {
            var key = group.First.AsString(string.Empty);
            var values = group.Second.AsStream().Result();
            if (!values.IsPresent) continue;
            foreach (var property in values.Get())
            {
                var value = property.Get("Value").AsString(string.Empty);
                var entry = property.EmptyMap()
                    .Set("name", property.CreateString(key))
                    .Set("value", property.CreateString(value));
                var signature = property.Get("Signature").AsString().Result();
                if (signature.IsPresent) entry = entry.Set("signature", property.CreateString(signature.Get()));
                entries.Add(entry);
            }
        }
        return entries.Count == 0
            ? null
            : new Dynamic<object>(propertiesDynamic.Ops, propertiesDynamic.Ops.CreateList(entries.Select(e => e.Value)));
    }

    private static bool IsValidPlayerName(string name)
        => name.Length <= 16 && name.All(c => c > 32 && c < 127);

    public static bool IsEmptyMap(Dynamic<object> tag)
        => !tag.Ops.GetMapValues(tag.Value).Result().IsPresent;
}

//shared helper for one named entity/block entity remainder transform inside composite rules
internal sealed class NamedEntityTagFix : NamedRemainderFix
{
    private readonly Func<Dynamic<object>, Dynamic<object>> _fix;

    public NamedEntityTagFix(Schema schema, string name, DSL.ITypeReference type, string entityName,
        Func<Dynamic<object>, Dynamic<object>> fix)
        : base(schema, false, name, type, entityName) => _fix = fix;

    protected override Dynamic<object> FixTag(Dynamic<object> tag) => _fix(tag);
}

//shared base for simple remainder-based fixes over one fixed type
public abstract class SimpleRemainderFix : DataFix
{
    private readonly string _name;
    private readonly DSL.ITypeReference _type;

    protected SimpleRemainderFix(Schema outputSchema, string name, DSL.ITypeReference type, bool changesType = false)
        : base(outputSchema, changesType)
    {
        _name = name;
        _type = type;
    }

    protected abstract Dynamic<object> FixTag(Dynamic<object> tag);

    protected override TypeRewriteRule MakeRule()
        => FixTypeEverywhereTyped(_name, GetInputSchema().GetType(_type), GetOutputSchema().GetType(_type),
            input => input.Update(DSL.RemainderFinder(), FixTag));
}

//shared base for named block entity/entity remainder fixes using DyNAMIC-free direct choice update
public abstract class NamedRemainderFix : NamedEntityFix
{
    protected NamedRemainderFix(Schema outputSchema, bool changesType, string name, DSL.ITypeReference type, string entityName)
        : base(outputSchema, changesType, name, type, entityName) { }

    protected abstract Dynamic<object> FixTag(Dynamic<object> tag);

    protected override Typed<object> Fix(Typed<object> entity)
        => entity.Update(DSL.RemainderFinder(), FixTag);
}
