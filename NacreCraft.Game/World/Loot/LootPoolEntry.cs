using NacreCraft.Codec;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;

namespace NacreCraft.Game.World.Loot;

//LootPoolEntry an expanded drawable entry carrying its effective weight, maps to vanilla LootPoolEntry
public interface LootPoolEntry
{
    int GetWeight(float luck);

    void CreateItemStack(Action<ItemStack> output, LootContext context);
}

//LootPoolEntryContainer an entry plus the conditions guarding it, maps to vanilla LootPoolEntryContainer
public abstract class LootPoolEntryContainer
{
    protected LootPoolEntryContainer(IReadOnlyList<LootItemCondition> conditions) => Conditions = conditions;

    public IReadOnlyList<LootItemCondition> Conditions { get; }

    //TypeId is the registry name the type field dispatches on
    public abstract Identifier TypeId { get; }

    //Expand offers the entry to the pool when its conditions pass, maps to vanilla expand
    public abstract bool Expand(LootContext context, Action<LootPoolEntry> output);

    protected bool CanRun(LootContext context)
    {
        foreach (var condition in Conditions)
            if (!condition.Test(context)) return false;
        return true;
    }
}

//LootPoolSingletonContainer an entry with weight, quality, conditions and per-entry functions
public abstract class LootPoolSingletonContainer : LootPoolEntryContainer
{
    protected LootPoolSingletonContainer(int weight, int quality, IReadOnlyList<LootItemCondition> conditions,
        IReadOnlyList<LootItemFunction> functions) : base(conditions)
    {
        Weight = weight;
        Quality = quality;
        Functions = functions;
        _compositeFunction = LootItemFunctions.Compose(functions);
    }

    private readonly Func<ItemStack, LootContext, ItemStack> _compositeFunction;

    public int Weight { get; }

    public int Quality { get; }

    public IReadOnlyList<LootItemFunction> Functions { get; }

    //CreateItemStack produces the entry's stacks, maps to vanilla createItemStack
    protected abstract void CreateItemStack(Action<ItemStack> output, LootContext context);

    public override bool Expand(LootContext context, Action<LootPoolEntry> output)
    {
        if (!CanRun(context)) return false;
        output(new Expanded(this));
        return true;
    }

    //Expanded defers stack production so per-entry functions wrap the consumer once the entry is picked
    private sealed class Expanded : LootPoolEntry
    {
        private readonly LootPoolSingletonContainer _owner;

        public Expanded(LootPoolSingletonContainer owner) => _owner = owner;

        public int GetWeight(float luck) => Math.Max((int)MathF.Floor(_owner.Weight + _owner.Quality * luck), 0);

        public void CreateItemStack(Action<ItemStack> output, LootContext context)
            => _owner.CreateItemStack(LootItemFunctions.Decorate(_owner._compositeFunction, output, context), context);
    }
}

//CompositeEntryBase an entry holding child entries plus its own conditions, maps to vanilla CompositeEntryBase
public abstract class CompositeEntryBase : LootPoolEntryContainer
{
    protected CompositeEntryBase(IReadOnlyList<LootPoolEntryContainer> children,
        IReadOnlyList<LootItemCondition> conditions) : base(conditions) => Children = children;

    public IReadOnlyList<LootPoolEntryContainer> Children { get; }

    //Expand only reaches the children once this entry's own conditions pass, matching vanilla's final expand
    public sealed override bool Expand(LootContext context, Action<LootPoolEntry> output)
        => CanRun(context) && ExpandChildren(context, output);

    protected abstract bool ExpandChildren(LootContext context, Action<LootPoolEntry> output);
}

//AlternativesEntry takes the first child whose conditions pass, maps to vanilla AlternativesEntry
public sealed class AlternativesEntry : CompositeEntryBase
{
    public static readonly MapCodec<LootPoolEntryContainer> MAP_CODEC =
        RecordCodecBuilder.Of2<LootPoolEntryContainer, IReadOnlyList<LootPoolEntryContainer>, IReadOnlyList<LootItemCondition>>(
            LootPoolEntries.CODEC.ListOf().OptionalFieldOf("children", Array.Empty<LootPoolEntryContainer>())
                .ForGetter<LootPoolEntryContainer, IReadOnlyList<LootPoolEntryContainer>>(e => ((AlternativesEntry)e).Children),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootPoolEntryContainer, IReadOnlyList<LootItemCondition>>(e => ((AlternativesEntry)e).Conditions),
            (children, conditions) => new AlternativesEntry(children, conditions));

    private AlternativesEntry(IReadOnlyList<LootPoolEntryContainer> children, IReadOnlyList<LootItemCondition> conditions)
        : base(children, conditions) { }

    public static Builder Create(params LootPoolEntryContainer[] children) => new(children);

    public override Identifier TypeId => Identifier.WithDefaultNamespace("alternatives");

    public sealed class Builder
    {
        private readonly List<LootPoolEntryContainer> _children = new();
        private readonly List<LootItemCondition> _conditions = new();

        internal Builder(IEnumerable<LootPoolEntryContainer> children) => _children.AddRange(children);

        public Builder Otherwise(LootPoolEntryContainer child)
        {
            _children.Add(child);
            return this;
        }

        public Builder When(LootItemCondition condition)
        {
            _conditions.Add(condition);
            return this;
        }

        public AlternativesEntry Build() => new(_children.ToArray(), _conditions.ToArray());
    }

    protected override bool ExpandChildren(LootContext context, Action<LootPoolEntry> output)
    {
        foreach (var child in Children)
            if (child.Expand(context, output)) return true;
        return false;
    }
}

//EmptyEntry occupies a weight slot without producing anything, maps to vanilla EmptyLootItem
public sealed class EmptyEntry : LootPoolSingletonContainer
{
    public static readonly MapCodec<LootPoolEntryContainer> MAP_CODEC =
        RecordCodecBuilder.Of4<LootPoolEntryContainer, int, int, IReadOnlyList<LootItemCondition>,
            IReadOnlyList<LootItemFunction>>(
            Codecs.Int.OptionalFieldOf("weight", 1).ForGetter<LootPoolEntryContainer, int>(e => ((EmptyEntry)e).Weight),
            Codecs.Int.OptionalFieldOf("quality", 0).ForGetter<LootPoolEntryContainer, int>(e => ((EmptyEntry)e).Quality),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootPoolEntryContainer, IReadOnlyList<LootItemCondition>>(e => e.Conditions),
            LootItemFunctions.ROOT_CODEC.ListOf().OptionalFieldOf("functions", Array.Empty<LootItemFunction>())
                .ForGetter<LootPoolEntryContainer, IReadOnlyList<LootItemFunction>>(e => ((EmptyEntry)e).Functions),
            (weight, quality, conditions, functions) => new EmptyEntry(weight, quality, conditions, functions));

    private EmptyEntry(int weight, int quality, IReadOnlyList<LootItemCondition> conditions,
        IReadOnlyList<LootItemFunction> functions) : base(weight, quality, conditions, functions)
    {
    }

    public static Builder Create() => new();

    public override Identifier TypeId => Identifier.WithDefaultNamespace("empty");

    public sealed class Builder
    {
        private readonly List<LootItemCondition> _conditions = new();
        private readonly List<LootItemFunction> _functions = new();
        private int _weight = 1;
        private int _quality;

        public Builder SetWeight(int weight)
        {
            _weight = weight;
            return this;
        }

        public Builder SetQuality(int quality)
        {
            _quality = quality;
            return this;
        }

        public Builder When(LootItemCondition condition)
        {
            _conditions.Add(condition);
            return this;
        }

        public Builder Apply(LootItemFunction function)
        {
            _functions.Add(function);
            return this;
        }

        public EmptyEntry Build() => new(_weight, _quality, _conditions.ToArray(), _functions.ToArray());
    }

    protected override void CreateItemStack(Action<ItemStack> output, LootContext context)
    {
    }
}

//LootTableReference a nested loot table value, either a reference by identifier or an inline table, maps to vanilla Either<ResourceKey, LootTable>
public sealed record LootTableReference(Identifier? Id, LootTable? Table)
{
    public static LootTableReference ById(Identifier id) => new(id, null);
    public static LootTableReference Inline(LootTable table) => new(null, table);
}

//LootTableReferenceCodec reads either an identifier string or an inline loot table, maps to vanilla Codec.either(LootTable.KEY_CODEC, LootTable.DIRECT_CODEC)
internal sealed class LootTableReferenceCodec : ScalarCodec<LootTableReference>
{
    public override DataResult<LootTableReference> Parse<U>(DynamicOps<U> ops, U input)
    {
        var id = IdentifierCodec.Instance.Parse(ops, input);
        if (id.Result().IsPresent)
            return DataResult<LootTableReference>.Success(LootTableReference.ById(id.GetOrThrow()));
        var table = LootTable.CODEC.Parse(ops, input);
        return table.Result().IsPresent
            ? DataResult<LootTableReference>.Success(LootTableReference.Inline(table.GetOrThrow()))
            : DataResult<LootTableReference>.Error(() => "loot_table value must be an identifier or an inline loot table");
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, LootTableReference value)
    {
        if (value.Id is { } id) return IdentifierCodec.Instance.EncodeStart(ops, id);
        if (value.Table is { } table) return LootTable.CODEC.EncodeStart(ops, table);
        return DataResult<U>.Error(() => "loot_table reference has neither id nor inline table");
    }
}

//LootTableEntry draws from another loot table, maps to vanilla NestedLootTable
public sealed class LootTableEntry : LootPoolSingletonContainer
{
    private static readonly LootTableReferenceCodec ReferenceCodec = new();

    public static readonly MapCodec<LootPoolEntryContainer> MAP_CODEC =
        RecordCodecBuilder.Of5<LootPoolEntryContainer, LootTableReference, int, int,
            IReadOnlyList<LootItemCondition>, IReadOnlyList<LootItemFunction>>(
            ReferenceCodec.FieldOf("value")
                .ForGetter<LootPoolEntryContainer, LootTableReference>(e => ((LootTableEntry)e).Reference),
            Codecs.Int.OptionalFieldOf("weight", 1).ForGetter<LootPoolEntryContainer, int>(e => ((LootTableEntry)e).Weight),
            Codecs.Int.OptionalFieldOf("quality", 0)
                .ForGetter<LootPoolEntryContainer, int>(e => ((LootTableEntry)e).Quality),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootPoolEntryContainer, IReadOnlyList<LootItemCondition>>(e => e.Conditions),
            LootItemFunctions.ROOT_CODEC.ListOf().OptionalFieldOf("functions", Array.Empty<LootItemFunction>())
                .ForGetter<LootPoolEntryContainer, IReadOnlyList<LootItemFunction>>(e => ((LootTableEntry)e).Functions),
            (reference, weight, quality, conditions, functions) =>
                new LootTableEntry(reference, weight, quality, conditions, functions));

    private LootTableEntry(LootTableReference reference, int weight, int quality,
        IReadOnlyList<LootItemCondition> conditions, IReadOnlyList<LootItemFunction> functions)
        : base(weight, quality, conditions, functions) => Reference = reference;

    public static Builder Create(Identifier value) => new(LootTableReference.ById(value));

    public static Builder Create(LootTable table) => new(LootTableReference.Inline(table));

    public LootTableReference Reference { get; }

    public Identifier? Value => Reference.Id;

    public LootTable? InlineTable => Reference.Table;

    public override Identifier TypeId => Identifier.WithDefaultNamespace("loot_table");

    public sealed class Builder
    {
        private readonly LootTableReference _reference;
        private readonly List<LootItemCondition> _conditions = new();
        private readonly List<LootItemFunction> _functions = new();
        private int _weight = 1;
        private int _quality;

        internal Builder(LootTableReference reference) => _reference = reference;

        public Builder SetWeight(int weight)
        {
            _weight = weight;
            return this;
        }

        public Builder SetQuality(int quality)
        {
            _quality = quality;
            return this;
        }

        public Builder When(LootItemCondition condition)
        {
            _conditions.Add(condition);
            return this;
        }

        public Builder Apply(LootItemFunction function)
        {
            _functions.Add(function);
            return this;
        }

        public LootTableEntry Build() => new(_reference, _weight, _quality, _conditions.ToArray(), _functions.ToArray());
    }

    protected override void CreateItemStack(Action<ItemStack> output, LootContext context)
    {
        var table = Reference.Table
                    ?? (Reference.Id is { } id ? LootTables.Active.Get(id) : null);
        table?.GetRandomItems(context, output);
    }
}

//DynamicLoot lets the loot context supply drops under a named key, maps to vanilla DynamicLoot
public sealed class DynamicLoot : LootPoolSingletonContainer
{
    public static readonly MapCodec<LootPoolEntryContainer> MAP_CODEC =
        RecordCodecBuilder.Of5<LootPoolEntryContainer, Identifier, int, int, IReadOnlyList<LootItemCondition>, IReadOnlyList<LootItemFunction>>(
            IdentifierCodec.Instance.FieldOf("name").ForGetter<LootPoolEntryContainer, Identifier>(e => ((DynamicLoot)e).Name),
            Codecs.Int.OptionalFieldOf("weight", 1).ForGetter<LootPoolEntryContainer, int>(e => ((DynamicLoot)e).Weight),
            Codecs.Int.OptionalFieldOf("quality", 0).ForGetter<LootPoolEntryContainer, int>(e => ((DynamicLoot)e).Quality),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootPoolEntryContainer, IReadOnlyList<LootItemCondition>>(e => e.Conditions),
            LootItemFunctions.ROOT_CODEC.ListOf().OptionalFieldOf("functions", Array.Empty<LootItemFunction>())
                .ForGetter<LootPoolEntryContainer, IReadOnlyList<LootItemFunction>>(e => ((DynamicLoot)e).Functions),
            (name, weight, quality, conditions, functions) => new DynamicLoot(name, weight, quality, conditions, functions));

    private DynamicLoot(Identifier name, int weight, int quality, IReadOnlyList<LootItemCondition> conditions,
        IReadOnlyList<LootItemFunction> functions) : base(weight, quality, conditions, functions) => Name = name;

    public Identifier Name { get; }

    public override Identifier TypeId => Identifier.WithDefaultNamespace("dynamic");

    protected override void CreateItemStack(Action<ItemStack> output, LootContext context)
        => context.AddDynamicDrops(Name, output);
}

//LootTagEntry draws one item from an item tag, maps to vanilla TagEntry
public sealed class LootTagEntry : LootPoolSingletonContainer
{
    public static readonly MapCodec<LootPoolEntryContainer> MAP_CODEC =
        RecordCodecBuilder.Of6<LootPoolEntryContainer, TagKey<Item>, bool, int, int, IReadOnlyList<LootItemCondition>, IReadOnlyList<LootItemFunction>>(
            TagKey<Item>.Codec(Registries.ITEM).FieldOf("name").ForGetter<LootPoolEntryContainer, TagKey<Item>>(e => ((LootTagEntry)e).Tag),
            Codecs.Bool.FieldOf("expand").ForGetter<LootPoolEntryContainer, bool>(e => ((LootTagEntry)e).Expand),
            Codecs.Int.OptionalFieldOf("weight", 1).ForGetter<LootPoolEntryContainer, int>(e => ((LootTagEntry)e).Weight),
            Codecs.Int.OptionalFieldOf("quality", 0).ForGetter<LootPoolEntryContainer, int>(e => ((LootTagEntry)e).Quality),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootPoolEntryContainer, IReadOnlyList<LootItemCondition>>(e => e.Conditions),
            LootItemFunctions.ROOT_CODEC.ListOf().OptionalFieldOf("functions", Array.Empty<LootItemFunction>())
                .ForGetter<LootPoolEntryContainer, IReadOnlyList<LootItemFunction>>(e => ((LootTagEntry)e).Functions),
            (tag, expand, weight, quality, conditions, functions) => new LootTagEntry(tag, expand, weight, quality, conditions, functions));

    private LootTagEntry(TagKey<Item> tag, bool expand, int weight, int quality,
        IReadOnlyList<LootItemCondition> conditions, IReadOnlyList<LootItemFunction> functions)
        : base(weight, quality, conditions, functions)
    {
        Tag = tag;
        Expand = expand;
    }

    public TagKey<Item> Tag { get; }

    public bool Expand { get; }

    public override Identifier TypeId => Identifier.WithDefaultNamespace("tag");

    protected override void CreateItemStack(Action<ItemStack> output, LootContext context)
    {
        var items = BuiltInRegistries.ITEM.Get(Tag);
        if (items is null) return;
        foreach (var holder in items)
            output(new ItemStack(holder, 1, DataComponentPatch.Empty));
    }
}
