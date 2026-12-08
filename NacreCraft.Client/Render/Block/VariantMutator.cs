using NacreCraft.Client.Render.Model;
using NacreCraft.Registry;

namespace NacreCraft.Client.Render.Block;

//VariantMutator a lazy change applied to a blockstate Variant, maps to
//net.minecraft.client.renderer.block.dispatch.VariantMutator
public interface VariantMutator
{
    Variant Apply(Variant variant);

    static readonly VariantMutator.VariantProperty<Quadrant> XRot = new((variant, value) => variant.WithXRot(value));
    static readonly VariantMutator.VariantProperty<Quadrant> YRot = new((variant, value) => variant.WithYRot(value));
    static readonly VariantMutator.VariantProperty<Quadrant> ZRot = new((variant, value) => variant.WithZRot(value));
    static readonly VariantMutator.VariantProperty<Identifier> Model = new((variant, value) => variant.WithModel(value));
    static readonly VariantMutator.VariantProperty<bool> UvLock = new((variant, value) => variant.WithUvLock(value));

    public static VariantMutator Then(VariantMutator first, VariantMutator second)
        => new Chained(first, second);

    //VariantProperty one property assignment, maps to VariantMutator.VariantProperty
    public sealed class VariantProperty<T> : VariantMutator
    {
        private readonly Func<Variant, T, Variant> _apply;
        private readonly T _value;

        public VariantProperty(Func<Variant, T, Variant> apply)
        {
            _apply = apply;
            _value = default!;
        }

        private VariantProperty(Func<Variant, T, Variant> apply, T value)
        {
            _apply = apply;
            _value = value;
        }

        public Variant Apply(Variant variant) => _apply(variant, _value);

        public VariantMutator WithValue(T value) => new VariantProperty<T>(_apply, value);
    }

    private sealed class Chained(VariantMutator first, VariantMutator second) : VariantMutator
    {
        public Variant Apply(Variant variant) => second.Apply(first.Apply(variant));
    }
}
