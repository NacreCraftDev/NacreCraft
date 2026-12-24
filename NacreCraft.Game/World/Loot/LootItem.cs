using NacreCraft.Codec;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;

namespace NacreCraft.Game.World.Loot;

//LootItem drops a single fixed item, the entry vanilla writes for "minecraft:item", maps to vanilla LootItem
public sealed class LootItem : LootPoolSingletonContainer
{
    public static readonly MapCodec<LootPoolEntryContainer> MAP_CODEC =
        RecordCodecBuilder.Of5<LootPoolEntryContainer, Holder<Item>, int, int, IReadOnlyList<LootItemCondition>, IReadOnlyList<LootItemFunction>>(
            NacreCraft.Registry.Item.CODEC.FieldOf("name").ForGetter<LootPoolEntryContainer, Holder<Item>>(e => ((LootItem)e).Item),
            Codecs.Int.OptionalFieldOf("weight", 1).ForGetter<LootPoolEntryContainer, int>(e => ((LootItem)e).Weight),
            Codecs.Int.OptionalFieldOf("quality", 0).ForGetter<LootPoolEntryContainer, int>(e => ((LootItem)e).Quality),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootPoolEntryContainer, IReadOnlyList<LootItemCondition>>(e => ((LootItem)e).Conditions),
            LootItemFunctions.ROOT_CODEC.ListOf().OptionalFieldOf("functions", Array.Empty<LootItemFunction>())
                .ForGetter<LootPoolEntryContainer, IReadOnlyList<LootItemFunction>>(e => ((LootItem)e).Functions),
            (item, weight, quality, conditions, functions) => new LootItem(item, weight, quality, conditions, functions));

    private LootItem(Holder<Item> item, int weight, int quality, IReadOnlyList<LootItemCondition> conditions,
        IReadOnlyList<LootItemFunction> functions) : base(weight, quality, conditions, functions)
        => Item = item;

    public static Builder Create(Item item) => new(BuiltInRegistries.ITEM.WrapAsHolder(item));

    public static Builder Create(Holder<Item> item) => new(item);

    public Holder<Item> Item { get; }

    public override Identifier TypeId => Identifier.WithDefaultNamespace("item");

    //Builder accumulates weight, conditions and functions before creating a LootItem, maps to vanilla LootItem.Builder
    public sealed class Builder
    {
        private readonly Holder<Item> _item;
        private readonly List<LootItemCondition> _conditions = new();
        private readonly List<LootItemFunction> _functions = new();
        private int _weight = 1;
        private int _quality;

        internal Builder(Holder<Item> item) => _item = item;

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

        public LootItem Build() => new(_item, _weight, _quality, _conditions.ToArray(), _functions.ToArray());
    }

    protected override void CreateItemStack(Action<ItemStack> output, LootContext context)
        => output(new ItemStack(Item, 1, DataComponentPatch.Empty));
}

//LootPoolEntries the entry type registry plus the root codec, maps to vanilla LootPoolEntries
public static class LootPoolEntries
{
    private static readonly Dictionary<Identifier, MapCodec<LootPoolEntryContainer>> Types = new();

    //CODEC dispatches on the default "type" field, the shape vanilla writes for a pool entry
    public static readonly Codec<LootPoolEntryContainer> CODEC =
        IdentifierCodec.Instance.Dispatch<LootPoolEntryContainer, Identifier>("type", e => e.TypeId, Lookup);

    static LootPoolEntries()
    {
        Register("empty", EmptyEntry.MAP_CODEC);
        Register("item", LootItem.MAP_CODEC);
        Register("loot_table", LootTableEntry.MAP_CODEC);
        Register("alternatives", AlternativesEntry.MAP_CODEC);
        Register("dynamic", DynamicLoot.MAP_CODEC);
        Register("tag", LootTagEntry.MAP_CODEC);
    }

    private static MapCodec<LootPoolEntryContainer> Lookup(Identifier id)
        => Types.TryGetValue(id, out var codec)
            ? codec
            : throw new KeyNotFoundException($"Unknown loot pool entry type: {id}");

    private static void Register(string name, MapCodec<LootPoolEntryContainer> codec)
        => Types[Identifier.WithDefaultNamespace(name)] = codec;
}
