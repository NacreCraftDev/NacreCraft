using NacreCraft.Codec;

namespace NacreCraft.Registry;

//RegistryFixedCodec encodes a Holder only as its registry identifier, maps to vanilla net.minecraft.resources.RegistryFixedCodec
public sealed class RegistryFixedCodec<E> : ScalarCodec<Holder<E>> where E : class
{
    private readonly ResourceKey<Registry<E>> _registryKey;

    public static RegistryFixedCodec<E> Create(ResourceKey<Registry<E>> registryKey)
        => new(registryKey);

    private RegistryFixedCodec(ResourceKey<Registry<E>> registryKey) => _registryKey = registryKey;

    public override DataResult<Holder<E>> Parse<U>(DynamicOps<U> ops, U input)
    {
        if (ops is not RegistryOps<U> registryOps || registryOps.GetRegistry(_registryKey) is not { } registry)
            return DataResult<Holder<E>>.Error(() => $"Can't access registry {_registryKey}");
        var text = ops.GetStringValue(input);
        if (!text.Result().IsPresent)
            return DataResult<Holder<E>>.Error(() => $"Registry element reference must be a string");
        var id = Identifier.TryParse(text.GetOrThrow());
        if (id is null) return DataResult<Holder<E>>.Error(() => $"Invalid identifier: {text.GetOrThrow()}");
        var holder = registry.GetHolder(id.Value) ?? registry.Get(id.Value);
        return holder is null
            ? DataResult<Holder<E>>.Error(() => $"Failed to get element {id.Value}")
            : DataResult<Holder<E>>.Success(holder);
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, Holder<E> value)
    {
        var key = value.UnwrapKey();
        return key is null
            ? DataResult<U>.Error(() => $"Elements from registry {_registryKey} can't be serialized to a value")
            : DataResult<U>.Success(ops.CreateString(key.Identifier.ToString()));
    }
}
