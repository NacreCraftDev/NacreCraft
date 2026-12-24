using NacreCraft.Codec;
using NacreCraft.Game.World.Items;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;
using NacreCraft.Registry.Context;
using NacreCraft.Storage;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Loot;

//LootTable a set of pools resolved together, maps to vanilla net.minecraft.world.level.storage.loot.LootTable
public sealed class LootTable : NacreCraft.Registry.LootTable
{
    //RegistryKey the game-layer loot table registry key, whose Identifier matches Registries.LOOT_TABLE
    public static readonly ResourceKey<Registry<LootTable>> RegistryKey =
        ResourceKeys.CreateRegistryKey<LootTable>(Identifier.WithDefaultNamespace("loot_table"));

    //KEY_CODEC encodes a loot table key as its identifier, maps to vanilla LootTable.KEY_CODEC
    public static readonly Codec<ResourceKey<LootTable>> KEY_CODEC = IdentifierCodec.Instance.ComapFlatMap(
        id => DataResult<ResourceKey<LootTable>>.Success(ResourceKey<LootTable>.Create(RegistryKey, id)),
        key => key.Identifier);

    public static readonly Codec<LootTable> CODEC =
        RecordCodecBuilder.Of3<LootTable, ContextKeySet, IReadOnlyList<LootPool>, IReadOnlyList<LootItemFunction>>(
            LootContextParamSets.CODEC.OptionalFieldOf("type", LootContextParamSets.AllParams)
                .ForGetter<LootTable, ContextKeySet>(t => t.ParamSet),
            LootPool.CODEC.ListOf().OptionalFieldOf("pools", Array.Empty<LootPool>())
                .ForGetter<LootTable, IReadOnlyList<LootPool>>(t => t.Pools),
            LootItemFunctions.ROOT_CODEC.ListOf().OptionalFieldOf("functions", Array.Empty<LootItemFunction>())
                .ForGetter<LootTable, IReadOnlyList<LootItemFunction>>(t => t.Functions),
            (paramSet, pools, functions) => new LootTable(paramSet, pools, functions));

    //ELEMENT_CODEC is the registry marker codec used by ResourceOrIdArgument inline loot table values
    public static readonly Codec<NacreCraft.Registry.LootTable> ELEMENT_CODEC =
        CODEC.ComapFlatMap(
            table => DataResult<NacreCraft.Registry.LootTable>.Success(table),
            table => (LootTable)table);

    private readonly Func<ItemStack, LootContext, ItemStack> _compositeFunction;

    private LootTable(ContextKeySet paramSet, IReadOnlyList<LootPool> pools, IReadOnlyList<LootItemFunction> functions)
    {
        ParamSet = paramSet;
        Pools = pools;
        Functions = functions;
        _compositeFunction = LootItemFunctions.Compose(functions);
    }

    public static Builder Create() => new();

    public ContextKeySet ParamSet { get; }

    public IReadOnlyList<LootPool> Pools { get; }

    public IReadOnlyList<LootItemFunction> Functions { get; }

    //Builder accumulates pools and table-level functions, maps to vanilla LootTable.Builder
    public sealed class Builder
    {
        private ContextKeySet _paramSet = LootContextParamSets.AllParams;
        private readonly List<LootPool> _pools = new();
        private readonly List<LootItemFunction> _functions = new();

        public Builder SetParamSet(ContextKeySet paramSet)
        {
            _paramSet = paramSet;
            return this;
        }

        public Builder WithPool(LootPool pool)
        {
            _pools.Add(pool);
            return this;
        }

        public Builder WithPool(LootPool.Builder pool) => WithPool(pool.Build());

        public Builder Apply(LootItemFunction function)
        {
            _functions.Add(function);
            return this;
        }

        public LootTable Build() => new(_paramSet, _pools.ToArray(), _functions.ToArray());
    }

    //CreateStackSplitter splits oversized stacks into stacks of the item's maximum size before emitting them, maps to vanilla createStackSplitter
    public static Action<ItemStack> CreateStackSplitter(ServerLevel level, Action<ItemStack> output)
        => result =>
        {
            var maxSize = result.GetMaxStackSize();
            if (result.GetCount() < maxSize)
            {
                output(result);
                return;
            }
            var remaining = result.GetCount();
            while (remaining > 0)
            {
                var copy = result.CopyWithCount(Math.Min(maxSize, remaining));
                remaining -= copy.GetCount();
                output(copy);
            }
        };

    //GetRandomItems resolves the table and collects what it produced, maps to vanilla getRandomItems
    public List<ItemStack> GetRandomItems(LootParams parameters)
        => GetRandomItems(new LootContext.Builder(parameters).Create());

    //GetRandomItems with an explicit seed, maps to vanilla getRandomItems(LootParams, long seed)
    public List<ItemStack> GetRandomItems(LootParams parameters, long seed)
        => GetRandomItems(new LootContext.Builder(parameters)
            .WithOptionalRandomSource(RandomSource.Create(seed)).Create());

    public List<ItemStack> GetRandomItems(LootContext context)
    {
        var result = new List<ItemStack>();
        GetRandomItems(context, result.Add);
        return result;
    }

    //GetRandomItems feeds every produced stack to output, refusing to recurse into itself
    public void GetRandomItems(LootContext context, Action<ItemStack> output)
    {
        if (!context.PushVisitedElement(this)) return;
        var decorated = LootItemFunctions.Decorate(_compositeFunction, output, context);
        foreach (var pool in Pools)
            pool.AddRandomItems(decorated, context);
        context.PopVisitedElement(this);
    }
}
