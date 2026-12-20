using NacreCraft.Codec;
using NacreCraft.Registry.Codec;

namespace NacreCraft.Registry;

//RegistryFileCodec encodes a Holder either as its registry identifier or inline element, maps to vanilla net.minecraft.resources.RegistryFileCodec
public sealed class RegistryFileCodec<E> : ScalarCodec<Holder<E>> where E : class
{
    private readonly ResourceKey<Registry<E>> _registryKey;
    private readonly Codec<E> _elementCodec;
    private readonly bool _allowInline;

    public static RegistryFileCodec<E> Create(ResourceKey<Registry<E>> registryKey, Codec<E> elementCodec)
        => Create(registryKey, elementCodec, true);

    public static RegistryFileCodec<E> Create(ResourceKey<Registry<E>> registryKey, Codec<E> elementCodec,
        bool allowInline) => new(registryKey, elementCodec, allowInline);

    private RegistryFileCodec(ResourceKey<Registry<E>> registryKey, Codec<E> elementCodec, bool allowInline)
    {
        _registryKey = registryKey;
        _elementCodec = elementCodec;
        _allowInline = allowInline;
    }

    public override DataResult<Holder<E>> Parse<U>(DynamicOps<U> ops, U input)
    {
        var text = ops.GetStringValue(input);
        if (text.Result().IsPresent)
        {
            var id = Identifier.TryParse(text.GetOrThrow());
            if (id is null) return DataResult<Holder<E>>.Error(() => $"Invalid identifier: {text.GetOrThrow()}");
            if (ops is not RegistryOps<U> registryOps || registryOps.GetRegistry(_registryKey) is not { } registry)
                return DataResult<Holder<E>>.Error(() => $"Registry does not exist: {_registryKey}");
            var holder = registry.GetHolder(id.Value) ?? registry.Get(id.Value);
            return holder is null
                ? DataResult<Holder<E>>.Error(() => $"Failed to get element {id.Value}")
                : DataResult<Holder<E>>.Success(holder);
        }
        if (!_allowInline)
            return DataResult<Holder<E>>.Error(() => "Inline definitions not allowed here");
        return _elementCodec.Parse(ops, input).Map(Holder<E>.Direct);
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, Holder<E> value)
    {
        var key = value.UnwrapKey();
        if (key is not null) return DataResult<U>.Success(ops.CreateString(key.Identifier.ToString()));
        return _elementCodec.EncodeStart(ops, value.Value);
    }
}
