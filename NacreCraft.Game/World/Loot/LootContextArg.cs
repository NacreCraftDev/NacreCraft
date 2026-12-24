using NacreCraft.Codec;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Items;
using NacreCraft.Network.Chat;
using NacreCraft.Registry;
using NacreCraft.Registry.Context;
using RegEntity = NacreCraft.Registry.Entity;

namespace NacreCraft.Game.World.Loot;

//LootContextArg resolves one value out of a loot context by a named source, maps to vanilla LootContextArg
//The context parameter records which key the source reads for validation and referenced-parameter reporting
public interface LootContextArg<out R> where R : class
{
    R? Get(LootContext context);

    ContextKey ContextParam { get; }
}

//DelegateLootContextArg a source carrying its serialized name plus a context reader
internal sealed class DelegateLootContextArg<R> : LootContextArg<R> where R : class
{
    private readonly Func<LootContext, R?> _getter;

    public DelegateLootContextArg(string name, ContextKey contextParam, Func<LootContext, R?> getter)
    {
        Name = name;
        ContextParam = contextParam;
        _getter = getter;
    }

    public string Name { get; }

    public ContextKey ContextParam { get; }

    public R? Get(LootContext context) => _getter(context);
}

//LootContextArgCodec named source codec, maps to vanilla LootContextArg.ArgCodecBuilder
//Decodes a source name to the registered arg and writes the name back on encode
public sealed class LootContextArgCodec<R> : ScalarCodec<LootContextArg<R>> where R : class
{
    private readonly Dictionary<string, LootContextArg<R>> _byName = new(StringComparer.Ordinal);
    private readonly List<(LootContextArg<R> Arg, string Name)> _byArg = new();

    //Add registers one named source that reads the given typed context key and maps its value to R
    public LootContextArgCodec<R> Add<T>(string name, ContextKey<T> key, Func<T, R?> getter) where T : class
    {
        if (_byName.ContainsKey(name)) throw new ArgumentException($"Duplicate loot context arg name {name}");
        var arg = new DelegateLootContextArg<R>(name, key,
            context => context.GetOptionalParameter(key) is { } value ? getter(value) : null);
        _byName[name] = arg;
        _byArg.Add((arg, name));
        return this;
    }

    public override DataResult<LootContextArg<R>> Parse<U>(DynamicOps<U> ops, U input)
    {
        var text = ops.GetStringValue(input);
        if (!text.Result().IsPresent)
            return DataResult<LootContextArg<R>>.Error(() => "Loot context source must be a string");
        var name = text.GetOrThrow();
        return _byName.TryGetValue(name, out var arg)
            ? DataResult<LootContextArg<R>>.Success(arg)
            : DataResult<LootContextArg<R>>.Error(() => $"Unknown loot context source: {name}");
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, LootContextArg<R> value)
    {
        foreach (var (arg, name) in _byArg)
            if (ReferenceEquals(arg, value))
                return DataResult<U>.Success(ops.CreateString(name));
        return value is DelegateLootContextArg<R> named
            ? DataResult<U>.Success(ops.CreateString(named.Name))
            : DataResult<U>.Error(() => "Unknown loot context source cannot be encoded");
    }
}

//LootContextArgs built-in source codecs for loot function arguments
public static class LootContextArgs
{
    //DataComponentSource resolves a data component getter from an entity target, block entity or tool, maps to the source codec of vanilla CopyComponentsFunction
    public static readonly LootContextArgCodec<DataComponentGetter> DataComponentSource =
        new LootContextArgCodec<DataComponentGetter>()
            .Add<RegEntity>("this", LootContextParams.ThisEntity, entity => new EntityComponentView(entity))
            .Add<RegEntity>("attacker", LootContextParams.AttackingEntity, entity => new EntityComponentView(entity))
            .Add<RegEntity>("direct_attacker", LootContextParams.DirectAttackingEntity, entity => new EntityComponentView(entity))
            .Add<NacreCraft.Game.World.Entity.Player>("attacking_player", LootContextParams.LastDamagePlayer,
                player => new EntityComponentView(player))
            .Add<RegEntity>("target_entity", LootContextParams.TargetEntity, entity => new EntityComponentView(entity))
            .Add<RegEntity>("interacting_entity", LootContextParams.InteractingEntity, entity => new EntityComponentView(entity))
            .Add<BlockEntity>("block_entity", LootContextParams.BlockEntity, blockEntity => blockEntity.CollectComponents())
            .Add<ItemStack>("tool", LootContextParams.Tool, stack => stack);
}

//EntityComponentView exposes the entity-level components a loot source can copy, maps to vanilla Entity's DataComponentGetter view
//NC stores the custom name as plain text on the registry entity, so the view converts it back into the chat component
internal sealed class EntityComponentView : DataComponentGetter
{
    private readonly RegEntity _entity;

    public EntityComponentView(RegEntity entity) => _entity = entity;

    public T? Get<T>(DataComponentType<T> type) where T : class
    {
        if (ReferenceEquals(type, DataComponents.CUSTOM_NAME) && _entity.CustomName is { } name)
            return (T)(object)Component.Literal(name);
        return null;
    }
}
